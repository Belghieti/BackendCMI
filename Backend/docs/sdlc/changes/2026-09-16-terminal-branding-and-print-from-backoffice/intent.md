# Intent — The terminal's branding and print behaviour, set from the back office, nearest-wins

**Date:** 2026-09-16 · **Services:** MerchantConfiguration + ThemeManagement
**Status:** DONE on `dev`, ported to `release/v1.0.5`. All three parts shipped in order C → B → A.

**What shipped**
- **C** (`[Security] Close two anonymous routes…`): `CachedTerminalConfigurationService` marked
  `[RemoteService(false)]`; theme reads gated with `CreditorThemes.Default`. Proven live on `.132`:
  `cached-terminal-configuration/by-terminal-id` and `invalidate-cache` now **404** (were 200 leaking
  the SoftPOS Android ID); theme reads now **401** (were 200). Sweep: 4 other MC app services already
  carried `[RemoteService(false)]`, `FileParserService` is generic-only — this was the sole offender.
- **B** (`[MerchantConfiguration] PDV print settings…`): `PrintMode`/`PrintReceiptTypes` added to the
  WithActor create/update DTOs + set on the tracked entity in `.Extended.cs`; gRPC was already wired.
  Contract test + Postman round-trip. Plain low-level DTOs deliberately left alone (would need to
  re-declare the F-17 gate).
- **A** (`[MerchantConfiguration] …theme resolves nearest-wins…`): the terminal-config view join
  became nearest-wins PDV→operator — `LEFT JOIN LATERAL` on PostgreSQL (dev), `OUTER APPLY` on Oracle
  (release twin, same migration id `20260916100000`). **Proven on both real engines** (`.131`
  Postgres and Oracle) in rolled-back transactions: PDV theme wins, falls back to operator. Both
  golden masters re-baselined.

Suites: dev MenuTests 361, release MenuTests 337 (the difference is the documented Postgres-only
golden assertions). Zero name-gap dev↔release. Images not yet rebuilt for this delta.

**Decisions locked (2026-09-16):**
1. **Theme depth = PDV → operator (2 levels).** `COALESCE(pdv_theme, operator_theme)`. Not the terminal level.
2. **Keep the `CreditorTheme` name.** A PDV theme is a `CreditorThemes` row keyed on the PDV's actor id; the
   write API already accepts any actor id, so no rename, no new endpoint — only the view join changes.
3. **Gate the theme reads** with the existing `ThemeManagementPermissions.CreditorThemes.Default` permission,
   the same read-gate pattern `BillersAppService` uses. Writes are already gated.
4. **Stage:** C as its own commit (a live leak), then B, then A — each with its test, each promoted to
   `release/v1.0.5` by name.

This intent came out of the CMI thread on SoftPOS identification and the follow-on question of where a
terminal's *look* (logo, colours, print mode) is decided. Every claim below was verified against the code
and against the live `.132` stack on 2026-09-16 — the routes were called, the payloads read, the join SQL
and the DTOs opened. Where a thing is already true it is marked so, so we build only what is missing.

There are three parts. They are one unit operationally — "the back office controls how the box looks and
prints" — but they are **not** one risk class, so they are separated deliberately:

- **Part A — theme scope.** A feature. Needs a product decision (the one Mehdi asked us to confirm).
- **Part B — print settings.** A latent defect: the columns exist and reach the terminal, but nothing can
  set them except raw SQL. Pure fix, no decision.
- **Part C — the anonymous route.** A live security leak found while checking Part A. Must ship regardless
  of A and B, and should ship first.

---

## What is ALREADY TRUE (do not rebuild)

