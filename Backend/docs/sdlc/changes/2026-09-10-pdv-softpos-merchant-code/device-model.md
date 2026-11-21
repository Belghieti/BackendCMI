# SoftPOS device model — one terminal, many devices

**Date:** 2026-09-14 · **For:** Ibrahim Lamrabet (backend lead, CMIBills) · **Branch read:** `dev` (`Backend-dev`)

Companion to [`uniqueness.md`](uniqueness.md) (what the schema declares) and [`live-data.md`](live-data.md)
(what the rows actually are, measured on `.132` on 2026-09-14). This document answers the architecture
question those two raised: **how does "one logical terminal, several devices" get expressed in this
platform, and what does each way of expressing it cost?**

Read-only analysis. Nothing was changed.

---

## The decision gate — ask CMI before anything else

> ### Will CMI issue one 8-digit numeric terminal code per phone?
>
> Every option below hangs on this one answer, and **nothing in the repository can supply it.** It is a
> commercial question for CMI, not an engineering question for us.

`ExternalTerminalId` is not an identifier we mint. Three independent places in the codebase say so:

- `TerminalConsts.cs`, on `HostExternalTerminalIdPrefix` — *"A host has no CMI terminal code of its own
  — it never settles anything, so CMI never issues it one; the hosted rows carry the real codes. The
  prefix keeps a synthesised device code visibly distinct from a code CMI issued."*
- `etc/docker/inspect-terminals.sh:9` — *"ExternalTerminalId — the 8-digit code the TPE sends as
  terminalCode"*.
- `services/payment/CMIBills.Payment/Services/Payments/PaymentsAppService.Extended.cs:2233` —
  `long.TryParse(terminalResponse.ExternalTerminalId, out var externalTerminalIdLong)`, and on failure
  `PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT`. **The code must parse as a number**, so invented
  formats such as `MERCH-01-A` or the `DEV-{serial}` host pattern cannot be used on any row that settles.

The consequence:

| CMI's answer | What follows |
|---|---|
| **Yes — one code per phone** | Option (a), one Terminal row per device. No schema change. This is already the shape in production use; the work is formalising and constraining it. |
| **No — one code per merchant** | Option (a) is impossible as stated, and a Device/credential child table (option b) becomes forced — at the cost of push addressing and per-device identity, detailed in §2. |

Put this question to CMI first. The rest of this document assumes the answer is yes, and says explicitly
where it would change if not.

---

## Verdict

One Terminal row per device is the right model. It requires **no schema change**, it does not contradict
the multi-merchant ADRs, and — the point that reframes the whole question — **it is already what the
platform is doing.** The work ahead is not to introduce a model. It is to write down the rules the model
has been running on informally, and to add the database constraints that should have been protecting it
all along.

---

## 1. How one row per device actually works

### It is already running

This is the single most important fact in the analysis, and it was measured rather than inferred. On
`.132` today, **PDV `1800000003` carries four live terminals**, each with its own terminal code and its
own serial number (`live-data.md:12-20`):

| Terminal code | Serial | What it is |
|---|---|---|
| `18000002` | `N860W0B4946` | physical TPE |
| `18000003` | `06e2ab6a934d214f` | SoftPOS |
| `18000004` | `R5CWC27YRHY` | SoftPOS |
| `18000023` | `a07b21dfac8182a3` | SoftPOS |

One merchant, one point of service, four devices, three of them SoftPOS. Nothing in the schema resisted
it, and two other PDVs already carry two terminals each (`live-data.md:27-31`). `uniqueness.md:51`
states the same thing from the schema side: *"One PDV with many terminals, each its own code and its own
serial. Normal and intended."*

So the recommendation is not "adopt one row per device". It is **"formalise the one-row-per-device model
that is already in production, and constrain it so it stays correct as the fleet grows."** That framing
matters, because it changes the risk profile from "new architecture" to "write down and enforce what
already works".

### The row shape

A second phone for the same merchant is a **Standalone** row: `PdvId` set to the merchant's point of
service, `ParentTerminalId` NULL. That is the model's own definition of a device, stated in the code
that decides whether a terminal gets a notification topic
(`services/posauthentication/CMIBills.POSAuthentication/Services/Terminals/TerminalsAppService.Extended.cs:1079-1080`):

