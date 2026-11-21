# Pattern sweep — "wrote it, then read it back with a query, in the same unit of work"

**Asked for by the requester (2026-09-09):** *"analyse code for similaire error pattern alllways when this happen"* —
whenever a defect is fixed, sweep the repo for the same shape rather than only the reported instance.

**Scope:** every production file under `services/*/` on `dev` (tests, `bin`, `obj` excluded). Read-only.

## The mechanism, confirmed

ABP 9.2.0, and no repository in this repo overrides `GetAsync` / `FindAsync`:

- A domain manager's `CreateAsync` calls `repository.InsertAsync(entity)` **without `autoSave`**. Inside the ambient
  unit of work the row is only a tracked `Added` entry — nothing has reached the database.
- `IRepository.GetAsync(id)` defaults to `includeDetails: true`, which takes the `WithDetailsAsync().FirstOrDefaultAsync(...)`
  LINQ path — a SQL round trip — **not** `DbSet.FindAsync`, which would have consulted the change tracker first.
- So the query cannot see the pending insert, and throws `EntityNotFoundException` for a row that exists in memory.

**35 of 36 Suite-generated managers insert without `autoSave`** (the exception is `CreditorThemeManager`, which passes
`autoSave: true`). That is not itself a defect — it is the ABP convention, and it is what lets a caller compose several
writes into one commit. The defect is a *consumer* that then reads its own unsaved write back **through a query**.

## Findings

| # | Verdict | Where | What happens |
|---|---|---|---|
| 1 | **FIXED** (this change) | `payment/.../ActorPaymentModes/ActorPaymentModesAppService.Extended.cs:94→98` | `base.CreateAsync` → manager insert (no save) → `GetAsync(dto.Id)` → 404 on every create carrying an `AuthRequirement`; the create rolled back with it. |
| 2 | **FIXED** (2026-09-09, second attempt) | `payment/.../Payments/PaymentsAppService.Extended.cs:2256-2262` and `:2271-2278` | `payment.MarkAsFailed(...)` → `InsertAsync(payment)` **without `autoSave`** → `throw new BusinessException(...)`. The throw aborted the unit of work, so the failed-payment audit row was **never written**. Now written by `PersistFailureRecordAsync` in its own committing unit of work. The sibling paths at `:1121`, `:1763`, `:2647` pass `autoSave: true` on exactly this move — the inconsistency is the tell. Reached from `RetrieveLastBillFatouratiAsync` (`:2126`), the TPE push flow. |
| 3 | **FIXED** (2026-09-09) | `merchantconfiguration/.../Bills/BillsAppService.Extended.cs:508-509 → 531 → 578` | Bulk/CSV bill import snapshots `existingBillRefs` from the database, checks each row against that snapshot, then `InsertManyAsync(autoSave: true)`. The snapshot was never updated inside the loop, so **two rows with the same `Reference` in one file both passed and both inserted**; cross-batch duplicates were caught, intra-batch were not. Now: first row wins, later ones reported with their own message, the file is not rejected. |
| 4 | SAFE (same shape, different path) | `merchantconfiguration/.../TerminalTypes/TerminalTypesAppService.Extended.cs:38→41`, `ActorPaymentModesAppService.Extended.cs:117→120` | `base.UpdateAsync` → `GetAsync(id)`. Safe only because the row already exists, so the query returns it and EF identity resolution hands back the same tracked, already-modified instance. A wasted round trip — and byte-for-byte the shape that becomes finding 1 the moment it is copied onto a `CreateAsync`. |

**Everything else is clean.** All other `base.Create/Update/Delete` overrides (ActorPaymentMethods, UserActorAssignments,
Actors, Terminals) read *before* they write or not at all. Every uniqueness / limit check in the repo queries **before**
the insert — there is no post-insert check that would silently always pass. Distributed events are outbox-backed in all
15 modules, so handlers run post-commit in their own unit of work; the "handler reads a row its publisher hasn't
committed" family does not exist here. No `[UnitOfWork(IsDisabled = true)]` anywhere; the `Begin(requiresNew: true)`
scopes (reconciliation job, status handler, event publishers, refunds) are fresh committing units of work with no
write-then-read pair inside them.