| Claim | Verified | Evidence |
|---|---|---|
| A theme API exists, read + write, reachable now | ✅ | `GET/PUT /api/theme/{creditorId}` in `CreditorThemeController` (`api/theme`) |
| It carries logoUrl, **12** brand colours, typography, display prefs | ✅ | `CreditorThemeDto` → `BrandColorsDto` (12), `TypographyDto`, `DisplayPreferencesDto` |
| Display prefs include `showLogoOnTicket`, `logoPosition`, `logoSize` | ✅ | `DisplayPreferencesDto` fields |
| The key is the **operator's actor**, not a creditor (despite the URL name) | ✅ | view join `ct."CreditorId"::text = op."ActorId"::text`; `op` = `Operators` |
| The theme is **already** delivered to the TPE | ✅ | `TerminalConfigurationAppService` reads `creditor_theme_data` blob → `MapCreditorConfig` |
| Reads on `/api/theme/{id}` are anonymous; writes are permission-gated | ✅ | `GetAsync` has no attribute; `Create/Update/…` carry `[Authorize(ThemeManagementPermissions…)]` |
| `PrintMode` + `PrintReceiptTypes` columns exist on the PDV and reach the TPE | ✅ | `PointsOfService.Extended.cs:61-62`; surfaced in `TpeConfigurationDto:380,383` |

So the wire, the storage and the read path all exist. What is missing is (A) *which* actor the theme is
keyed to, (B) a way to *set* the print columns without SQL, and (C) closing a route that should never have
been public.

---

## Part A — Attach the theme nearest-wins: PDV first, then operator

### Today
The terminal-config view joins the theme on the **operator only**:

```sql
LEFT JOIN "Operators"      op            ON pos."ParentActorId" = op."ActorId"
LEFT JOIN "CreditorThemes" ct            ON ct."CreditorId"::text = op."ActorId"::text
```

Every terminal under one operator therefore gets that operator's single theme. A PDV cannot carry its own
branding even though it has its own actor.

### The change
`PointsOfService` already has its own `ActorId` (`PointsOfService.cs:18`), and `CreditorThemes.CreditorId`
is just an actor-GUID string — nothing in the theme service says "creditor", only the name does. So a PDV
theme is stored the same way an operator theme is; only the **join** decides which one a terminal sees.

Change the join to nearest-wins — the PDV's theme if it has one, else the operator's:

```sql
LEFT JOIN "CreditorThemes" ct_pdv ON ct_pdv."CreditorId"::text = pos."ActorId"::text
LEFT JOIN "CreditorThemes" ct_op  ON ct_op."CreditorId"::text  = op."ActorId"::text
-- creditor_theme_data = COALESCE(ct_pdv blob, ct_op blob)
```

This is the **same resolution order** the catalogue and the auth requirement already use
(terminal → PDV → operator, nearest wins), so it is not a new concept — it extends the existing one down
one level to branding.

### Cost and blast radius
- **One view definition**, changed in a migration on each provider line: a PostgreSQL migration on `dev`,
  and a **hand-authored Oracle twin** at the same migration id on `release/v1.0.5` (dev is Postgres, release
  is Oracle — migrations never cross; see the port procedure).
- `COALESCE(pdv, operator)` means **zero behaviour change until a PDV theme row exists**. Every environment
  keeps rendering exactly what it renders today; a PDV theme only appears when someone creates one. Same
  safety shape as the BillerType column — additive, nothing back-filled, nothing guessed.
- No new column, no new endpoint: the theme write API (`PUT /api/theme/{actorId}`) already accepts any actor
  GUID, so a PDV theme is created by calling it with the **PDV's** actor id. The back office needs no new
  server surface for A — only the view join.

### The decision Mehdi asked us to confirm
> "on peut rattacher le thème au PDV facilement … thème du PDV s'il existe, sinon celui de l'opérateur.
> Confirme et on le fait."

**Confirmed feasible, low-risk, and it is exactly the COALESCE above.** The only open question is a product
one: **do we want per-PDV branding at all**, or is per-operator the intended granularity? If yes, this is a
one-view change per provider. If no, we do nothing here and Part A is closed.

---

## Part B — Make the print settings settable from the back office (a settable-only-by-SQL defect)