> *"A TPE holds exactly one ntfy WebSocket, so exactly one topic may exist per physical box. **A
> Standalone terminal IS its box** and a Host IS its box, so both register one."*

A phone is a box. One Standalone row per phone is what the model already means by a device, not a
workaround for a gap in it. The role CHECK constraint permits three shapes, and Standalone is the one
that fits without argument:

| Role | `PdvId` | `ParentTerminalId` | Live rows on `.132` |
|---|---|---|---|
| Standalone | set | null | **17** |
| Host (a box several merchants share) | null | null | **0** |
| Hosted (one merchant on a box) | set | set | **0** |

### What each device row carries

| Concern | Mechanism | Per device? |
|---|---|---|
| Companion Actor, created over gRPC at terminal creation | `TerminalsAppService.Extended.cs:1004` | yes |
| ntfy topic — `{ntfyBaseUrl}/{actorId}` | derived `:1961`, registered `:1094` | yes, and each phone holds exactly one WebSocket, which is the one-socket rule satisfied rather than strained |
| Session token, `terminal_id` claim = the row id | `SoftPosLoginService.cs:206-212`; `SessionTokenService.cs:67-76` | yes, so per-device revocation and per-device audit are free |
| Login identity — `SerialNumber`, the ANDROID_ID | `SoftPosLoginService.cs:171` | yes |
| Device-code rebind, for a lost or replaced phone | `SetSoftPosDeviceCodeAsync`, `:1584-1615` | yes |
| Payment attribution — `Payment.TerminalId` | `Payment.cs:48` | yes, so you know which phone took which money |

### What the wire sees

Each device needs its own CMI-issued 8-digit numeric code, and that code travels as `terminalCode`. It
is the key the aggregator and every other system already uses for a terminal
(`POSAuthenticationGrpcService.cs:35` matches `ExternalTerminalId`). Downstream, the aggregator's
last-bill call is made with `(pdvCode, externalTerminalIdLong, serialNumber)`
(`PaymentsAppService.Extended.cs:2248-2254`), so the aggregator does track per terminal, not per
merchant.

The business's notion of "one terminal" maps cleanly onto something the platform already has: **the
PDV**. The point of service is the merchant-level grouping, it is where `SoftPosMerchantCode` is being
added (see [`intent.md`](intent.md)), and it is where the acquirer identity already lives. No new
concept is needed to express "these four devices are one merchant" — that is what sharing a `PdvId`
means.

### What does not fragment, and why the money paths are safe

This is the reassuring half, and it holds for a structural reason: **merchant identity in this platform
is PDV-scoped, never terminal-scoped.** Splitting a merchant across N terminal rows therefore cannot
split its acquirer identity or its signing key.

The Fatourati MAC signing key is stored under `(AquereurID, TypeCanal, ModeID)` — no terminal, no PDV
(`FatouratiSystemKey.cs:15-21`, unique index `MerchantConfigurationDbContext.cs:595`, resolved
`GrpcFatouratiSecretKeyResolver.cs:41-47`). The `AquereurID` itself is derived server-side by walking
`terminalCode → terminal row → PdvId → PDV.ParentActorId → Actor.Code`
(`PaymentsAppService.Extended.cs:143-150` and `:156-200`), never accepted from the request body. All N
devices on one PDV therefore resolve to one operator and sign with one key.

The rest of the settlement surface is terminal-free outright:

| Surface | Finding |
|---|---|
| Payment references and idempotency | No terminal component. `PaymentHelpers.cs:76-77` (`REF_{guid}`), `:177-198` (`{E\|D\|P}-{auth}-{code}`). The duplicate guard on `RefTxFatourati` is global (`PaymentsAppService.Extended.cs:1699-1704`) |
| Receipts | No terminal column; keyed on the payment id — `Receipt.cs:16-51` |
| Refunds | No terminal property anywhere in `Entities/Refunds/` |
| Reconciliation | No terminal column — `ReconciliationBatch.cs:19-43`, `ReconciliationItem.cs:17-63`; matching is by `FatouratiTransactionNumber` |
| Limits and quotas | None enforced anywhere. `ActorPaymentMethod.LimitsOverride` (`:32`) is stored and never parsed in a payment flow; `PaymentMethod.MinAmount/MaxAmount` are never checked |
| Menu | Inherits from the PDV at no cost — see §1.6 |

