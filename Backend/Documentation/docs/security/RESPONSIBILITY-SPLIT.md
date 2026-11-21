# Responsibility Split — CMI (host) vs B3G (deployed)

The scanned host `172.16.2.39` is **operated by CMI**. B3G is responsible only for **what we deploy onto it** — the containers, the `docker-compose` stack, application config/code, and the images we build. The **host OS, SSH, the TLS edge/certificate, the network firewall, and anything running on the box that we didn't deploy** are **CMI's** responsibility.

> Legend: 🏢 **CMI** = host / infrastructure (hand off) · 🅱️ **B3G** = our deployment (this repo or the Angular front repo) · 🔀 **Shared** = needs both

---

## 🏢 CMI — HOST / INFRASTRUCTURE  (hand off — NOT B3G)

| Area | QIDs | Doc |
|---|---|---|
| **OpenSSH** (patch + harden + restrict port 22) | 42046, 38904, 38919, 38968, 38928, 38984, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259, 42017, 38047, 38050 | [remediation/not-our-code/01-host-openssh.md](remediation/not-our-code/01-host-openssh.md) |
| **TLS certificate & edge** (`:443` terminator/LB: valid SAN cert, renewal, TLS1.2/1.3, no HTTP/1.0) | 38170, 38600, 530600, 38597, 86002, 38116, 38291, 38704, 38706, 38718, 42350, 48340 | [remediation/not-our-code/02-host-tls-certificate.md](remediation/not-our-code/02-host-tls-certificate.md) |
| **Host firewall / network segmentation** (default-deny, only 443 public, 22 from bastion) | (compensating control over 42017, 82023) | [remediation/not-our-code/03-host-firewall-mcp-ci.md](remediation/not-our-code/03-host-firewall-mcp-ci.md) |
| **Rogue MCP server on the host** (identify + kill; ban dev/AI tooling on the CDE) | 48288 | [remediation/not-our-code/03-host-firewall-mcp-ci.md](remediation/not-our-code/03-host-firewall-mcp-ci.md) |
| **Host fingerprint / info-gathering** (OS, uptime, TCP/IP stack, DNS name, scan timing) | 45017, 82063, 82023, 82038, 82040, 82045, 82046, 82048, 82056, 6, 45038, 45426 | [reports/…findings-detail.md](reports/pci-scan-2026-06-22-findings-detail.md) |

**Action for B3G:** none — **forward these to the CMI infra/ops team** with the linked docs (they're ready-to-run runbooks). Track as "assigned to CMI" in the QSA sheet.

---

## 🅱️ B3G — WHAT WE DEPLOYED  (our work)

### In THIS repo (backend + docker-compose)
| Area | QIDs | Status | Doc |
|---|---|---|---|
| **Redis** — patch, auth, un-publish | 19994, 733259, 732736, 732158, 732735, 731821, 731824, 732157, 732457, 45310, 45312 | ✅ done on dev | [code-side/01-redis-hardening.md](remediation/code-side/01-redis-hardening.md) |
| **Un-publish infra ports we expose** — RabbitMQ mgmt 15672, AMQP 5672, Portainer 9000/9443, ntfy 8066, Prometheus /metrics | 45329, 48080, 152736, 82023(part) | ☐ | [code-side/02-docker-port-exposure.md](remediation/code-side/02-docker-port-exposure.md) |
| **Security headers** (CSP, Referrer-Policy) — gateways/authserver | 48001, 48131 | ☐ | [code-side/03-gateway-headers-https-swagger.md](remediation/code-side/03-gateway-headers-https-swagger.md) |
| **Cookie flags** (Secure/SameSite/HttpOnly) — authserver/apps | 13162, 150319, 150028 | ☐ (needs CMI TLS) | [code-side/04-cookie-security.md](remediation/code-side/04-cookie-security.md) |
| **App-side HTTPS enforce** (UseHttpsRedirection/HSTS/RequireHttpsMetadata/ForwardedHeaders) | 150053, 86728, 150226 | ☐ (needs CMI TLS) | [code-side/03-…md](remediation/code-side/03-gateway-headers-https-swagger.md) |
| **Swagger-off + 5XX handler + forced-browsing** — gateway config/code | 150004, 150042 | ☐ | [code-side/03-…md](remediation/code-side/03-gateway-headers-https-swagger.md) |
| **Kestrel `Server` banner off** | 45266(part) | ☐ | [code-side/03-…md](remediation/code-side/03-gateway-headers-https-swagger.md) |

### In the Angular FRONT repo (still B3G, different repo — not this backend repo)
| Area | QIDs | Doc |
|---|---|---|
| **Rebuild `cmibills_web` nginx** on a patched base + `server_tokens off` + remove default page + disable TRACE | all NGINX CVEs (S4/S3/S2), 12230, 13910, 86672, 45433, 150731, 45266(part), 150823 | [remediation/not-our-code/04-frontend-nginx-angular.md](remediation/not-our-code/04-frontend-nginx-angular.md) |
| **Angular template hygiene** (autocomplete, `rel=noopener`) | 86729, 150112, 150222 | same |

---

## 🔀 Shared / dependency
- **Cookies & login-over-HTTP (13162, 150319, 150053, 86728, 150226):** the *fix* is B3G app config (Secure cookies, HTTPS-redirect, HSTS, forwarded-headers), but it only takes effect **after CMI stands up the TLS edge**. Sequence: CMI TLS → then B3G enforce.
- **Open-port enumeration (82023):** shrinks from **both** sides — B3G un-publishes compose ports; CMI adds the host firewall.
- **150845 external domains** = legitimate Fatourati/CMI endpoints → B3G documents as accepted.

---

## One-line summary
- **🏢 CMI (hand off):** OpenSSH, TLS cert/edge, host firewall, MCP process, host-fingerprint info — ~30 QIDs, all host-side.
- **🅱️ B3G (ours):** Redis ✅, compose port exposure, gateway headers/cookies/HTTPS/Swagger, front nginx rebuild — the rest.
- CMI items live under `remediation/not-our-code/01,02,03`; B3G items under `remediation/code-side/*` (+ the front repo for `04`).
