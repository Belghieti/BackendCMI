# Spec — expose `pdvCode` on payments, and list a terminal's sessions

Scope of this spec: **A** and **C** from the intent. **B** (créanciers grouped for a backoffice
caller) is held until the backoffice dev answers open question 1 — if the flat list of authorised
créances carries his screen, B is never built, and building it first would be the waste.

## Approach — and why over the obvious alternative

**A · `pdvCode` on payments.** The obvious alternative — the one the backoffice document proposes — is
to add a `pdvId` to `PaymentDto` and populate it from the terminal at collection time. That is a
migration, a backfill of 4 110 rows, and a new write path. It is unnecessary: `Payment.PdvCode` is
already written on every payment (4 109 of 4 110) and has been for the life of the table. The change
is therefore read-side only — map the column, add the filter — and carries no data risk at all.

Named `pdvCode`, not `pdvId`, because it is the PDV's **code** (`"1800000003"`), not its key. Calling a
code an id is how the next person writes `Guid.Parse` on it, which is a mistake this platform made
today in a different place.

**C · sessions list.** `SessionTokenService.GetActiveTokensForTerminalAsync(terminalId)` already
returns the live sessions with everything the mockup asks for. The work is an HTTP surface and a
**projection** — not a serialisation of `SessionTokenInfo`, which carries the session `Token` in clear.
Returning that object directly would publish every live session token of a terminal to anyone holding
the backoffice read permission. The DTO therefore names its fields explicitly and the token is never
one of them.

The mockup's `userId` / `userName` are dropped rather than invented: a POS session is held by a
*terminal*, not a user, and there is no user identity to report. The DTO carries what the session
actually knows — when it opened, when it was last used, from which IP, how many times, and its trust
level.

## Interfaces / contracts affected

| contract | change | breaking? |
|---|---|---|
| `PaymentDto` | `+ string? PdvCode` | no — additive field |
| `GetPaymentsInput` | `+ string? PdvCode` | no — optional filter, defaults null |
| `IPaymentRepository.GetListAsync` / `GetCountAsync` | `+ string? pdvCode = null` | no — defaulted parameter, existing callers unchanged |
| `GET /api/payment/payments` | `+ PdvCode` query filter | no |
| `GET /api/posauthentication/terminals/{terminalId}/sessions` | **new** | no — new route |
| `TerminalSessionDto` | **new** | — |

`TerminalSessionDto`: `id`, `terminalId`, `status`, `sessionType`, `scope`, `openedAt`, `expiresAt`,
`lastUsedAt`, `usageCount`, `ipAddress`, `userAgent`, `trustLevel`, `isHardwareAuthenticated`.
(`sessionType`, not `tokenType` — renamed during implementation so the test forbidding any
credential-shaped property name needs no exception, and an exception is where the next leak fits.)
Deliberately **no** `token`, no `claims`, no `metadata`, no `hardwareFingerprint`.

## Data & environments

- `.132` only. No migration, no data script, no CMI environment touched.
- `Payments`: 4 110 rows, 4 109 with a `PdvCode`, 9 distinct values, **405 empty** — the filter must
  treat empty as "unknown", never error, and the list must keep returning those rows when unfiltered.
- Sessions live in the distributed cache (Redis), not in a table; the list is therefore "currently
  live", not an audit history. The route documents that.

## Open concerns (things we are unsure about)

1. **Does `GetActiveTokensForTerminalAsync` enumerate reliably?** It reads a distributed cache; the
   commented-out block next to it hints an earlier index-by-terminal design was abandoned. If it turns
   out to return only a partial set, the route is still correct but the screen is misleading — to be
   confirmed against a terminal with a real live session before the route is announced.
2. `RevokeAllSessionsAsync` and this read must agree on what "active" means. If revoke blacklists
   rather than deletes, a revoked session could still appear. To verify in the same pass.
3. Permission for the new route: `POSAuthenticationPermissions.Terminals.Default`, gated at the
   **controller**. The attribute goes on the controller action and **never** on an app-service
   method — the in-process-call trap that produced three defects today.

   **Amended during implementation.** The spec originally also called for `[RequireActorAccess]` so a
   scoped backoffice user could not read another operator's terminals. That attribute **does not exist
   in POSAuthentication** — it lives only in MerchantConfiguration and Payment. Porting it is a change
   of its own, not a line in this one. So the route ships with the permission check only, and the
   accepted interim is: **any account holding `MerchantConfiguration`-equivalent terminal read rights
   can list any terminal's sessions, not only its own operator's.** That is a scope leak of session
   metadata (terminal id, IP, timestamps — never the token).

   It is shipped rather than blocked because the neighbouring routes on the same controller
   (`revoke-session`, `revoke-all-sessions`) currently have their `[Authorize]` **commented out** as
   `🔧 TEMPORAIRE` and are fully anonymous: an authenticated read is strictly an improvement on its own
   surroundings. Porting `RequireActorAccessAttribute` to POSAuthentication — and un-commenting those
   two — is the follow-up intent this change should hand over.

## Rejected alternatives

- **Adding a `PdvId` GUID and backfilling from the terminal** — the data already exists as a code;
  this would add a second representation of the same fact and a migration for nothing.
- **Returning `SessionTokenInfo` directly** — publishes live session tokens. Not negotiable.
- **Putting the session list on the existing `TPEAuthenticationAppService` as a plain public method** —
  it would be auto-exposed and would need an `[Authorize]` on the method, which ABP also enforces on
  in-process calls. Controller action over an explicitly de-exposed service method instead.

## Test strategy (0 regression)

- Payment unit suite green and seen (684 today) — the repository signature change touches every
  existing call site by default value, so a green suite is the regression proof.
- POSAuthentication suite green and seen (523 today).
- New unit tests: `pdvCode` round-trips onto the DTO; the filter narrows and, when null, does not;
  the session projection **never** emits the token (asserted by reflecting over the DTO, so a future
  field addition cannot reintroduce it).
- `tests/postman/backoffice-ecarts.postman_collection.json`: the payments list filtered by a real
  `pdvCode` returns only that PDV; unfiltered still returns everything including the 405 empties; the
  sessions route answers for a terminal with a live session and refuses anonymously.
- Must-keep-working: `GET /api/payment/payments` with no new parameter behaves exactly as before.

## Sign-off

Requested from Ibrahim Lamrabet. Item B explicitly excluded pending the backoffice dev's answer.
The anonymous `cached-terminal-configuration` read is **not** in this change.