### The defect
`PrintMode` (`ReceiptPrintMode`, default `SystemCaisse`) and `PrintReceiptTypes` are real columns on the PDV
and they **already reach the terminal** in `TpeConfigurationDto`. But they appear in **none** of the five
write DTOs:

| DTO | Carries PrintMode? |
|---|---|
| `PointsOfServiceCreateDto` (+ `.Extended`) | ❌ |
| `PointsOfServiceUpdateDto` (+ `.Extended`) | ❌ |
| `PointsOfServiceWithActorCreateDto` | ❌ |
| `PointsOfServiceWithActorUpdateDto` | ❌ |

So the value the terminal obeys can only be changed by a direct `UPDATE` on the table. This is the **exact
same shape** as the BillerType/LogoPath defect just fixed: a field that is read-and-shipped but has no write
path, so it silently becomes a "configured in SQL and ignored by the product" value. The always-sweep rule
says the reported instance is never the deliverable — this is the print-settings instance of that pattern.

### The fix
1. Add `PrintMode` + `PrintReceiptTypes` to the create/update DTOs (in the `.Extended.cs` partials, next to
   the existing `BillGroupId` — same place, same pattern).
2. Carry them through the manager. **Gotcha, proven twice already:** the generated `CreateAsync` hands the
   manager an **explicit positional argument list** (the reason new Biller/PDV DTO fields are silently
   dropped). The new fields must be threaded into that call, or the DTO will accept them and the manager
   will ignore them — the same trap that made the BillerType create a two-step save. Prefer the same remedy:
   set them in the `.Extended.cs` override after the base insert, or extend the positional list explicitly.
3. Ship a test that writes a PDV through the DTO and reads the value back on the terminal config — proving
   the round-trip the SQL-only path never had.

No migration, no view change, no decision. This is a pure win and should ship whether or not A is approved.

### The gRPC side is ALREADY wired (verified) — B is smaller than it looks
The propagation across services already exists and must only be kept working, not built:
- `print_mode = 28` / `print_receipt_types = 29` are on **all four** `merchantconfig.proto` copies
  (MC OutBound, Payment/POSAuth/AuthServer InBound).
- The MC AutoMapper profile maps the entity's `PrintMode`/`PrintReceiptTypes` onto the gRPC response
  (`MerchantConfigurationApplicationAutoMapperProfile.cs:114-115`).
- POSAuthentication reads them back (`POSAuthenticationApplicationAutoMapperProfile.cs:77` →
  `PdvCompleteInfo.PrintMode`), and **Payment already uses `pdv.PrintMode`** in the Fatourati request
  (`FatouratiRequestMapper.cs:50`).

So the read path is end-to-end complete. B is *only* the missing write DTOs — add the two fields through the
`.Extended.cs` create/update DTOs (and the `WithActor` variants the back office uses), thread them through the
manager's positional argument list (the proven drop-trap), and prove the round-trip. The gRPC work is a
regression check, not new plumbing.

---

## Part C — Close the anonymous route that leaks the SoftPOS Android ID  🔴 SECURITY

### What the 401 was actually about
The `401` seen on the theme investigation was **not** the theme route and **not** a bug — it was
`GET /api/merchantconfiguration/{terminalId}/tpe-configuration`, which is correctly gated
(`[RequireActorAccess]`, verified `401` with no token). Nothing is wrong there. **Do not** attach the back
office to it.

The problem is a *different* route, found next to it:

```
GET  /api/merchantconfiguration/cached-terminal-configuration/by-terminal-id/{terminalId}   → 200, NO TOKEN
POST /api/merchantconfiguration/cached-terminal-configuration/invalidate-cache/{terminalId} → 200, NO TOKEN
```

Both were called on live `.132` with **no Authorization header** and both returned `200`.

### Why it is serious
The anonymous `GET` returns the full composed terminal configuration, which includes — verified in the live
payload — every one of these with no token:

