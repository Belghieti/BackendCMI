# CMIBills v1.0.5 — TEST Incident Report & QA/PROD Prevention

**Date:** 2026-09-03  **Env:** dev-cmi-bills (TEST, Oracle `DEVCMIBILLS` @ 172.16.13.170/BDEV19C)
**Status:** Resolved. TPE `N860W0F9009` / merchant `1299000002` (`12990002`) enrols and connects.

---

## TL;DR

A single **Oracle schema-drift** bug set off a cascade that took the whole TEST environment down and made the logs unreadable (hence the many terminal retries we asked the merchant for):

> An ABP event whose payload was **4292 bytes** could not be written because the Oracle
> `EventData` columns were created as **`RAW(2000)`** instead of **`BLOB`**. The message could
> never be inboxed → the broker redelivered it forever → `identityservice` logged a full EF
> stack trace on every attempt → its container log grew to **31 GB** → the 49 GB disk hit
> **100 %** → **Redis** could no longer persist its snapshot → `stop-writes-on-bgsave-error`
> **froze every write** across all services → the env was wedged and no new requests were logged.

Two independent, smaller issues surfaced on the same terminal test:
- **TPE could not connect** — an old public key was still bound; the security guard refused the anonymous rebind.
- **Terminal menu was empty** — the `MenuLines` catalogue on the drifted schema was a `string` placeholder.

All fixed on TEST. **This note lists exactly what to do so QA and PROD never reproduce it.**

---

## What happened — the chain

| # | Stage | Evidence |
|---|-------|----------|
| 1 | **Root cause:** `*_EventInbox/*_EventOutbox."EventData"` = `RAW(2000)` on Oracle (gold Postgres has `bytea`). | `ORA-12899: value too large for column "DEVCMIBILLS"."ident_EventInbox"."EventData" (actual: 4292, maximum: 2000)` |
| 2 | A poison event is redelivered forever; EF dumps a full stack trace each retry. | `identityservice` json log = **31 GB** |
| 3 | Disk fills to 100 %. | `df -h /` → `49G 49G 20K 100%` |
| 4 | Redis can't write its RDB snapshot. | `Failed opening the temp RDB file … No space left on device` |
| 5 | `stop-writes-on-bgsave-error yes` → **all** Redis writes rejected. | `MISCONF … Commands that may modify the data set are disabled` (posauth `OutboxSender`, RedLock) |
| 6 | Env wedged; no new requests logged → looked like the TPE "wasn't connecting". | posauth logs frozen after the disk filled |
| 7 | **TPE blocker (independent):** old key bound, rebind refused. | `TERMINAL_PUBLIC_KEY_REBIND_REFUSED … terminal 12990002` → `verify-reference 400` |
| 8 | **Menu blocker (independent):** placeholder catalogue. | `MenuLines` had 1 row `Code='PAYER_UNE_CREANCE'` as a childless group + a `string` row |

---

## Root causes

- **RC-1 — Oracle schema drift (the real one).** The `DEVCMIBILLS` schema was **provisioned out-of-band** (imported), not by running the v1.0.5 migrations, and the import mistyped `byte[]` columns: **23 of 24** `EventData` columns were `RAW(2000)` instead of `BLOB`. Any event payload > 2000 bytes is unwritable. *(Same family as the earlier `merchconf_EventOutbox` RAW→BLOB fix — that one had already been corrected, which is why it was the only BLOB.)*
- **RC-2 — No Docker log rotation.** Docker had no per-container log cap, so one crash-looping service filled all 49 GB. A single bad service should never be able to take the disk.
- **RC-3 — Redis freezes the app on a persistence error.** The cache-Redis runs with RDB snapshots and `stop-writes-on-bgsave-error yes`, so a full disk turns a *cache* into a hard, app-wide write outage.
- **RC-4 — TPE key rebind (by design).** A re-flashed/replaced device presents a new public key; the F-01 security guard refuses an *anonymous* rebind. Correct behaviour — but device swaps need a key clear (TEST) or the authenticated re-key endpoint (PROD).
- **RC-5 — Menu catalogue not seeded.** The drifted schema shipped a `string` placeholder `MenuLines` instead of the real 5-row catalogue.

---

## Fixes applied on TEST