There is no `GroupBy` and no `Sum` over payments anywhere in `services/payment/`. **Nothing
double-counts.**

### What does fragment — the honest cost list

`Payment` persists both identifiers — `Payment.cs:46` `TerminalRef` (the wire code) and `:48`
`TerminalId` (the row GUID) — so every payment is stamped with the one phone that took it. Seven
consequences follow, and each is either a small fix or a rule to adopt.

**1. Payment history fragments.** Each phone sees only its own sales.
`AccessibleActorScopeResolver.cs:118-140` returns `{ terminalId }` for a Standalone row and widens the
set **only** along `ParentTerminalId`. The fix is to widen by `PdvId` for terminal sessions — one file —
but it is a deliberate authorization decision, not a patch: it would let every phone see the merchant's
whole history. That needs sign-off before it is written.

**2. Cross-device confirm and cancel return null and strand the payment.** The state lookups are keyed
on `TerminalRef` (`EfCorePaymentRepository.Extended.cs:41-60`, `:63-82`, `:253-274`, `:285-316`). A
payment begun on phone A cannot be confirmed or cancelled from phone B. For SoftPOS this is probably the
*correct* behaviour — the phone that starts a transaction finishes it — but it must become a stated rule
rather than an accident, and the refusal should be legible instead of surfacing as "not found".

**3. Configuration is whole-set, so partial per-device affectation silently truncates the catalogue.**
This is the sharpest trap in the model and it deserves care. The terminal-configuration view resolves
nearest-wins by choosing a **winning actor** and then taking that actor's **entire** set
(`Migrations/PostgreSQL/20260813120000_FixTerminalConfigViewPaymentMethodIsActive.cs:24-47` for modes,
`:64-90` for methods, and the joins at `:104-107` and `:55-58` that make it all-or-nothing). One enabled
terminal-level row means that device inherits **nothing** from the PDV — the partial set becomes the
whole set, with no error and no warning. A phone configured with "just card" quietly loses every other
method the merchant offers.

> **Rule: for SoftPOS fleets, affect payment methods and modes at PDV level only, never at terminal
> level.** If one phone genuinely must differ, you have to restate that phone's complete catalogue.

**4. Payment's auth-requirement cache goes stale per device.**
`AuthRequirementResolver.InvalidateAsync` (`:61-67`) evicts a single actor id and does not fan up or
down, with a 60-second TTL (`:84`). MerchantConfiguration's terminal-config cache does **not** have this
problem — `TerminalConfigCacheInvalidator.InvalidateByActorAsync` (`:68-85`) fans down correctly through
`EfCoreTerminalActorHierarchyRepository.cs:57-58`
(`Where(t => !t.IsDeleted && (t.ActorId == actorId || t.PdvId == actorId || t.ParentActorId == actorId))`),
so a PDV-level change evicts every device row under that PDV. Only Payment's resolver leaves devices
briefly divergent.

A separate pre-existing gap in the same area: `TerminalConfigCacheInvalidator.InvalidateAllTerminalsAsync`
(`:48-60`) has **no caller anywhere**, so a global `MenuLine` catalogue change clears only on the 30-minute
TTL (`CachedTerminalConfigurationService.cs:63-66`). N devices simply multiply the stale entries.

**5. The aggregator's last bill is per device**, keyed `(pdvCode, externalTerminalIdLong, serial)`
(`PaymentsAppService.Extended.cs:2248-2254`). Whether phone 2 should be able to pull phone 1's last bill
is a product question, not a technical one.

**6. The back office reads N terminals, not one merchant.** `GetListAsync` folds only the Host axis
(`TerminalsAppService.Extended.cs:59-82`, `NestHostedTerminalsAsync`). The same pattern keyed on PDV
instead of host would group a merchant's devices. Read-model change, no schema.

**7. Actor sprawl** — one Actor and one topic per phone (`:1004`, `:1094`). This is the accepted cost,
and it is what buys per-device authentication, per-device push and per-device revocation.

