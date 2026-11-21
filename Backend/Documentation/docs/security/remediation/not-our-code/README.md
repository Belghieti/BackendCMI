# Remediation — Not-our-code (host OS + separate front repo)

These findings **cannot be fixed by editing this backend repo**. They live either on the deployment host `172.16.2.39` (OS packages, SSH, TLS cert, firewall, a rogue process) or in the **separate Angular/nginx front repo** that builds the `cmibills_web` image. This folder documents them so they're tracked and assigned, with ready-to-run commands/configs where applicable.

| Doc | Theme | QIDs | Owner | Where |
|---|---|---|---|---|
| [`01-host-openssh.md`](01-host-openssh.md) | OpenSSH patch + harden | 42046, 38904, 38919, 38968, 38928, 38984, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259, 42017, 38047, 38050 | Server-Infra | host OS |
| [`02-host-tls-certificate.md`](02-host-tls-certificate.md) | Valid cert + TLS hardening at `:443` | 38170, 38600, 530600, + SSL-inventory S1 | Server-Infra | host edge proxy |
| [`03-host-firewall-mcp-ci.md`](03-host-firewall-mcp-ci.md) | Firewall, kill MCP server, relocate CI stack | 48288, 42017, + network layer of 45329/152736/82023 | Server-Infra/DevOps | host |
| [`04-frontend-nginx-angular.md`](04-frontend-nginx-angular.md) | nginx base rebuild + Angular hygiene | all NGINX CVEs, 12230, 13910, 86672, 45433/150731, 86729, 150112, 150222, TRACE | Frontend | front repo |

> **Key fact:** the `cmibills_web` web front ships as a **prebuilt image tar** (`etc/docker/cmibills_web_package/cmibills_web_latest.tar`, registry `172.16.2.186:5001/cmibills_web:v1.0.0`). Its `Dockerfile`/`nginx.conf`/Angular source are **not in this backend repo** — only the image tag in `docker-compose.web.yml:6` and `docker-compose.front.yml:43` is here.

**Reminder:** the two **OpenSSH criticals** are detailed end-to-end in [`../../00-CRITICAL-FIXES.md` → Fix 2](../../00-CRITICAL-FIXES.md#fix-2--openssh-patch--harden-the-host).