Two adjacent observations, neither in this class: `TPEAuthenticationAppService.cs:105`+`:114` inserts the same auth
challenge twice (benign — `Add` on an already-`Added` entity is a no-op — but misleading); and
`TimeoutConfigAppService.cs:75-76`, `:114-117` plus `TerminalTypesAppService.Extended.cs:44` evict a cache **before**
the unit of work commits, so a concurrent read in that window re-caches the pre-write value for the full TTL.

## Findings 2 and 3, closed

**FINDING 2 — FIXED 2026-09-09**, on the second attempt. `PersistFailureRecordAsync` writes the record in its own
committing unit of work (`Begin(requiresNew: true, isTransactional: true)`), the pattern `PaymentStatusHandler` and
`ReconciliationBatchJob` already use, so it commits before the exception is thrown. Safe at these two sites because the
entity is NEW — constructed in the method, never tracked by the outer context — which is the hazard
`WarnIfTheFailureRecordIsAtRisk` warns about; do not reuse it for an entity the request LOADED. The two characterization
tests that recorded the loss now assert the record survives.

**And a caveat worth more than the fix.** The test that was supposed to distinguish the real fix from the fake one
does not: with the production code swapped back to `autoSave: true`, it stays GREEN, because the SQLite test host does
not give `IsTransactional` a rollback that reaches the row. **On this host the two are indistinguishable.** The
transaction dimension has to be checked on PostgreSQL — and **that attempt failed too, for a different reason**:
`GET /api/payment/last-bill-fatourati` on `.132` answers `AGGREGATOR_TOKEN_NOT_FOUND` before it reaches the
enabled-methods check, because the aggregator holds no last token for the test terminal. So the branch is not reachable
with dev data at all. Verifying it needs CMI TEST with a prepared terminal (aggregator returns a last token, hierarchy
has no enabled PUSH method) or a Postgres-backed integration host. **Recorded as unverified rather than implied**: the
fix rests on construction — the write commits before the throw — not on observation. The first attempt is kept below because the reasoning is the useful part.

- **The first attempt: `autoSave: true` alone — WRONG, and the tests said so.** Adding `autoSave: true` to the two
  sites made `RetrieveLastBillFatouratiCharacterizationTests` fail, and the reason is the interesting part: with
  `autoSave` the row is written *inside the ambient transaction*, and the `throw` that follows abandons the unit of work,
  so a transactional node rolls it back anyway. The change only looked like a fix because the SQLite test host does not
  wrap the unit of work in a transaction — it would have shipped a green build and an audit row that still vanishes on
  Postgres. The two characterization tests state this outcome deliberately: *"The insert carries no autoSave and the
  throw abandons the unit of work, so the Failed row is NOT committed. Recorded as observed, not assumed."* Reverted.
  <br>The service's own `WarnIfTheFailureRecordIsAtRisk` doc (`PaymentsAppService.Extended.cs:635-666`) already names the
  real fix: *"taking the write out of the request's cancellation scope, and doing that safely means loading the entity
  inside its own unit of work so it never crosses a DbContext boundary."* That is the ticket — a separate committing unit
  of work for the audit row, with a test that reads it back after the exception on a **transactional** provider, not the
  SQLite host. Anything less is untestable where it matters.
**FINDING 3 — FIXED 2026-09-09.** The requester's call on the open product question was to handle it: first row wins,
later rows are reported with their own message ("an earlier row in this import already uses it"), and the file is not
rejected as a whole — the same outcome shape the cross-batch check already produced, and distinguishable from it in the
report so an operator knows which of the two they are looking at. Three tests in
`MenuTests/Bills/BulkBillImportDuplicateTests.cs`; remove the check and two of them fail.

## The standard this sweep set

A fix is not done until a test fails without it. Applied three times here — ActorPaymentMode 404 (8 of 9 fail on the old
code), bulk-import duplicate (2 of 3), and the `autoSave` non-fix, which is the one that earns the rule: it passed
everything on the SQLite host and would still have lost the row on PostgreSQL. Where a host genuinely cannot tell two
implementations apart, the test says so rather than implying a proof it does not have.
