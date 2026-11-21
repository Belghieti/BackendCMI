# Code-side · Redis hardening

**Closes:** 19994 (no-auth), 733259 / 732736 / 732158 / 732735 / 731821 / 731824 / 732157 / 732457 (CVEs), 45310 (not-bound), 45312 (version).
**Owner:** DevOps · **Repo:** ✅ · **Effort:** Easy–Med
**Full step-by-step + verification:** [`../../00-CRITICAL-FIXES.md` → Fix 1](../../00-CRITICAL-FIXES.md#fix-1--redis-lock-it-down--patch-it). This doc is the code-side reference.

## What's wrong
`etc/docker/docker-compose.infrastructure.yml` (redis service, ~lines 36-42):
- `image: redis:7.2.2-alpine` → below the patch line for every listed CVE.
- `ports: ["6379:6379"]` → published on `0.0.0.0`, reachable from the network.
- No `requirepass`, no `--bind`, no `protected-mode` → unauthenticated.

Duplicated (keep consistent or delete): `docker-compose.infrastructure.extra.yml:33-39`, `etc/docker/containers/redis.yml:6-12`.

## The change
1. Replace the redis service with the hardened block in [`../../artifacts/redis-secure.snippet.yml`](../../artifacts/redis-secure.snippet.yml): patched image, **no host port**, `--requirepass ${REDIS_PASSWORD}`, `--protected-mode yes`, `--appendonly yes`, and `CONFIG`/`MODULE` renamed to disable the classic RCE primitives.
2. Set `REDIS_PASSWORD` in the host env file (gitignored `docker-environnement/*.env`) — `openssl rand -base64 32`.
3. Update every `Redis:Configuration` to `redis:6379,password=${REDIS_PASSWORD},abortConnect=False` in the host env files; update the in-repo `appsettings.json` defaults to match (no code change — StackExchange.Redis parses the inline password).

## Why no app code change
Services connect via `ConnectionMultiplexer.Connect(configuration["Redis:Configuration"])`. Password + host are config only.

## Affected appsettings (in-repo defaults to align)
`apps/auth-server/CMIBills.AuthServer/appsettings.json` and every `services/*/appsettings.json` / `apps/*/appsettings.json` carrying a `Redis:Configuration` key (≈15 files; currently `192.168.88.132:6379`, no password).

## Verify
```bash
redis-cli -h 172.16.2.39 -p 6379 ping                      # ❌ must fail (no public port)
docker exec -it redis redis-cli -a "$REDIS_PASSWORD" ping  # ✅ PONG
docker exec -it redis redis-cli -a "$REDIS_PASSWORD" INFO server | grep redis_version  # 7.4.6
```
Smoke-test: login (data-protection/session via Redis) + one payment flow.
