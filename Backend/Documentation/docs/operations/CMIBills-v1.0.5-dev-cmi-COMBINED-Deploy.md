# CMIBills v1.0.5 — dev-cmi COMBINED deploy (the full delta since your first deploy)

**Updated:** 2026-09-18 · **Target:** `dev-cmi-bills` (CMI TEST, Oracle) · **Source:** `release/v1.0.5` @ `29b9994`
**Deploy tag:** created at the moment you actually deploy (`deployed/dev-cmi/<date>`); per-service `<image>/v1.0.5-bN` build tags already exist. Not yet deployed.

> **2026-09-18 changes** (both ported from dev by name, no migrations):
> - identity: `[Identity] Un client OAuth dédié au back-office, public et sans secret` — a public, secret-less
>   back-office OAuth client in `OpenIddictDataSeeder`. → `identityservice:v1.0.5-b2`.
> - posauthentication: `[POSAuth] Authenticated terminal public-key reset (the PROD device-swap path)` — the
>   authenticated `POST /terminals/{id}/reset-public-key` (permission-gated + actor-scoped, current-key
>   interlock). **This closes the PROD device-swap gap** the 2026-09-03 incident flagged — no more clearing
>   keys by hand. → `posauthentication:v1.0.5-b27`. Suites: dev 543 / release 539 green.
> Everything else is unchanged from the set below.

This is the **one** deploy note to use. dev-cmi still runs the **first** v1.0.5 build (from when the branch
was created); everything cherry-picked and built since is new and has **not** been deployed. So this is a
**combined** cutover — all nine services that changed since v1.0.4, at today's HEAD — not an increment.
It supersedes the two per-delta notes.

> **Why the whole set, not a diff:** the exact commit of the first deploy can't be recovered (cherry-picks
> rewrote the SHAs), so we don't guess. Every migration is idempotent and each service's runtime migrator
> applies only what is missing from its `__<Service>_Migrations` table — so shipping the full current set is
> always correct and safe. From now on each deploy is git-tagged, so the next delta is exact.

---

## 1. The image set — 9 services (all at `226a547`)

| Category | Service | Image | changed since v1.0.4 |
|---|---|---|---|
| business | payment | `cmibills.payment:v1.0.5-b41` | 47 commits |
| business | merchantconfiguration | `cmibills.merchantconfiguration:v1.0.5-b44` | 49 |
| business | posauthentication | `cmibills.posauthentication:v1.0.5-b27` | 31 |
| business | thememanagement | `cmibills.thememanagement:v1.0.5-b2` | 2 |
| business | notification | `cmibills.notification:v1.0.5-b3` | 3 |
| core | identity | `cmibills.identityservice:v1.0.5-b2` | 2 |
| core | filemanagement | `cmibills.filemanagement:v1.0.5-b1` ⚠️ | 1 |
| front | authserver | `cmibills.authserver:v1.0.5-b5` | 5 |
| front | webgateway | `cmibills.webgateway:v1.0.5-b2` | 2 |

- **NuGet packages (not deployed, baked into the images):** `B3G.CMIBills.POSAuthClient 1.4.1`,
  `B3G.CMIBills.Shared 0.0.4`.
- **filemanagement image-name caveat:** the tar loads as `cmibills.filemanagement`; compose expects
  `cmibills.filemanagementservice` — the load script retags it.
- Every image is stamped: `docker run --rm --entrypoint cat <image> /app/build-info.json` → the commit.

---

## 2. Migrations — applied automatically at startup

Each service's runtime migrator (`CheckAndApplyDatabaseMigrationsAsync`, ABP `EfCoreRuntimeDatabaseMigratorBase`)
applies pending migrations under the ABP **distributed lock**, before serving traffic — and only those not
already recorded in `__<Service>_Migrations`. All are **idempotent** (views are `CREATE OR REPLACE`, indexes
guarded against `ORA-00955`, columns additive).

**Full v1.0.5 Oracle chain (for reference — the migrator picks whichever are missing on dev-cmi):**

| Service · history table | Migrations since v1.0.4 |
|---|---|
| MC · `__MerchantConfiguration_Migrations` | AddAuthRequirementToTerminalConfigView · AddActorMenuLineAndMenuLinePaymentModeCode · FixTerminalConfigViewPaymentMethodIsActive · FixOracleTerminalConfigViewParityWithPostgres · AddSoftPosMerchantCodeToPointsOfServices · AddSoftPosMerchantCodeToTerminalConfigView · AddBillerTypeAndLogoPaths · **ThemeNearestWinsPdvThenOperator** · **AddPerformanceIndexes** |
| Payment · `__Payment_Migrations` | AddedReconciliation · AddActorPaymentModeAuthRequirement · **AddPerformanceIndexes** |
| POSAuth · `__POSAuthentication_Migrations` | AddTerminalIsSoftPos · AddTerminalParentTerminalId · AllowSharedTerminalCodePerDevice · **AddPerformanceIndexes** |

> **Prerequisite from the first-cutover incident (still applies): fix EventData drift first.** On the
> drifted dev-cmi Oracle schema, `*_EventInbox/*_EventOutbox."EventData"` may be `RAW(2000)` instead of
> `BLOB`, which caused the 2026-09-03 outage. Run `fix-oracle-eventdata-blob.sh` (preview → `APPLY=1`) and
> confirm **no non-BLOB EventData** BEFORE starting the services. Also confirm Docker log rotation is on.

---

## 3. Environment & behaviour — read this, it is not "nothing"