### The menu and the bill group cost nothing per device

Two pieces of configuration inherit cleanly and need no per-device work at all, which is worth stating
because it is the opposite of item 3.

**The menu** resolves **per line**, so partial overrides are safe here. The chain is built per terminal
from `Terminals.ActorId` (`ActorMenuLineVisibilityResolver.cs:39-43`) and falls through to the PDV actor
when the terminal actor has no explicit row for that line (`MenuVisibilityResolution.cs:53-61`). The
default is visible, so hiding needs a row and showing does not
(`MenuVisibilityResolution.cs:14-15`). N device rows sharing a PDV need **zero** extra menu rows to
behave identically; differentiating one phone costs one row per line on that phone's actor, bounded by
the unique index `(ActorId, MenuLineId) WHERE IsDeleted = false`
(`MerchantConfigurationDbContext.cs:474-484`).

**The bill group** is a string on the terminal row (`bill_group_id = 25` in
`Grpc/InBound/Protos/posauthentication.proto:49`), with a PDV twin
(`PointsOfService.Extended.cs:33`). The walk is Terminal, then PDV, then Operator
(`BillsAppService.Extended.cs:245-284`). Leave `BillGroupId` blank on all N device rows and they inherit
the PDV uniformly, which is what today's fleet does. One trap to know: this walk falls through on an
**empty result** rather than on absent configuration (`:260`, `:277`), so a device with a populated but
empty bill group silently inherits the PDV's bills, and each level is wrapped in
`catch { LogWarning }` (`:253-256`, `:287-290`) so a failing level degrades rather than surfacing.

### The one money bug that N devices makes reachable

`CanalID` is inside the signed MAC (`FatouratiMacHelper.cs:44`, `:75`, `:105`; envelopes at
`FatouratiEnvelopeBuilder.cs:52`, `:95`, `:207`), and it is sourced two different ways:

- `getImpayes` — **derived server-side**: `CanalID = payment.PdvCode`
  (`FatouratiRequestMapper.cs:174`, `:358`). PDV-scoped, identical across all devices, safe.
- `setConfirmation` and `setAnnulation` — **taken from the device request body**
  (`FatouratiRequestMapper.cs:80`, `:135`, fed by `UpdatePaymentStatusDto.cs:18`).

If N phones each send their own terminal code there instead of the PDV code, each produces a *different
MAC for the same merchant*, and only the value CMI expects will verify — on the confirmation leg of an
already-authorised payment. This is pre-existing, but one merchant with one device could never
demonstrate it. **Settle it before any fleet goes multi-device.** While in there: four comments in the
mapper describe `CanalID` as "external terminal ID" while the code assigns `PdvCode`. The comments are
wrong and should be corrected in the same change.

---

## 2. The alternatives

### (a) One Terminal row per device — recommended

**What it costs.** N CMI-issued numeric codes, the seven items in §1.7, and the data cleanup in §3. The
DDL itself is free — `Terminals` holds 111 rows, 17 of them live (`live-data.md:134-139`).

**What it breaks.** Nothing today. It is the shape already in production on `.132`, running four
terminals on one PDV.

**What it forecloses.** Nothing. A grouping layer can always be added above per-device rows later — that
is items 1 and 6, both read-model changes. The reverse is not true, which is the decisive asymmetry
against option (b): devices that were never separately identified cannot be un-merged afterwards, because
the history that would tell them apart was never recorded.

**Why it does not contradict the multi-merchant ADRs.** ADR-001 rejected *"Device table + N siblings — N
ntfy topics per box; the TPE cannot hold N WebSockets"*
(`_bmad-output/planning-artifacts/arch-multimerchant-tpe.md:59`). That objection is about **one device
holding N topics**, which is genuinely impossible. **N devices each holding one topic is fine**, and is
exactly what option (a) does. Option (a) satisfies ADR-001 and ADR-002 rather than reopening them. It is
option (b) that collides with them.

### (b) A Device or credential child table under one Terminal

Argued honestly, because it does fix real things. One code, one actor, one configuration, one history,
one aggregator identity — it dissolves items 1, 2, 3, 5 and 6 of §1.7 at a stroke.

**What it costs.** Three things, and the first is disqualifying on its own.

