# 🔴 CRITICAL FIXES — Run This First

> **Scope:** the four **Severity-5 (Critical)** findings from the Qualys PCI scan of host `172.16.2.39` (scan ref `scan/1781857262.13558`, 2026-06-22).
> **Audience:** whoever has SSH/root access to the deployment host and can edit `/opt/cmi-bills/` (compose files + `docker-environnement/`).
> **Goal:** close the 4 criticals (2 × Redis, 2 × OpenSSH) and the network reachability that makes them exploitable.
> **Status legend:** ☐ to do · ☑ done · ⏭️ deferred

| # | QID | Critical finding | Where it lives | Doc section |
|---|-----|------------------|----------------|-------------|
| 1 | 19994 | Redis with no authentication | `/opt/cmi-bills/docker-compose.infrastructure.yml` | [Fix 1](#fix-1--redis-lock-it-down--patch-it) |
| 2 | 733259 | Redis RCE CVE-2025-49844 ("RediShell") | `/opt/cmi-bills/` (image tag) | [Fix 1](#fix-1--redis-lock-it-down--patch-it) |
| 3 | 42046 | OpenSSH regreSSHion CVE-2024-6387 (pre-auth RCE) | host OS | [Fix 2](#fix-2--openssh-patch--harden-the-host) |
| 4 | 38904 | OpenSSH ssh-agent RCE CVE-2023-38408 | host OS | [Fix 2](#fix-2--openssh-patch--harden-the-host) |

---

## 🖥️ This deployment (server layout)

Host `dev-cmi-bills`, deployment root **`/opt/cmi-bills/`** (user `ilamrabet`), **compose-managed**:
```
/opt/cmi-bills/
├── docker-compose.infrastructure.yml     ← redis, rabbitmq, …   (edit redis HERE)
├── docker-compose.{business,core,front,web}.yml
├── docker-environnement/                 ← per-service env_file(s); the Redis override goes in these
│   ├── business-env/  CMIBills.{MerchantConfiguration,Notification,Payment,POSAuthentication,Reconciliation,ThemeManagement}.env
│   ├── core-env/      CMIBills.{Administration,AuditLogging,FileManagementService,GdprService,IdentityService,LanguageService,SaasService}.env
│   └── front-env/     CMIBills.{AuthServer,Web,WebGateway}.env
└── images/v1.0.4/{business,core,front}/*.tar   ← loaded via load_images_nexus.sh
```
> On this host there is a **single** redis definition (`docker-compose.infrastructure.yml`). The repo's `.extra.yml` / `containers/redis.yml` duplicates are **not** deployed here — ignore those references.

## ⚠️ Before you start (pre-flight)

1. **Back up first:**
   ```bash
   cd /opt/cmi-bills
   cp docker-compose.infrastructure.yml docker-compose.infrastructure.yml.bak.$(date +%F)
   cp -r docker-environnement docker-environnement.bak.$(date +%F)
   sudo cp /etc/ssh/sshd_config /etc/ssh/sshd_config.bak.$(date +%F)
   ```
2. **Find current Redis consumers** (which env files carry a Redis setting today):
   ```bash
   grep -rli redis /opt/cmi-bills/docker-environnement/ ; echo '--- if empty: Redis comes from baked appsettings → you will ADD Redis__Configuration (step 1c)'
   ```
3. **Make the Redis image available on the host:** internet → `docker pull redis:8.2-alpine`; airgapped → load a `.tar` the same way `load_images_nexus.sh` does for the app images.
4. **Keep a second SSH session open** for the sshd-hardening phase (Fix 2), so a bad config can't lock you out.
5. **Maintenance window** — redis + consumer restarts blip the whole stack.
6. **Confirm start method:** `docker compose -f docker-compose.infrastructure.yml ps` (compose-managed here).

---

## Fix 1 — Redis: lock it down + patch it
**Closes:** QID 19994 (no-auth), QID 733259 (RediShell RCE), and as a bonus the Sev-4/3 Redis CVEs (732736, 732158, 732735, 731821, 731824, 732157, 732457) + Sev-1 info (45310 not-bound, 45312 version).

> ✅ **This whole Fix 1 procedure was validated on the test host `192.168.88.132` (2026-07-02):** redis `8.2.7` came up, auth enforced, external port closed, and the administration service reconnected via the env override below (acquired its ABP Redis distributed lock, wrote 92 cache keys, no `NOAUTH`). Evidence: `evidence/P1/`.

**Root cause:** `/opt/cmi-bills/docker-compose.infrastructure.yml` runs `redis:7.2.2-alpine`, publishes `6379:6379` on `0.0.0.0`, and sets no password. (On this host that is the **only** redis definition.)

### 1a. Edit the compose service
File: **`/opt/cmi-bills/docker-compose.infrastructure.yml`** — find the `redis:` service. Yours may also have `volumes:`/`healthcheck:` — **keep those**; only change the **image**, **drop the host port**, and add the **command/requirepass**.

**Before**
```yaml
  redis:
    container_name: redis
    image: redis:7.2.2-alpine
    networks:
      - cmibills
    ports:
      - "6379:6379"
```

**After** — exact drop-in for your service (only image/port/command change; keep everything else as-is):
```yaml
  redis:
    container_name: redis
    image: redis:8.2-alpine                   # was 7.2.2-alpine — patched (clears CVE-2025-49844 + the Redis CVE set)
    restart: unless-stopped                   # original had none; a downed cache shouldn't stay down
    networks:
      - cmibills
    # host port REMOVED — consumers reach it as redis:6379 on the cmibills network
    # (ops-only access instead: bind loopback → ["127.0.0.1:6379:6379"])
    command: ["redis-server", "--requirepass", "${REDIS_PASSWORD}", "--protected-mode", "yes"]
```
> Your redis has **no volume** — the cache is in-memory only (same as today). **Optional:** to keep ABP **data-protection keys** across a redis restart (so users aren't forced to re-login), add persistence:
> ```yaml
>     volumes:
>       - cmibills_redisdata:/data
>     command: ["redis-server", "--requirepass", "${REDIS_PASSWORD}", "--protected-mode", "yes", "--appendonly", "yes"]
> ```
> …and add `cmibills_redisdata:` to the top-level `volumes:` list.

> On this host there are **no duplicate** redis definitions to sync — just this one file.

### 1b. Set the Redis password
The `--requirepass ${REDIS_PASSWORD}` in the compose is substituted by docker compose from the **project env file `/opt/cmi-bills/.env`** (same dir as the compose). Put it there. Use an **alphanumeric** secret (avoids escaping issues in connection strings and `sed`):
```bash
cd /opt/cmi-bills
REDIS_PW="Rds$(openssl rand -hex 12)"
grep -q '^REDIS_PASSWORD=' .env 2>/dev/null \
  && sed -i "s#^REDIS_PASSWORD=.*#REDIS_PASSWORD=$REDIS_PW#" .env \
  || echo "REDIS_PASSWORD=$REDIS_PW" >> .env
echo "SAVE THIS: $REDIS_PW"
```
> ⚠️ If your infra compose **hardcodes** the value instead of using `${REDIS_PASSWORD}`, edit that `--requirepass` line directly. Confirm against the file.

### 1c. Point every consumer at `redis:6379` **with** the password
Services read `Redis:Configuration` from the **appsettings.json baked into each image** — and that baked value is the **host IP `192.168.88.132:6379` with no password**. The clean runtime fix (no image rebuild) is to **override it with an environment variable**: .NET maps `Redis:Configuration` → env key **`Redis__Configuration`** (double underscore), and env vars win over appsettings. This is the exact mechanism validated on the test host.

On this server the override goes into each per-service env file under `/opt/cmi-bills/docker-environnement/`. Note `env_file` values are **literal** (no `${}` expansion) — write the literal password. Upsert it into every app env file (harmless where Redis is unused):
```bash
cd /opt/cmi-bills
REDIS_PW="<the value printed in step 1b>"
for f in docker-environnement/*/CMIBills.*.env; do
  line="Redis__Configuration=redis:6379,password=${REDIS_PW},abortConnect=False"
  grep -qi '^Redis__Configuration=' "$f" \
    && sed -i "s#^[Rr]edis__[Cc]onfiguration=.*#${line}#" "$f" \
    || printf '%s\n' "$line" >> "$f"
done
grep -rl 'Redis__Configuration' docker-environnement/*/ | wc -l   # sanity: should list all app env files
```
> ⚠️ Config binds at **process startup** — each consumer must be **restarted** to pick it up (not hot-reloaded). StackExchange.Redis parses the inline password → **no code change**.
> ⚠️ The baked value is the **host IP**, so any consumer *without* this override breaks the moment you drop the host port in 1a — apply the override **before/with** the port removal.
> ⚠️ **Confirm on one file first** (e.g. `docker-environnement/core-env/CMIBills.Administration.env`) whether a Redis line already exists and in what exact form, before running the loop across all 16.

### 1d. Redeploy & verify
```bash
cd /opt/cmi-bills
docker compose -f docker-compose.infrastructure.yml up -d redis        # recreate redis (patched + auth + no host port)
# restart the consumers so they pick up the new Redis__Configuration:
docker compose -f docker-compose.core.yml -f docker-compose.business.yml -f docker-compose.front.yml up -d

# --- validate (the same checks that passed on the test host) ---
docker port redis ; ss -ltnp | grep :6379                   # 1) ❌ expect: NO output (host port unpublished; host redis-cli not required)
docker exec redis redis-cli -a "$REDIS_PW" ping             # 2) ✅ PONG
docker exec redis redis-cli ping                            #    ❌ NOAUTH Authentication required
docker exec redis redis-cli -a "$REDIS_PW" INFO server | grep redis_version   # 3) ✅ 8.2.x
# 4) proof a consumer connected (give it ~30s after restart):
docker exec redis redis-cli -a "$REDIS_PW" DBSIZE          #    ✅ > 0 (app wrote cache keys)
docker logs cmibills_administrationservice 2>&1 | grep -iE 'distributed lock|now listening|NOAUTH'
```
Then smoke-test: login (AuthServer uses Redis for data-protection/session) + one payment flow.

**Rollback:**
```bash
cd /opt/cmi-bills
cp docker-compose.infrastructure.yml.bak.$(date +%F) docker-compose.infrastructure.yml
rm -rf docker-environnement && mv docker-environnement.bak.$(date +%F) docker-environnement
docker compose -f docker-compose.infrastructure.yml up -d redis
```

---

## Fix 2 — OpenSSH: patch + harden the host
**Closes:** QID 42046 (regreSSHion), QID 38904 (ssh-agent RCE), and the whole Sev-4/3/2 SSH tail (38919, 38968, 38928, 38984 Terrapin, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259).
**This is host-side — nothing to change in the repo.** Run on the target host (`dev-cmi-bills` first, then prod `172.16.2.39`).

> **Reminder on what these are** (so the steps make sense):
> - **regreSSHion (42046):** a bug in the SSH *server* → patching it is the fix.
> - **ssh-agent (38904):** only bites when you SSH *out* with **agent forwarding** to a malicious host → patch **and** turn forwarding off.

### 2a. Patch OpenSSH (one command clears most of the cluster)
```bash
sudo apt-get update
sudo apt-get install --only-upgrade openssh-server
ssh -V                       # confirm the build; 9.6p1+ also brings strict-KEX (kills Terrapin)
sudo sshd -t                 # validate config before restart
sudo systemctl restart ssh   # keep your other session open!
```

### 2b. Harden `sshd_config`
Install the drop-in (full file in [`artifacts/sshd_hardening.conf`](artifacts/sshd_hardening.conf)):
```bash
sudo cp /etc/ssh/sshd_config /etc/ssh/sshd_config.bak.$(date +%F)
sudo install -m 0644 sshd_hardening.conf /etc/ssh/sshd_config.d/99-cmibills-hardening.conf
sudo sshd -t && sudo systemctl reload ssh
```
Key settings it applies: `AllowAgentForwarding no` (neutralises 38904), modern `KexAlgorithms/Ciphers/MACs` (kills Terrapin 38984 + weak-crypto 48259/38909), `X11Forwarding no`, `AllowTcpForwarding no`, `PermitRootLogin prohibit-password`, `DebianBanner no`.

> ⚠️ The drop-in also has `PasswordAuthentication no` **commented out**. Only enable it **after** confirming key-based login works, or you may lock out password users.

### 2c. Verify
```bash
ssh -Q kex 172.16.2.39 2>/dev/null    # or use ssh-audit
# from a second terminal, confirm you can still log in:
ssh youruser@172.16.2.39 'echo OK'
```

---

## Fix 3 — Shrink the SSH door (compensating control)
**Closes/reduces:** QID 42017 (mgmt service exposed) and makes both SSH criticals unreachable by strangers while you patch.

Restrict port 22 (and ideally everything except 443) at the host firewall. Script in [`artifacts/ufw-host-firewall.sh`](artifacts/ufw-host-firewall.sh):
```bash
sudo ufw default deny incoming
sudo ufw allow from <ADMIN_CIDR>/32 to any port 22 proto tcp   # your bastion/VPN/office IP
sudo ufw allow 443/tcp                                         # the only public entry point
sudo ufw enable
sudo ufw status numbered
```
> Do **not** run `ufw enable` until the `allow 22 from <ADMIN_CIDR>` rule is in place, or you cut your own access.

---

## ✅ Done-when (critical sign-off)
- ☐ `redis-cli -h 172.16.2.39 -p 6379 ping` from off-host **fails** (no public Redis).
- ☐ Redis requires a password internally; version is `7.4.6`.
- ☐ Redis connection strings updated in host env (+ in-repo defaults match).
- ☐ `ssh -V` shows a patched build; `sshd_config.d/99-cmibills-hardening.conf` loaded; agent forwarding off.
- ☐ Port 22 reachable only from the admin CIDR.
- ☐ **Re-scan** with Qualys → the 4 S5 items clear.

## What's next (not critical, but PCI-blocking — see the remediation docs)
- TLS edge + HTTPS/HSTS, cookie flags, security headers, Swagger-off → [`remediation/code-side/`](remediation/code-side/)
- Un-publish all the other host ports (RabbitMQ mgmt, Prometheus, metrics, the CI stack), kill the **MCP server**, fix the cert → [`remediation/not-our-code/`](remediation/not-our-code/) and [`remediation/code-side/02-docker-port-exposure.md`](remediation/code-side/02-docker-port-exposure.md)

See [`README.md`](README.md) for the full map and [`tracking/qid-tracking-matrix.md`](tracking/qid-tracking-matrix.md) for per-finding status.