| Issue | Action | Artifact |
|-------|--------|----------|
| EventData drift | Converted all 23 `RAW(2000)` → `BLOB` (data-preserving; tables were empty) | `etc/docker/fix-oracle-eventdata-blob.sh` |
| Disk full | Truncated the 31 GB log; removed old TARs/images earlier | `truncate -s 0 "$(docker inspect -f '{{.LogPath}}' <ctr>)"` |
| Redis frozen | `CONFIG SET stop-writes-on-bgsave-error no` + `BGSAVE` → `rdb_last_bgsave_status:ok` | — |
| Env recovery | `docker restart` of all `cmibills_*` app services | — |
| TPE key | Cleared the bound public key for `12990002` → re-enrolled 200 | `etc/docker/clear-terminal-keys.sh` |
| Empty menu | Seeded the real 5-row menu from the .131 Postgres gold | `etc/docker/seed-tpe-menu.sh` |

---

## PREVENTION — do this BEFORE QA and PROD cutover

> Order matters: fix the schema and add the disk guard **before** starting services, so a drift can never bomb the disk.

### 1. Provision the schema from the migrations, not a dump
The v1.0.5 Oracle migrations (verified on the `.131` gold) create `EventData` as `BLOB`. **Do not import a schema dump** from a drifted env. If a dump must be used, run the drift check below and fix before go-live.

### 2. Verify / fix EventData is BLOB (blocking)
```bash
./etc/docker/fix-oracle-eventdata-blob.sh          # PREVIEW — lists every EventData col + type
APPLY=1 ./etc/docker/fix-oracle-eventdata-blob.sh  # convert any RAW(2000) -> BLOB
```
Go-live gate: **`remaining non-BLOB EventData: none`**.

### 3. Add Docker log rotation (blocking) — so one service can't fill the disk
`/etc/docker/daemon.json`:
```json
{ "log-driver": "json-file", "log-opts": { "max-size": "20m", "max-file": "3" } }
```
Apply, then **recreate** the app containers so they pick up the cap (`docker compose up -d --force-recreate`).
⚠️ Recreating drops the injected CMI cert → **re-run `inject-cmi-cert.sh cmi-ca.crt cmibills_payment` and `… cmibills_merchantconfiguration`** afterwards.

### 4. Redis: don't let a cache freeze the app
For the cache-Redis, set `stop-writes-on-bgsave-error no` in the redis config (persisted, not just runtime), and/or disable RDB `save` (it's a cache, not source of truth). Add a **disk alert at 80 %**.

### 5. Run the drift truth-table vs the `.131` gold before deploy
Standing rule — compare every migration's ledger row against actual object existence, and column types against the gold, before starting the app.

### 6. Seed the terminal menu
```bash
APPLY=1 ./etc/docker/seed-tpe-menu.sh   # reads the MC env, seeds the 5 real MenuLines
```

### 7. TPE device swaps
- **TEST:** `./etc/docker/clear-terminal-keys.sh --code <TerminalCode>` (or clear one terminal), then re-enrol.
- **PROD:** use the **authenticated re-key endpoint** — never clear keys by hand in production.

---

## Error signatures (so anyone recognises a recurrence fast)

```
ORA-12899: value too large for column "…"."…_EventInbox"."EventData" (actual: N, maximum: 2000)
MISCONF Redis is configured to save RDB snapshots, but it's currently unable to persist to disk
Failed opening the temp RDB file … No space left on device
TERMINAL_PUBLIC_KEY_REBIND_REFUSED: anonymous enrolment tried to REPLACE the public key of terminal …
```

## Fast diagnostics (kept for next time)

```bash
# which container's log is eating the disk
for cid in $(docker ps -aq); do n=$(docker inspect -f '{{.Name}}' $cid|tr -d /); l=$(docker inspect -f '{{.LogPath}}' $cid); [ -f "$l" ] && printf '%s\t%s\n' "$(du -h "$l"|cut -f1)" "$n"; done | sort -rh | head

# is any EventData still RAW on this schema
./etc/docker/fix-oracle-eventdata-blob.sh   # preview only

# redis persistence health
docker exec -e REDISCLI_AUTH="$RPASS" redis redis-cli INFO persistence | grep rdb_last_bgsave_status
```

---

*Scripts referenced live in `etc/docker/`. This note pairs with `CMIBills-v1.0.5-Deployment-Note-and-QA-Runbook.md` — the prevention checklist above should be executed as part of the QA and PROD cutover.*