*Push addressing breaks.* One Actor means one topic, so N phones subscribe to the same topic and **all**
of them receive every push. There is no server-side way to address one phone. `TpePushPayloadBase.cs:7`
states the constraint — *"A TPE holds exactly one ntfy WebSocket"* — and
`NotificationApiClient.cs:61-102` addresses pushes by `UserId = hostTerminalId`. For the TPE_PUSH payment
mode this is a functional break, not an inconvenience: a payment meant for the phone in the customer's
hand buzzes every phone in the shop.

*Per-device identity disappears from the session.* The token carries only `terminal_id`
(`SessionTokenService.cs:67-76`), so the server cannot tell which phone is acting. No per-device
revocation when a phone is lost, no per-device audit, and `Payment.TerminalId` stops telling you which
device took the money.

*It reopens ADR-001*, whose rationale holds here unchanged
(`arch-multimerchant-tpe.md:51-59`): the topic, the config-override scope and the authorization filter
all key on an Actor, which a terminal row already has, so *"A Device entity would have to be promoted to
an Actor — new ActorType, new gRPC create path, new position in the hierarchy walk — to recover what
already exists."*

**What it forecloses.** Per-device anything, permanently, for every device provisioned under it.

**When it becomes the right answer anyway.** If CMI will not issue one code per phone, option (a) is off
the table and this becomes the forced choice — with push addressing as a problem to solve rather than a
reason to decline.

### (c) Reuse the Host/Hosted role shapes for devices

This does not work, and it fails on four independent counts rather than one.

*A hosted row may not carry a serial number.* `TerminalsAppService.Extended.cs:1208-1214` throws
`HostedSerialNumberNotAllowed` — *"The serial number belongs to the host, not to a merchant on it. Leave
it empty on a hosted terminal."* SoftPOS login is serial-only (`SoftPosLoginService.cs:171`), so **a
hosted row can never log in as a SoftPOS device.** `ApplyHostedShapeAsync` also forces `isSoftPos: false`
(`:1324-1331`).

*The unique index forbids exactly what is needed.*
`IX_Terminals_ParentTerminalId_PdvId_Active` means one merchant may appear at most once on a given host,
which is precisely the rule that stops two devices serving the same merchant. It is guarded in C# as
well, at `:1256-1276` (`DuplicateHostedMerchant`).

*The axis is transposed.* Host/Hosted models **one box, N merchants**. SoftPOS multi-device is **one
merchant, N boxes**. These are not the same relation viewed differently; they are inverses.

*And it is an untested path.* All 17 live terminals on `.132` are Standalone. The Host and Hosted roles
carry **zero rows** (`live-data.md:35-43`). The CHECK constraint, the `(ParentTerminalId, PdvId)` unique
index and the self-referencing foreign key are all built and none of them has ever held a row in anger.
Option (c) would not merely bend the multi-merchant model — it would put the SoftPOS fleet onto
machinery that has never run in production, to express a relationship that machinery was not designed
for.

**What it forecloses.** Genuine multi-merchant boxes, since making it work would require deleting the
index and the serial rule that define them.

### Side by side

| | (a) Row per device | (b) Device child table | (c) Host/Hosted |
|---|---|---|---|
| Schema change | none | new table + Actor promotion | none, but invariants deleted |
| Already in production | **yes, 4 terminals on one PDV** | no | **no — zero live rows** |
| Per-device push addressing | works | **breaks** | n/a |
| Per-device revocation and audit | works | **lost** | n/a |
| SoftPOS login | works | needs rework | **impossible** |
| Merchant history in one place | needs item 1 | free | free |
| Config duplication | avoid by configuring at PDV | none | n/a |
| Needs N CMI codes | **yes** | no | n/a |
| Contradicts ADR-001 / 002 | no | yes | yes |
| Reversible later | yes | **no** | no |

---

## 3. The uniqueness that should exist

### The principle

**A uniqueness tuple must equal the lookup tuple it protects.** This is not a general preference; it is
what decides the shape of the most important index below. SoftPOS login resolves a device by
`SerialNumber` alone, with no PDV in the query (`SoftPosLoginService.cs:171`). A uniqueness rule scoped
to `(PdvId, SerialNumber)` would therefore be useless — it would permit exactly the duplicate that breaks
login. The serial index must be **global**.