**No NEW environment variables must be added.** But relative to the first v1.0.5 deploy, these behaviours
changed and are **baked `true`** in the images — each is a per-node decision, not an accident:

| Setting (baked value) | Effect | If you don't want it, set in the node's env + restart |
|---|---|---|
| `ConditionalAuthorization:Rules:SoftPOS:RequireTerminalAuth` = **true** | SoftPOS terminal token always required | `ConditionalAuthorization__Rules__SoftPOS__RequireTerminalAuth=false` |
| `Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch` = **true** | a body OperatorCode disagreeing with the PDV's real owner is refused | `Payment__MultiMerchant__RejectDeprecatedOperatorCodeMismatch=false` |
| `Payment:Entitlement:RejectUnentitledBill` = **true** | a payment for a bill outside the terminal's group is refused (a terminal with no group configured is unaffected) | `Payment__Entitlement__RejectUnentitledBill=false` |

**Two committed secrets to ROTATE for CMI** — do NOT ship the dev values; provide as env vars:

| Key | Note |
|---|---|
| `Notification:InternalApiKey` = `<REDACTED>` | internal auth Payment→Notification; **must match** in both services |
| `Fatourati:SecretEncryptionKey` = `<REDACTED>` | AES key for the Fatourati per-system secret protector |

**One parity add (optional):** `App:HealthCheck:IsEnabled=true` on AuthServer, to match the other services.

> The operator-refusal switch is the one to think about: measured on our data it refuses nothing, but if a
> CMI integrator hard-codes an operator code that disagrees with the PDV's owner, it refuses them on day one.

---

## 4. Deploy

```bash
# 0. PRE (from the first-cutover incident): EventData must be BLOB, log rotation on, disk < 80%
./etc/docker/fix-oracle-eventdata-blob.sh            # preview
APPLY=1 ./etc/docker/fix-oracle-eventdata-blob.sh    # convert any RAW(2000) -> BLOB ; gate: none remain

# 1. load all nine images (the script globs the latest -bN per service and retags filemanagement)
./etc/docker/load-images-v1.0.5.sh -r <registry> --push

# 2. set the two rotated secrets in the env files (Payment + Notification InternalApiKey must match),
#    decide the three behaviour switches, then restart every service so migrators run at startup
docker restart cmibills_merchantconfiguration cmibills_payment cmibills_posauthentication \
               cmibills_thememanagement cmibills_notification cmibills_identityservice \
               cmibills_filemanagementservice cmibills_authserver cmibills_webgateway
```

---

## 5. Verify (after restart)

```sql
-- migrations recorded (spot-check the newest per service)
SELECT "MigrationId" FROM "__MerchantConfiguration_Migrations"
 WHERE "MigrationId" IN ('20260916100000_ThemeNearestWinsPdvThenOperator','20260917100000_AddPerformanceIndexes') ORDER BY 1;
SELECT "MigrationId" FROM "__Payment_Migrations"          WHERE "MigrationId" = '20260917100000_AddPerformanceIndexes';
SELECT "MigrationId" FROM "__POSAuthentication_Migrations" WHERE "MigrationId" = '20260917100000_AddPerformanceIndexes';

-- the 9 performance indexes exist
SELECT index_name FROM user_indexes WHERE index_name IN (
  'IX_PointsOfServices_ActorId','IX_Operators_ActorId','IX_BillGroups_Code','IX_BillGroups_BillId',
  'IX_ActorPaymentMethods_ActorId','IX_ActorPaymentModes_ActorId_ActorType',
  'IX_Payments_TerminalId_CreationTime','IX_Payments_Reference','IX_Terminals_ActorId') ORDER BY 1;  -- expect 9
```

```bash
# every container up, no migration/ORA errors
for c in cmibills_merchantconfiguration cmibills_payment cmibills_posauthentication cmibills_thememanagement \
         cmibills_notification cmibills_identityservice cmibills_filemanagementservice cmibills_authserver cmibills_webgateway; do
  echo "== $c"; docker ps --filter "name=^${c}$" --format '{{.Status}}'
  docker logs --since 15m $c 2>&1 | grep -iE 'ORA-|migrat|Applying|Unhandled|FATAL' | tail -6
done

# terminal-facing smoke (theme, softpos merchant code, entitlement) once a TPE can reach the gateway
newman run tests/postman/declarative-separation.postman_collection.json -e tests/postman/cmibills.postman_environment.json
# DTO write round-trips (needs a back-office token)
newman run tests/postman/dto-write-coverage.postman_collection.json -e tests/postman/cmibills.postman_environment.json --env-var bearer=<jwt>
```

---

## 6. Downtime, rollback, and the deploy tag

- **Downtime: minimal.** Migrations are the only DB action and run inside each service's startup window under
  the distributed lock; the index builds take a brief lock there, before the instance serves traffic.
  Verified idempotent on the real `.131` Oracle (9 indexes; re-run a clean no-op).
- **Rollback** is redeploying the previous images — nothing here is destructive; added columns/indexes are
  inert if left, and each migration's `Down()` drops only what it created.
- **This deploy is tagged** `deployed/dev-cmi/2026-09-17` on `226a547`, plus `<image>/v1.0.5-bN` per service.
  The NEXT deploy's delta is `git diff deployed/dev-cmi/2026-09-17..HEAD` — exact, no guessing.

*Grounding: 9 services confirmed changed since v1.0.4; migrations idempotent + index creation proven on the
real .131 Oracle 2026-09-17; suites green on release/v1.0.5 @ 226a547 (MC 341, POSAuth 526, Payment 715).
Secrets redacted — rotate the two above for CMI.*
