# Intent — Close the SQL-only-field defect class, and the database performance findings

**Date:** 2026-09-17 · **Services:** MerchantConfiguration, POSAuthentication, Payment · **DB:** PostgreSQL (dev) + Oracle (release)
**Status:** Part 1 DONE · Part 2a DONE · Part 2b investigated + deferred with evidence (indexes already carry most of it; the residual needs a table-function rewrite as a follow-up). Driven by the 2026-09-17 audit.

Every change ships with a test and, for the DB work, a before/after plan measurement. Zero regression:
touched suites green + a Postman collection. Promoted to `release/v1.0.5` by NAME, migrations hand-authored
as Oracle twins at the same id.

## Decisions (locked with the user)
1. **Terminal mode flags stay OFF the DTOs** — `Push/Extractive/DeclarativeModeActive` are redundant;
   payment-mode enablement is configured through **ActorPaymentMode** (per actor × mode). Document them as
   legacy/redundant in code; no DB change.
2. **Index migrations are idempotent and apply at app run.** The MC runtime migrator
   (`CheckAndApplyDatabaseMigrationsAsync`, ABP `EfCoreRuntimeDatabaseMigratorBase`) applies pending EF
   migrations at startup under a distributed lock. The migration uses `CREATE INDEX CONCURRENTLY IF NOT
   EXISTS` (Postgres, `suppressTransaction: true` — CONCURRENTLY cannot run in a transaction) and an
   idempotent PL/SQL `CREATE INDEX` block (Oracle, no `IF NOT EXISTS` before 23c → catch ORA-00955), so it
   is safe on a fresh DB, on a re-run, and on the out-of-band-provisioned CMI schemas.
3. **The view restructure (D1) is in this intent, after the indexes, byte-verified** — the rewritten view
   must return byte-for-byte the same rows as today on real data before it is committed.

---

## Part 1 — the SQL-only-field defect class (code)

Fix every open finding EXCEPT the mode flags, and add the class-level guard so it cannot recur.

| # | Aggregate | Fix | Test |
|---|---|---|---|
| 1 | **Biller** lifecycle flags (`IsCancelable…IsAutoConfirmed`) | add to `BillerCreate/UpdateDto.Extended`, set on the entity in `BillersAppService.Extended` (the `SetAuthRequirement` pattern, not the positional manager) | round-trip + contract |
| 2 | **PointsOfService** `AccessTokenTtlMinutes`/`RefreshTokenTtlMinutes` | add to the WithActor create/update DTOs, entity-set in `PointsOfServicesAppService.Extended` (next to PrintMode) | round-trip + contract |
| 3 | **Terminal** `IsSoftPos` | add to `TerminalDto` (read-gap; it stays create-derived, no write) | contract |
| 4 | **ActorPaymentMode** Excel export | add `AuthRequirement` to `ActorPaymentModeExcelDto` | export assert |
| 5 | **Terminal** `BillGroupID` casing | normalize `TerminalDto` to `BillGroupId` | contract |
| — | **Terminal** mode flags | DOCUMENT as redundant (comment; excluded deliberately) | allow-list entry |

**The class guard.** A per-aggregate reflection contract test (one theory row per aggregate) with an
explicit allow-list for the deliberately server-owned / hidden set:
- write coverage: `entityScalars \ serverOwned ⊆ Create ∪ Update`
- read coverage: `entityScalars \ hidden ⊆ Read ∪ gRPCProjection`
The allow-list names the mode flags (redundant), `EncryptedSecretKey`, `Payment.MerchantCode`/settlement
refs, `Terminal.Role`, audit/`ConcurrencyStamp`/`TenantId`, so it is green today and fails only on a NEW
orphan scalar.

---

## Part 2a — the indexes (data)

One idempotent migration on each provider line, applied at startup. Indexes (from the audit, ranked):

- `IX_PointsOfServices_ActorId` · `IX_Operators_ActorId` · `IX_ActorPaymentModes_ActorId_ActorType`
  · `IX_ActorPaymentMethods_ActorId` — the four view-join columns (seq_scan 4k–8k each).
- `IX_Payments_TerminalId_CreationTime` (DESC) — the ledger history path; plus `IX_Payments_Reference`.
- `IX_BillGroups_Code` · `IX_BillGroups_BillId` — the catalogue flow.
- `IX_Terminals_ActorId` — the notification join / EXISTS.

Postgres partial predicates (`WHERE "IsDeleted" = false`) are DROPPED on Oracle (no partial index; a plain
composite is enough because the code always appends `IsDeleted = false`). `ActorPaymentMethods` has no
`IsDeleted` column → unfiltered on both lines. **Measurement:** plain `EXPLAIN` of the hot reads before/after
on `.131`, showing Seq Scan → Index Scan on the four join tables (dev rows are few, so the proof is the plan
flip, not wall-clock).

## Part 2b — the config-view restructure (D1) — INVESTIGATED, DEFERRED with evidence

**Finding (measured on real `.131`, rolled back):** the contained fix — computing the three mode-active
flags as `bool_or` aggregates in `terminal_modes_agg` so the `terminal_modes` CTE drops from 4 references
to 1 — is **byte-for-byte identical over all 129 terminals** but only moves the plan 29→28 seq-scan nodes.
The EXISTS were not the bottleneck. The real cost is that `terminal_modes_winning_actor` /
`terminal_methods_winning_actor` compute the winning actor for EVERY terminal and are then filtered at the
end; a single-terminal read is O(all terminals) there, and that materialization is not removed by reducing
the EXISTS.

**Two conclusions:**
1. **Part 2a already mitigates most of D1.** The winning-actor CTEs' internal joins are exactly the
   `PointsOfServices.ActorId` / `Operators.ActorId` / `ActorPaymentModes(ActorId,ActorType)` /
   `ActorPaymentMethods.ActorId` columns the new indexes cover — so at CMI scale the per-terminal work
   inside those CTEs becomes index scans, not seq scans. That is the 80% of the win.
2. **The residual (avoiding the all-terminals materialization) needs a table function** parameterized by
   terminal id, which also changes the EF read path (`ITerminalConfigurationRepository` would call the
   function instead of selecting the view) and both golden masters. That is a larger, higher-regression
   change than the indexes and deserves its own isolated intent and review.

**Decision:** do NOT ship the marginal byte-safe modes rewrite — its 29→28 gain does not justify the view
churn (two golden re-baselines + an Oracle twin) and would falsely imply D1 is closed. The contained fix and
its byte-verification are recorded here; the table-function rewrite is recommended as a **follow-up intent**,
de-risked by this diagnostic (the winning-actor CTEs, not the EXISTS, are the bottleneck).

---

## Order & tests
1. Part 1 (code) — per-aggregate fix + the class contract test. Suites green.
2. Part 2a (indexes) — migration PG + Oracle twin, prove applied + plan flip on `.131`.
3. Part 2b (view) — rewrite, byte-verify, re-baseline goldens, measure.
4. Postman collections for the write round-trips (Biller flags, PDV TTL). Promote all to `release/v1.0.5`.

## Out of scope (recorded, not done here)
- B1 (`UserNotificationSettings.UserId` varchar→uuid), B2 (CreditorThemes NOT NULL defaults), B3 (the
  empty-string sentinel NOT NULL defaults — an Oracle `ORA-01400` port hazard), B4 (Payments `text` widths),
  C2 (audit-log retention). These touch column types / retention and need their own decision; they are the
  documented tail of the audit, flagged for a follow-up.