The urgency comes from the failure mode. ABP's `FindAsync(predicate)` is a `SingleOrDefault`, so two
rows with the same serial do not make login pick one — **they make it throw**, and the controller turns
that into an opaque 401 with no code and nothing useful in the log. The single factor that authenticates
a SoftPOS device is the one column in this table with no uniqueness guarantee, and duplicating it breaks
login for *both* devices at once, silently. This is live on `dev-cmi` right now, where two rows hold
serial `a07b21dfac8182a3`.

### What to add

| # | Constraint | Status | Why it has to exist |
|---|---|---|---|
| 1 | `SerialNumber` UNIQUE where live **and non-empty** | **add — urgent** | Sole SoftPOS credential; the lookup is `SingleOrDefault` and throws on duplicates. Must be global, per the principle above. Empty must be excluded because `TerminalsAppService.Extended.cs:992` legitimately writes `string.Empty` for a SoftPOS awaiting its device code |
| 2 | `ExternalTerminalId` UNIQUE where live | exists | One live row per wire code; each device needs its own |
| 3 | `(ParentTerminalId, PdvId)` UNIQUE where live and parent not null | exists — **leave alone** | Filtered on parent not null, so it does not constrain Standalone device rows |
| 4 | `Actors (Code, ActorTypeId)` UNIQUE where live | **add** | Enforced in C# only (`ActorsAppService.Extended.cs:118`, `:139`) with no database backstop. Option (a) creates one Actor per device (`:1004`), so the race widens exactly as the fleet grows |
| 5 | `PointsOfServices (ActorId)` UNIQUE where live | **add** | See below — this one is worse than it looks |
| 6 | `Terminals.PdvId` FOREIGN KEY | **add** | See below — this one is missing entirely |

Do **not** add anything keyed `(PdvId, …)` that caps rows per PDV. Many devices per PDV is the entire
point, and nine PDVs already run more than one terminal.

### Why #5 is not hygiene — it is the view's grain, and it is already broken

The terminal-configuration view joins
`LEFT JOIN "PointsOfServices" pos ON t."PdvId" = pos."ActorId"`
(`20260813120000_FixTerminalConfigViewPaymentMethodIsActive.cs:151`). Its one-row-per-terminal grain
holds only because `PointsOfServices.ActorId` happens to be unique in the data. There is no index
enforcing it (`MerchantConfigurationDbContext.cs:339`), and the same is true of `Operators.ActorId`
(`:268`).

It is not hypothetical. Two live terminals, `91009108` and `91009109`, both carry
`PdvId = 3a1c03c2-dd6b-eb90-48a9-4b67ef4926c9`, and **six live `PointsOfServices` rows answer to that
`ActorId`** (`live-data.md:79-90`). Which point of service those two terminals belong to depends on which
row the query happens to return — and with it the limits, the print mode, the bill group and the token
TTLs. Any lookup written as `FindAsync(p => p.ActorId == pdvId)` throws there, the same `SingleOrDefault`
shape that breaks SoftPOS login on `dev-cmi`.

Under option (a) the blast radius of this is N devices instead of one. It also sits directly on the
acquirer-identity path: `EnsureTerminalBelongsToPdv` compares `terminal.PdvId == pdv.ActorId`
(`PaymentsAppService.Extended.cs:207-217`), and the `AquereurID` walk runs through the same join. This is
a money-safety constraint, not a tidiness one.

### Why #6 is missing entirely

**`Terminals.PdvId` has no foreign key at all** (`live-data.md:59-60`). It is the column that decides
which merchant a payment belongs to, and the database does not check that it points at anything. Six of
seventeen live terminals point at a PDV that does not exist (`live-data.md:64-77`), one of them at
`3fa85f64-5717-4562-b3fc-2c963f66afa6` — Swagger's default GUID, which means somebody pressed Execute.
None of those six needed a bug to get in, and a foreign key would have refused all of them.

### What can actually be applied today

Three of the four new constraints cannot be created until the data is cleaned, and **the cleanup is the
larger half of the work** (`live-data.md:118-127`):

