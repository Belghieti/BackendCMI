# PCI Scan — Detailed Findings by Severity

Every finding, grouped by **Qualys severity level**, with what it touches (component → file/host), whether it's fixable in this repo, the real verdict, and the action.

**Legend** — `Owner:` **BE**=Backend · **FE**=Frontend · **INF**=Server/Host · **OPS**=DevOps · `Repo:` ✅ here / ⛔ host or front repo · `Verdict:` 🔴 real+exploitable · 🟠 real, limited · 🟡 hardening/compliance · ⚪ informational · ❎ likely false-positive

---

## 🟥 SEVERITY 5 — Critical (4)

**QID 19994 — Redis without authentication** 🔴 · OPS · ✅
Touches: `redis` container → `etc/docker/docker-compose.infrastructure.yml:36-42` (port `6379:6379`, no `requirepass`); dupes in `docker-compose.infrastructure.extra.yml:33-39`, `containers/redis.yml:6-12`. Consumed by ~15 `appsettings.json` `Redis:Configuration` + host `docker-environnement/*.env`.
Action: remove host port + add `requirepass`. **ASV auto-fail.**

**QID 733259 — Redis RCE CVE-2025-49844 "RediShell"** 🔴 · OPS · ✅
Touches: image `redis:7.2.2-alpine` (same compose line). Lua UAF → RCE, reachable because `EVAL` is open.
Action: bump to `7.4.6`/`8.2-alpine`. CVSS ~9.9.

**QID 42046 — OpenSSH regreSSHion CVE-2024-6387** 🔴 · INF · ⛔
Touches: host OS `sshd` on `:22` — nothing in repo (no Dockerfile installs sshd; no IaC).
Action: `apt upgrade openssh-server`. Real unauth pre-auth RCE; hard to weaponize (signal-handler race).

**QID 38904 — OpenSSH ssh-agent RCE CVE-2023-38408** 🟠 · INF · ⛔
Touches: host `sshd`. CVSS 9.8 **but** requires a victim to forward their agent to a malicious host → not a direct hit on the server.
Action: `apt upgrade` + `AllowAgentForwarding no`.

---

## 🟧 SEVERITY 4 — High (16)

| QID(s) | Finding | Touches → file/host | Repo | Verdict | Action |
|---|---|---|---|---|---|
| 732736 | Redis RCE CVE-2025-32023 | `redis:7.2.2` image | ✅ OPS | 🔴 | image bump |
| 732158 | Redis RCE CVE-2024-46981 | same image | ✅ OPS | 🔴 | image bump |
| 732735 | Redis DoS CVE-2025-48367 | same image | ✅ OPS | 🟠 | image bump |
| 150053 | **Login form not over HTTPS** | AuthServer login + WebGateway; no TLS edge → `docker-compose.front.yml`, `auth-server/appsettings.json` (`Authority=http`, `RequireHttpsMetadata=false`) | ✅ Mixed | 🔴 | TLS edge + `UseHttpsRedirection`/`UseHsts` |
| 732383 | Nginx mp4 CVE-2022-41741/42 | `cmibills_web` image (front repo); tag `docker-compose.web.yml:6` | ⛔ FE/OPS | ❎ | rebuild on `nginx:1.27-stable` |
| 733935/520123 | Nginx dav + SSL-upstream CVE-2026-27654 | cmibills_web image | ⛔ FE/OPS | ❎/🟠 | rebuild |
| 734036/520124 | Nginx mp4 overflow CVE-2026-32647/27784 | cmibills_web image | ⛔ FE/OPS | ❎ | rebuild |
| 734037/520125 | Nginx mail_auth_http CVE-2026-27651 | cmibills_web image | ⛔ FE/OPS | ❎ | rebuild |
| 734246/520176 | **Nginx rewrite overflow CVE-2026-42945** | cmibills_web image | ⛔ FE/OPS | 🟠 **real** | rebuild on patched base |
| 734327 | **Nginx rewrite CVE-2026-9256** | cmibills_web image | ⛔ FE/OPS | 🟠 **real** | rebuild on patched base |
| 38919 | OpenSSH auth-bypass CVE-2023-51767 | host sshd | ⛔ INF | ❎ | apt upgrade (disputed) |
| 38968 | OpenSSH CVE-2025-26465 | host sshd (client-side) | ⛔ INF | 🟡 | apt upgrade |

> Of 16, only **3 Redis + 2 nginx-rewrite + login-HTTPS** truly matter; the other ~10 nginx 2026 CVEs are **version-banner false positives** cleared by one image rebuild.

---

## 🟨 SEVERITY 3 — Medium (27)