- **`terminalSerialNumber` = the device's Android ID.** This is the *same value that logs a SoftPOS in* on
  the `softpos-login` path (the sole-factor login discussed in the CMI thread). Handing it out anonymously,
  keyed by a terminal id, is handing out the login secret.
- `ntfyServerUrl` + `ntfyTopic` — the push channel for that terminal (an SSRF/abuse surface).
- `merchantId`, `merchantActorId`, `merchantName`, `pdvId` — the merchant identity behind the box.
- `softPosMerchantCode` when set.

And the anonymous `POST invalidate-cache` is an **unauthenticated write** — anyone can force cache eviction
for any terminal id, a free cache-stampede lever.

### Root cause
`CachedTerminalConfigurationService` is declared `public class … : ApplicationService` with **no
`[Authorize]` and no `[RemoteService(false)]`**. It was never meant to be an endpoint — it is an internal
collaborator, injected into `TerminalConfigCacheInvalidator` and `TerminalConfigurationAppService`, which are
the *real* gated entry points behind `TerminalConfigurationController` (`[RequireActorAccess]`). ABP's
conventional-controller convention auto-exposed it as public HTTP API purely because it inherits
`ApplicationService` and nothing opted it out.

### The fix
Mark it not-remote so the convention stops publishing it:

```csharp
[RemoteService(false)]
public class CachedTerminalConfigurationService : ApplicationService
```

That removes **both** routes at once. Every real caller is in-process and unaffected. The gated
`{terminalId}/tpe-configuration` and `terminals/{hostId}/configuration` routes on the controller are the
supported way in and keep working.

**Sweep (per the standing rule).** The same "`: ApplicationService` with no `[Authorize]`" shape exists on a
few other MC services — `TerminalConfigurationAppService`, `UserAccessTreeCacheService`,
`UserAccessTreeCalculator`, `SystemKeyAppService`, `FileParserService`. Each must be checked for the same
accidental exposure and either gated or marked `[RemoteService(false)]`; the verdict table (what each one is,
whether it is reachable anonymously, and the disposition) is the deliverable, not just the one route above.
`TerminalConfigurationAppService` in particular is the composed-config service and must be confirmed
gated-or-internal.

This part is independent of A and B and should be committed on its own, first — it is a live leak of a login
secret.

---

## Ordering & provider notes

1. **Part C first**, as its own commit — it is a security fix and needs no decision.
2. **Part B** next — pure defect fix, no migration, no decision.
3. **Part A** on confirmation — the view join, which then needs the PostgreSQL migration on `dev` and the
   hand-authored Oracle twin at the same id on `release/v1.0.5`.

Anything touching the terminal-config **view** (Part A) rides the app deploy, because the view is
re-provisioned at MC startup — no separate DDL step on the environment, but the migration must exist on both
provider chains or Oracle drifts.

## Tests (REQ-06 — every part ships one)
- **C:** a Postman request proving `cached-terminal-configuration/by-terminal-id/{id}` returns `401` with no
  token (today it returns `200`), plus `invalidate-cache` `401`; and a request proving the gated
  `tpe-configuration` still answers `200` for a valid POS session — the must-keep-working case.
- **B:** a unit test writing a PDV through the DTO and reading `PrintMode`/`PrintReceiptTypes` back on the
  terminal config; and a Postman round-trip.
- **A (if approved):** a test that a PDV theme wins over its operator's, and that with no PDV theme the
  operator's is served unchanged (the COALESCE both ways).

## Out of scope
- No change to the theme *schema* or the `/api/theme` API — it already carries everything needed.
- No back-fill of any theme or print value — absence stays absence, resolved by default at read time.
- The sole-factor SoftPOS login and the `SOFTPOS_DEVICE_MISMATCH` token echo are tracked separately; Part C
  reduces their exposure (it stops handing the Android ID out anonymously) but does not close them.
