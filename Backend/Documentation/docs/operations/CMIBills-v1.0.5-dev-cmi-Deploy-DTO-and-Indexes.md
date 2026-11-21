# CMIBills v1.0.5 — dev-cmi deploy: DTO coverage + performance indexes

**Date:** 2026-09-17 · **Target:** `dev-cmi-bills` (CMI TEST, Oracle) · **Source:** `release/v1.0.5` @ `b1914d4`
**Images:** `cmibills.payment:v1.0.5-b41` · `cmibills.merchantconfiguration:v1.0.5-b44` · `cmibills.posauthentication:v1.0.5-b26`

Companion to the earlier cutover notes. This one covers a **clean, near-zero-downtime** deploy: no env
changes, migrations apply themselves at startup, and every change is behind a green test suite.

## TL;DR — the two things that matter for this deploy
1. **No environment variables change or are added.** Nothing to edit in the `.env` files. (The operator-refusal
   and entitlement switches from the earlier v1.0.5 build are unchanged and already baked in.)
2. **Migrations apply automatically at app start.** Each service's runtime migrator
   (`CheckAndApplyDatabaseMigrationsAsync`, ABP `EfCoreRuntimeDatabaseMigratorBase`) applies pending
   migrations under a **distributed lock** — one instance runs them, before it serves traffic. All new
   migrations are **idempotent**, so a restart or a re-deploy is a safe no-op.

---

## What is new since the last images (b39/b39/b24)

| Area | Change | Migration? | Env? |
|---|---|---|---|
| **DTO coverage** | Fields that were on the entity but settable only by SQL now round-trip through the API: Biller lifecycle flags, PDV token-TTL overrides, `SoftPosMerchantCode`, and `Terminal.IsSoftPos` is now readable. A contract test makes the whole class fail the build if it recurs. | no | no |
| **Terminal mode flags** | Deliberately NOT exposed — mode enablement is configured through ActorPaymentMode. Documented + pinned by a test. | no | no |
| **Performance indexes** | 9 indexes on the terminal-config view joins and the payment-history path. | **yes** (see below) | no |
| **Theme nearest-wins** | (from the branding intent) a PDV's own theme wins over its operator's. | **yes** (view) | no |

### Migrations that will run at startup (Oracle line)
| Service · history table | New migration id |
|---|---|
| MerchantConfiguration · `__MerchantConfiguration_Migrations` | `20260916100000_ThemeNearestWinsPdvThenOperator` · `20260917100000_AddPerformanceIndexes` |
| Payment · `__Payment_Migrations` | `20260917100000_AddPerformanceIndexes` |
| POSAuthentication · `__POSAuthentication_Migrations` | `20260917100000_AddPerformanceIndexes` |

**The 9 indexes:** `IX_PointsOfServices_ActorId`, `IX_Operators_ActorId`, `IX_BillGroups_Code`,
`IX_BillGroups_BillId`, `IX_ActorPaymentMethods_ActorId` (MC); `IX_ActorPaymentModes_ActorId_ActorType`,
`IX_Payments_TerminalId_CreationTime` (DESC), `IX_Payments_Reference` (Payment); `IX_Terminals_ActorId` (POSAuth).

---

## Downtime & regression posture

- **Regression: none observed.** Release suites green — MerchantConfiguration 341, POSAuthentication 526,
  Payment 715. The DTO fixes are additive; the indexes change no results, only speed.
- **Downtime: minimal.** The migrations are the only DB action, and they run inside each service's own startup
  window under the distributed lock. The indexes are plain (not `CONCURRENTLY`/`ONLINE`), so each takes a
  brief lock **while the service is starting, before it accepts requests** — not during live traffic. On the
  tables here that is sub-second.
  - **If a table is large enough that even a startup index build is a concern**, a DBA may pre-build the
    index in a maintenance window with `CREATE INDEX ... ONLINE`; the migration's `ORA-00955` guard then
    makes the startup step a no-op. This is optional — not required for dev-cmi.
- **Idempotent + drift-proof.** Every new migration is safe to run twice: the view is `CREATE OR REPLACE`,
  the indexes are guarded against `ORA-00955`. **Proven on real Oracle (.131):** all 9 indexes created on the
  first run, the second run was a clean no-op with no duplicates, and the planner uses them.