**Redis CVEs** (→ `redis:7.2.2` image, ✅ OPS, fixed by image bump): `731821` RCE CVE-2024-31449 🔴, `731824` DoS CVE-2024-31228 🟠, `732157` DoS CVE-2024-51741 🟠, `732457` DoS CVE-2025-21605 🟠.

**NGINX CVEs** (→ `cmibills_web` image, ⛔ FE/OPS, fixed by rebuild): `732378/520029` mp4 ❎, `732963` CVE-2025-53859 ❎, `733929/520128` SSL-upstream CVE-2026-1642 🟠(N/A plaintext upstream), `733936` CVE-2026-27784 🟠, `733939` mail_smtp ❎, `734248/520178` charset CVE-2026-42934 🟡(real), `734250/520177` scgi/uwsgi ❎, `734251/520180` ssl/OCSP CVE-2026-40701 🟠(only if TLS+OCSP here).

**SSH (host)** (⛔ INF, cleared by `apt upgrade` + `sshd_config` hardening): `38984` Terrapin 🟡, `38915` OS-cmd-inj ❎, `38928` ❎, `38999` ❎, `39008` 2026-CVEs 🟡, `42017` **mgmt service exposed** 🟠 (firewall port 22).

**App / gateway (✅ in-repo):**
| QID | Finding | Touches → file | Owner | Action |
|---|---|---|---|---|
| 48001 | **CSP header missing** (x2) | gateways add no headers; AuthServer CSP off `CMIBillsAuthServerModule.cs:183` | BE | enable CSP **report-only** first |
| 150042 | **5XX during scan** | gateways lack prod exception handler → `WebGatewayModule.cs`, `PublicGatewayModule.cs` | BE | add `UseExceptionHandler`/`UseErrorPage` |
| 86728 | Plain-text form auth | same root as 150053 → front compose + authserver | Mixed | TLS edge + HSTS |
| 530600 | HTTP/1.0 downgrade accepted | edge nginx/gateway | INF | reject HTTP/1.0, TLS1.2/1.3 only |

---

## 🟦 SEVERITY 2 — Low (18)

| QID | Finding | Touches → file/host | Repo | Owner | Action |
|---|---|---|---|---|---|
| 152736 | **Prometheus /metrics on 14 ports** | `*Module.cs` `MapMetrics()` anonymous (`CMIBillsPaymentModule.cs:162,179`) + host ports in business/core.yml | ✅ | OPS/BE | un-publish ports / auth-gate |
| 150823 | HTTP TRACE (x15) | front nginx image (Kestrel already 405s) | ⛔(+✅ opt) | OPS | disable in front nginx |
| 150319 | **Weak cookies** (SameSite stripped) | `auth-server/Utils/SameSiteCookiesServiceCollectionExtensions.cs:7-30` | ✅ | BE | fix policy (needs HTTPS) |
| 13162 | **Session cookie missing Secure** | `CMIBillsAuthServerModule.cs:185`; `CMIBills.Web/CMIBillsWebModule.cs:248,403,427,429` (`.None`) | ✅ | BE | `CookieSecurePolicy.Always` |
| 150004 | **Forced browsing** | Swagger on in prod + `HomeController` `/`→`/swagger` + public health/metrics | ✅ | BE | `Swagger:IsEnabled=false`, restrict |
| 86729 | Autocomplete on password | ABP Account / Angular front | ⛔ | FE | `autocomplete="new-password"` |
| 150112 | Sensitive-field autocomplete | Angular front | ⛔ | FE | front repo |
| 38170 | **TLS cert CN ≠ FQDN** | edge `:443`; FQDNs `auth-server/appsettings.json:29-30` | ⛔ | INF | CA/LE SAN cert |
| 732377 | Nginx client-cert bypass CVE-2025-23419 | cmibills_web image | ⛔ | FE | ❎ (no mutual-TLS) |
| 520126 | Nginx mail_smtp CRLF | cmibills_web image | ⛔ | FE | ❎ (no mail module) |
| 38909 | SSH SHA1 (ssh-rsa) | host sshd | ⛔ | INF | drop ssh-rsa |
| 38979 | SSH CVE-2025-32728 | host sshd | ⛔ | INF | apt upgrade |
| 38900 | SSH CVE-2021-36368 | host sshd | ⛔ | INF | ❎ disputed |
| 38903 | SSH user-enum CVE-2016-20012 | host sshd | ⛔ | INF | ❎ disputed |
| 45266 | HTTP protocol versions / banner | front nginx + Kestrel | ⛔/✅ | — | `server_tokens off` / `AddServerHeader=false` |
| 45017 | OS detected | host stack | ⛔ | INF | ⚪ accept |
| 82063 | Host uptime (TCP timestamp) | host kernel | ⛔ | INF | ⚪ accept |
| 150018 | Connection error during scan | transient (rate-limit/load) | ✅ | OPS | ⚪ re-scan w/ scanner IP whitelisted |