| Constraint | Applies to `.132` as it stands? |
|---|---|
| `SerialNumber` unique among live rows | **yes** — no live duplicates. Duplicates exist only among soft-deleted rows (`R5CWC27YRHY` is live once and deleted once), which is the proof that the `IsDeleted = false` predicate is not optional |
| `Actors (Code, ActorTypeId)` unique among live rows | **no** — 10 groups violate it |
| `PointsOfServices (ActorId)` unique among live rows | **no** — one group of six violates it |
| `Terminals.PdvId` foreign key | **no** — six rows violate it |

Most of the `Actors` duplicates are obvious junk, but one group is not: **four live operators share code
`987`** — "Fatourati", "APP", "Test", "FMA" — spread over seven months (`live-data.md:99-111`). Nothing
points at any of them today, so nothing is broken, but `987` is the Fatourati operator code in the
payment-key work. Note the direction carefully: the `AquereurID` derivation reads a code *from* a known
actor id and is therefore safe, while `GetOperatorByMerchantCodeAsync` resolves *by* code and is
ambiguous. Clean this before it matters.

`dev-cmi` needs its own pre-flight independently: its duplicate serial `a07b21dfac8182a3` is a fourth
failure, on the one constraint `.132` would accept cleanly.

### Both provider lines

The migration template is
`services/posauthentication/CMIBills.POSAuthentication/Migrations/PostgreSQL/20260822090000_AddTerminalParentTerminalId.cs`,
which carries **both dialects in one file**, selected from `Migration.ActiveProvider` (`:84-98`, helpers
`:255-259`). PostgreSQL gets a partial unique index (`:156-169`); Oracle gets the function-based
equivalent over `CASE WHEN … END` (`:226-237`), which reproduces partial semantics because Oracle does
not index an all-NULL key. The Oracle twin for the release chain was hand-authored in commit `5cd1b47`.

Gate every environment before applying: `Migrations/PreflightAudit/preflight_multimerchant.{postgres,oracle}.sql`
and `etc/docker/inspect-terminals.sh`. **The indexes will refuse to build while duplicates exist. That is
the point.**

One gap worth knowing, though it does not block any constraint proposed here: **MerchantConfiguration has
no `Migrations/Oracle/` directory at all on `dev`.** The terminal-configuration view exists only as
PostgreSQL raw SQL, and the golden-master gate pins only that text (SHA-256 `fa9f44f1…` at
`MenuTests/TpeConfiguration/TerminalConfigurationViewGoldenMasterTests.cs:44`). Any change that adds a
column to the view — the `SoftPosMerchantCode` work, for instance — needs a hand-authored Oracle twin
with nothing gating it. None of the six constraints above touches the view.

---

## 4. Risks and unknowns

### The commercial gate

**Will CMI issue one 8-digit numeric terminal code per phone?** Unknown, unanswerable from the
repository, and it blocks everything. See the top of this document.

Two adjacent questions in the same conversation: does the aggregator require each terminal code to be
pre-registered on its side, and does the deployed SoftPOS app assume one code per merchant? On the
second, the repo is mildly encouraging — `SoftPosLoginRequestDto.TerminalCode` is documented as vestigial
(`:15-22`) and the phone receives its code in the login *response*
(`SoftPosLoginService.cs:259-260`), so it may not care. But that is the TPE team's answer to give, not
ours.

### A latent Oracle defect — deduced, needs one query to confirm

Three verified facts point at a fourth I could not test:

1. `SerialNumber` is `IsRequired()`, therefore `NOT NULL NVARCHAR2(100)` on Oracle
   (`Data/POSAuthenticationDbContext.cs:92`; snapshot `Migrations/POSAuthenticationDbContextModelSnapshot.cs:239-243`).
2. Oracle treats `''` as NULL.
3. `TerminalsAppService.Extended.cs:992` writes `string.Empty` when a SoftPOS is created without a device
   code, and `ApplyHostedShapeAsync` (`:1324`) writes it for every hosted row.

That insert should raise **ORA-01400** on the Oracle line, which would break the natural provisioning
flow for option (a) — create the row now, enrol the phone later — as well as the hosted-row shape itself.
I found no Oracle empty-string handling anywhere in the service. Confirm on QA before relying on either.