---

## Deploy

Same promotion path as before — load the tars, retag, restart. No env edits.

```bash
# 1. load the three new images (globs the latest -bN per service)
./etc/docker/load-images-v1.0.5.sh -r <registry> --push

# 2. restart the three services (their runtime migrators apply the pending migrations at startup)
#    order does not matter; each service migrates its own tables under the distributed lock.
docker restart cmibills_merchantconfiguration cmibills_payment cmibills_posauthentication
```

Each image is stamped — confirm what you deployed:
```bash
docker run --rm --entrypoint cat cmibills.merchantconfiguration:v1.0.5-b44 /app/build-info.json
# {"service":"merchantconfiguration","version":"v1.0.5-b44","commit":"b1914d4..."}
```

---

## Verify (run these after the restart)

Set once (redact the password — read it from the running container's env, do not paste it):
```bash
# on the dev-cmi host
CID=cmibills_merchantconfiguration
# the Oracle connection the service actually uses:
docker exec $CID printenv | grep -i 'Or_MerchantConfiguration\|Database__Provider'
```

### 1. Migrations were recorded (the runtime migrator ran)
```sql
-- MC: expect BOTH ids
SELECT "MigrationId" FROM "__MerchantConfiguration_Migrations"
 WHERE "MigrationId" IN ('20260916100000_ThemeNearestWinsPdvThenOperator',
                         '20260917100000_AddPerformanceIndexes') ORDER BY 1;
-- Payment + POSAuth: expect the index id
SELECT "MigrationId" FROM "__Payment_Migrations"          WHERE "MigrationId" = '20260917100000_AddPerformanceIndexes';
SELECT "MigrationId" FROM "__POSAuthentication_Migrations" WHERE "MigrationId" = '20260917100000_AddPerformanceIndexes';
```

### 2. The 9 indexes exist
```sql
SELECT index_name FROM user_indexes WHERE index_name IN (
  'IX_PointsOfServices_ActorId','IX_Operators_ActorId','IX_BillGroups_Code','IX_BillGroups_BillId',
  'IX_ActorPaymentMethods_ActorId','IX_ActorPaymentModes_ActorId_ActorType',
  'IX_Payments_TerminalId_CreationTime','IX_Payments_Reference','IX_Terminals_ActorId')
ORDER BY index_name;
-- expect 9 rows
```

### 3. The theme resolves nearest-wins (view is the new shape)
```sql
-- the config view exists and returns a theme for a known terminal
SELECT COUNT(*) FROM vw_terminal_configuration2 WHERE creditor_theme_data IS NOT NULL;
```

### 4. The DTO write-gaps are closed (API round-trip — needs a back-office token)
```bash
# create a biller with a lifecycle flag set, read it back, confirm it persisted (was SQL-only before)
newman run tests/postman/dto-write-coverage.postman_collection.json \
  -e tests/postman/cmibills.postman_environment.json --env-var bearer=<backoffice-jwt>
# and the print/PDV round-trip
newman run tests/postman/pdv-print-settings.postman_collection.json \
  -e tests/postman/cmibills.postman_environment.json --env-var bearer=<backoffice-jwt>
```

### 5. Containers healthy, no migration errors in the logs
```bash
for c in cmibills_merchantconfiguration cmibills_payment cmibills_posauthentication; do
  echo "== $c"; docker ps --filter "name=^${c}$" --format '{{.Status}}'
  docker logs --since 10m $c 2>&1 | grep -iE 'ORA-|migrat|Applying|Unhandled|FATAL' | tail -8
done
# expect: Up; migration lines ending in success; NO ORA- errors.
```

---

## Rollback

Nothing here is destructive, so rollback is just redeploying the previous images — the added columns and
indexes are harmless to leave in place, and the `Down()` of each migration drops only what it created.
```bash
# redeploy the prior tag (e.g. b39/b39/b24) and restart; the extra indexes/columns stay but are inert.
```

*Grounding: no appsettings changed between the last images (8ef0f43) and this build; migration discoverability
confirmed with `dotnet ef migrations list` (all Pending); idempotency and index creation proven against the
real .131 Oracle on 2026-09-17. Suites green on `release/v1.0.5` @ b1914d4.*