---

## ⬜ SEVERITY 1 — Informational (44)

**Info-rated but ACTUALLY matters** (pulled out of the noise):
| QID | Finding | Touches → file/host | Repo | Real action |
|---|---|---|---|---|
| **48288** | **MCP Server detected** 🔴 | rogue host process (dev AI tool) → `ss -tlnp` on host | ⛔ INF | **kill + ban dev tooling on CDE** |
| **45329** | **RabbitMQ Management UI (15672)** 🔴 | `docker-compose.infrastructure.yml:32-34` | ✅ OPS | un-publish 15672 |
| **48080** | RabbitMQ AMQP (5672) (x2) | same file | ✅ OPS | un-publish 5672 |
| **45310** | Redis not bound to localhost | infrastructure.yml:41-42 | ✅ OPS | remove host port |
| **48131** | **Referrer-Policy missing (x19)** | both gateways + every service; `//TODO` `administration:160`, `identity:138` | ✅ BE | add header middleware |
| **38600** | TLS cert expires < 6 months | edge `:443` cert | ⛔ INF | automate renewal (ACME) |
| **150226** | Pages collecting sensitive info over HTTP | login/forms over http | Mixed | folded into TLS-edge fix |
| **45312** | Redis version 7.2.2 disclosed | image | ✅ OPS | resolved by image bump |
| 150222 | Reverse tabnabbing | Angular front | ⛔ FE | `rel="noopener"` (browsers mitigate) |
| 48259 | SSH ChaCha20/CBC-EtM (Terrapin algos) | host sshd | ⛔ INF | prune in sshd_config |
| 150845 | "Business-logic abuse: external domains" | legit Fatourati/CMI → `payment/appsettings.json:78-117`, `business.yml extra_hosts` | ✅ | ❎ → accept |

**Pure noise → ACCEPT / document for the QSA** (no real action):
- **Web-front nginx (⛔ front repo, optional):** `12230` Default page (x23), `13910` redirect (x22), `86672` directories (x17), `45433`/`150731` Nginx detected — cleared by removing default vhost + `server_tokens off`.
- **SSL inventory (⛔ edge, informational):** `86002`,`38116`,`38291`,`38597`,`38704`,`38706`,`38718`,`42350`,`48340`.
- **TCP/IP + scanner diagnostics (⛔):** `82023`,`82038`,`82040`,`82045`,`82046`,`82048`,`82056`,`6`,`45038`,`45426`,`150009`,`150020`,`150021`,`150010`.
- **HTTP/cookie inventory:** `48118`,`86565`,`150028` — one in-repo nicety: `AddServerHeader=false` in the 6 `Program.cs` drops the `Server: Kestrel` banner.
- **SSH banner:** `38047`,`38050` — duplicate of OpenSSH inventory.

---

## Component → finding map

| Component | Where | Findings |
|---|---|---|
| Redis container | ✅ `docker-compose.infrastructure.yml` (+2 dupes) | 19994, 733259, 732736, 732158, 732735, 731821, 731824, 732157, 732457, 45310, 45312 |
| Host OS / sshd | ⛔ host (no IaC) | 38904, 42046, 38919, 38968, 38928, 38984, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 42017, 48259, 38047, 38050 |
| cmibills_web nginx image | ⛔ front repo; tag `docker-compose.web.yml:6` + `front.yml:43` | all NGINX CVEs, 12230, 13910, 86672, 45433, 150731, TRACE(part), autocomplete, tabnabbing |
| Edge `:443` TLS terminator | ⛔ host nginx/LB | 38170, 38600, 530600, all SSL-inventory S1 |
| WebGateway / PublicGateway | ✅ `gateways/*` | 48001, 48131, 150042, 150004, HSTS |
| AuthServer | ✅ `apps/auth-server/CMIBills.AuthServer` | 13162, 150319, 150053/86728/150226, CSP/headers |
| Web/Backoffice/Public MVC | ✅ `apps/web`,`apps/backoffice`,`apps/public` | 13162 (`.None`; Secure only in `IsDevelopment()`) |
| All microservice `*Module.cs` | ✅ `services/*` | 152736, 48131, Kestrel banner |
| docker-compose port mappings | ✅ `etc/docker/*.yml` | 152736, 45329, 48080, 82023 + exposure cluster; CI stack in `infrastructure.extra.yml` |
| Host process | ⛔ host | **48288 (MCP server)** |
