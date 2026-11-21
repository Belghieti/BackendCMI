# PCI Scan — Executive Triage Summary

**Source:** Qualys PCI scan `Scan_Results_centr_an_20260622` (profile *Payment Card Industry (PCI) Options*)
**Target:** single host `172.16.2.39` (Ubuntu) running the **entire** dockerized CMIBills stack — all microservices, both gateways, the web front, and infra (Redis, RabbitMQ, Prometheus, Grafana, Portainer, ES/Kibana).
**Volume:** 393 instances → **110 unique findings** (S5=4, S4=16, S3=27, S2=18, S1=44).
**Method:** dual-persona triage (security analyst + dev/devops) per theme cluster.

## The single most important thing
This is a **network/host scan, not a code scan.** It found almost zero application-logic bugs. Nearly everything traces back to **two deployment root-causes**, and fixing those two clears most of the report:

1. **Everything is published on `0.0.0.0` over plain HTTP** — no TLS edge; ~30+ ports (every service, every `/metrics`, RabbitMQ mgmt, Prometheus, Grafana, Portainer, a full **Jenkins/SonarQube/Nexus CI stack**, and an **MCP server**) directly reachable.
2. **Unauthenticated, outdated Redis** exposed to the network.

So *"what's feasible"* is encouraging: a large share is **config/compose changes that live in this repo**, Easy–Medium effort.

## Verdict per theme

| # | Theme | Priority | Owner | Fix in this repo? | PCI blocker | Effort |
|---|---|---|---|---|---|---|
| 1 | Redis (no-auth + 8 CVEs incl. RCE) | **P0** | DevOps | ✅ Yes (`etc/docker/`) | ✅ | Easy–Med |
| 2 | OpenSSH (host) CVEs + hardening | P1 | Server-Infra | ❌ Host-side | ✅ | Easy |
| 3 | NGINX CVEs (web front) | P1 | DevOps/Mixed | ⚠️ Image rebuilt elsewhere | ✅ (mostly **false-positive**) | Med |
| 4 | TLS / certificate | P1 | Server-Infra | ❌ Edge not in repo | ✅ | Med |
| 5 | HTTP security headers (CSP, Referrer-Policy) | P2 | Backend/Mixed | ✅ Yes (gateways) | ❌ | Easy–Med |
| 6 | Cookie flags (Secure/SameSite/HttpOnly) | P1 | Backend | ✅ Yes (authserver/apps) | ✅ | Easy–Med* |
| 7 | Login over HTTP + form hygiene | P1 | Mixed | ✅ Partly | ✅ | Med |
| 8 | Exposed mgmt/monitoring ports | P1 | DevOps | ✅ Yes (`etc/docker/`) | ✅ | Med |
| 9 | Info-gathering noise | P3 | Mixed | ➖ Accept/document | ❌ | ~0 |

\* Cookie fixes only take effect once TLS fronting exists (theme 4/7).

## By category (the question: backend / frontend / server / infra)

- **🟦 Backend (.NET/ABP — fixable here):** cookie flags, security headers, Swagger-off + forced-browsing lockdown, production exception handler (5XX), HSTS/HttpsRedirection. → `remediation/code-side/03` & `04`.
- **🟩 Frontend (Angular — NOT in this repo):** password `autocomplete`, reverse-tabnabbing, front CSP/Referrer-Policy, TRACE-disable, default-page removal — all **Low/near-zero** real risk → separate front repo. → `remediation/not-our-code/04`.
- **🟧 Server/Infra (host-side):** OpenSSH patch+harden+firewall; TLS cert (proper SAN cert + renewal); the rogue MCP process. → `remediation/not-our-code/01`,`02`,`03`.
- **🟥 DevOps (compose/network — fixable here):** Redis hardening, strip host port mappings, un-publish RabbitMQ/Prometheus/metrics, relocate the CI stack, host firewall. → `remediation/code-side/01`,`02` + `remediation/not-our-code/03`.

## 🚨 Two findings that need a human decision now
1. **MCP server on the PCI host (QID 48288)** — not in the repo → a **rogue process on production**, almost certainly a developer **AI/agent tool left listening**. Identify (`ss -tlnp`), kill, and ban dev tooling on the CDE.
2. **A full CI stack (Jenkins/SonarQube/Nexus) runs on the same PCI host** via `docker-compose.infrastructure.extra.yml` — must be **relocated** off the cardholder host.

## False positives / "won't fail you"
- **~20+ NGINX 2026 CVEs** = version-banner detections for modules a static Angular front never loads (`mp4`, `mail`, `scgi`, `uwsgi`, `dav`). Best fix = rebuild on `nginx:stable` + `server_tokens off`, then **dispute** the rest.
- Several **SSH CVEs are disputed/client-side** (CVE-2023-51767, CVE-2021-36368, CVE-2016-20012) — cleared by the version bump.
- **External domains (QID 150845)** = legitimate Fatourati/CMI endpoints → accept.
- **44 S1 info items** (banners, default page, TCP fingerprint, scan diagnostics) → accept/document.

## Bottom line
Of 110 findings, the genuinely actionable+exploitable set is small and clustered. **~40%** is fixable directly in this repo (`etc/docker/` + gateways/authserver), **~25%** host-ops (SSH/TLS/MCP), **~15%** the separate front repo, and **~20%** false-positive/accept-and-document.

→ Detailed per-finding breakdown: [`pci-scan-2026-06-22-findings-detail.md`](pci-scan-2026-06-22-findings-detail.md)
→ Start fixing: [`../00-CRITICAL-FIXES.md`](../00-CRITICAL-FIXES.md)