### Security issues that get worse as the device count grows

All three are pre-existing. None is caused by option (a); each is amplified by it.

`SetSoftPosDeviceCodeAsync` (`:1584`) carries `[Authorize(Terminals.Edit)]` but **no**
`[RequireTerminalActorAccess]`, unlike `CreateWithActorAsync` (`:882`) and `UpdateWithActorAsync`
(`:1392`). Any holder of `Terminals.Edit` can rebind any SoftPOS in the fleet to a device code of their
choosing, and that code is the entire login credential. It also does not revoke the previously bound
device's sessions.

`UpdateTerminal` over gRPC (`POSAuthenticationGrpcService.cs:82-136`) writes `SerialNumber`,
`ExternalTerminalId`, `Imprint` and `PublicKey` with no uniqueness, immutability or role checks,
bypassing every guard in the application service. This is the most plausible route by which `dev-cmi`
acquired its duplicate serial, and it will keep re-introducing duplicates after the index is added unless
it is closed in the same change.

SoftPOS login performs **no role check**. A Host row created with `TerminalTypeCode = "SoftPOS"` gets
`IsSoftPos = true` (`:909-910`) and a required serial (`:1171-1177`), so it satisfies both `:171` and
`:180` and is issued a token. The physical-terminal path has an explicit, argued role guard
(`TPEAuthenticationAppService.Extended.cs:85-94`); it was never carried over to SoftPOS.

### Product questions this analysis cannot settle

Should a merchant's devices share one payment history (item 1 of §1.7)? Should phone 2 be able to pull
phone 1's last bill (item 5)? Both are business decisions with a small implementation either way.

### Smaller things worth knowing

`Imprint` is `""` for every SoftPOS row (`:995`) and `verify-reference` recomputes rather than reading
the stored column (`:326`), so it is inert here. But `SetSoftPosDeviceCodeAsync` changes the serial
**without** recomputing the imprint (`:1607`), which stops being benign the moment a SoftPOS ever gets a
real one.

The terminal-configuration view has **no `IsDeleted` filter on `Terminals`**, so a retired phone's
configuration row persists in the view.

`print_mode` is NULL on a Host row (`20260813120000_…cs:140`) while the CLR property is a non-nullable
enum mapped `HasConversion<int>()` (`Entities/Views/TerminalConfigurationView.cs:29`,
`MerchantConfigurationDbContext.cs:433`), and `GetHostConfigurationAsync` reads a host row through
exactly that mapping (`TerminalConfigurationAppService.cs:128-130`). Device rows always carry a `PdvId`
and are unaffected, but this should be verified against a real host row before that route is used.

Finally, `AGENTS.md:80` records the serial of SoftPOS `18000003` as `bb71532fc918c31c`; the live database
says `06e2ab6a934d214f`. The fact file has drifted from the data and should be corrected.

---

## 5. Suggested sequencing

1. **Put the terminal-code question to CMI.** Everything below assumes the answer is yes.
2. Run `etc/docker/inspect-terminals.sh` and the pre-flight audit on every environment. Clean the
   `dev-cmi` duplicate serial, the six dangling `PdvId` values, the six-row `PointsOfServices` group and
   the ten duplicate actor codes — including the four operators sharing `987`. This is the bulk of the work.
3. Add the constraints, dual-dialect in one file on the `20260822090000` template: `SerialNumber` first
   (it applies cleanly on `.132` today and closes the login hazard), then `Actors`, `PointsOfServices`
   and the `Terminals.PdvId` foreign key as their cleanups complete.
4. Close the gRPC `UpdateTerminal` bypass and scope `SetSoftPosDeviceCodeAsync`, or the write paths that
   created the duplicates will keep fighting the new indexes.
5. Settle `CanalID` on confirmation and annulment — derive it server-side from the PDV, as `getImpayes`
   already does — and fix the four misleading comments.
6. Then take items 1 and 5 of §1.7 to the business as product questions, and adopt the PDV-level
   configuration rule from item 3 as written policy.

Per REQ-06, each of these ships with a Postman collection asserting the behaviour, including the cases
that must keep working: a single-device merchant, a four-device merchant on one PDV, and a login attempt
against a duplicated serial.
