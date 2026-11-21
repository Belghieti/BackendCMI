# P1 Evidence — Redis hardening validated on test host

**Date:** 2026-07-02 · **Host:** `192.168.88.132` (dev/test) via docker context `cmibills-tcp` (tcp://…:2375) · **Validator:** platform team
**Password:** stored out-of-band (masked here as `***`).

> ⚠️ **Reverted 2026-07-02:** at the user's request the dev host was rolled back to the original `redis:7.2.2-alpine` (no-auth, port 6379 exposed) and the admin container restored to its baked config. This file remains the **validation record** (the fix was proven to work) — it was intentionally **not left applied** on dev. The real target for the fix is prod `172.16.2.39`.

## Change applied
`redis` container recreated: `redis:7.2.2-alpine` → **`redis:8.2-alpine`**, `--requirepass ***`, `--protected-mode yes`, `--appendonly yes`, **host port `6379` un-published** (internal `cmibills` network only).

## Layer A — control tests
| Test | Command (abridged) | Result |
|---|---|---|
| Positive: auth | `redis-cli -h redis -a *** ping` | `PONG` |
| Positive: version | `… INFO server \| grep redis_version` | `redis_version:8.2.7` |
| Negative: no-auth | `redis-cli -h redis ping` | `NOAUTH Authentication required.` |
| Negative: external port | `redis-cli -h 192.168.88.132 -p 6379 ping` | `Connection refused` |

## Layer B — functional regression (administration service)
Admin recreated with the runtime override `-e Redis__Configuration=redis:6379,password=***,abortConnect=False` (overriding baked appsettings `192.168.88.132:6379` / no password).
- `Distributed lock is acquired for database migration: AdministrationService` → **ABP Redis distributed lock works (authenticated)**.
- `Now listening on: http://[::]:44354` + `Application started` → full boot, no `NOAUTH`/Redis errors.
- Authenticated Redis `DBSIZE = 92` — admin wrote `CMIBills:CMIBills.AdministrationService_*` cache keys → **confirmed live use**.
- Note: one pre-existing, unrelated error — HealthChecks-UI self-polls `http://[::]:7001` (unspecified `0.0.0.0` address). Not Redis-related.

## Mechanism confirmed (answer to "env vs appsettings at runtime")
Services read `Redis:Configuration` from **appsettings baked in the image**; the **environment variable `Redis__Configuration` overrides it at runtime** (same pattern already used for `RabbitMQ__Connections__Default__HostName=rabbitmq`). Config binds at **startup**, so a container **recreate/restart** is required — no image rebuild needed.

## Rollback (if needed)
```bash
docker --context cmibills-tcp rm -f redis
docker --context cmibills-tcp run -d --name redis --network cmibills -p 6379:6379 redis:7.2.2-alpine redis-server
```

## Outstanding on this host
- `cmibills_integration` (and any other Redis consumer) still uses the no-password baked config → will fail auth until given the same `Redis__Configuration` env override. (It was already crash-looping before, since redis was down.)
- Prod cutover (`172.16.2.39`): apply the hardened compose block + set `Redis__Configuration` in the gitignored `docker-environnement/*.env` for every consumer, then redeploy.
