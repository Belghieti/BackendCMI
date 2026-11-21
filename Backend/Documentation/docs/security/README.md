# CMIBills — Security / PCI Remediation

This folder holds the analysis of the **Qualys PCI scan** (host `172.16.2.39`, scan ref `scan/1781857262.13558`, 2026-06-22) and the **remediation playbooks** split by who owns the fix.

> **Start here → [`00-CRITICAL-FIXES.md`](00-CRITICAL-FIXES.md)** — exact commands & configs for the 4 critical (Sev-5) findings.

## What the scan was
A network/host PCI scan of the **single server** that runs the entire dockerized CMIBills stack. **393 instances → 110 unique findings.** It is *not* a source-code (SAST) scan — almost everything traces to **deployment config** and **exposed services**, not application logic. Two root causes drive most of it: (1) everything is published on `0.0.0.0` over plain HTTP with no TLS edge, and (2) an unauthenticated, outdated Redis.

## Folder layout

```
security/
├── README.md                         ← you are here (index + status)
├── 00-CRITICAL-FIXES.md              ← ⭐ run first: commands/configs for the 4 criticals
├── 01-REMEDIATION-PLAN.md            ← phased plan + coverage burndown (0→100%)
├── 02-VALIDATION-PLAN.md             ← how to prove each phase worked (control + regression + re-scan)
├── RESPONSIBILITY-SPLIT.md           ← 🏢 CMI (host) vs 🅱️ B3G (deployed) — who owns what
├── artifacts/                        ← ready-to-use configs referenced by the docs
│   ├── sshd_hardening.conf
│   ├── redis-secure.snippet.yml
│   └── ufw-host-firewall.sh
├── evidence/                         ← proof captured during validation (one folder per phase)
├── reports/
│   ├── pci-scan-2026-06-22-summary.md         ← executive triage (what/feasible/owner)
│   └── pci-scan-2026-06-22-findings-detail.md ← every finding, by severity, with what it touches
├── remediation/
│   ├── code-side/                    ← OUR code — fixable in THIS repo
│   │   ├── README.md
│   │   ├── 01-redis-hardening.md
│   │   ├── 02-docker-port-exposure.md
│   │   ├── 03-gateway-headers-https-swagger.md
│   │   └── 04-cookie-security.md
│   └── not-our-code/                 ← host OS + the separate Angular/nginx front repo
│       ├── README.md
│       ├── 01-host-openssh.md
│       ├── 02-host-tls-certificate.md
│       ├── 03-host-firewall-mcp-ci.md
│       └── 04-frontend-nginx-angular.md
└── tracking/
    └── qid-tracking-matrix.md        ← per-QID status / owner / accept-or-dispute (for the QSA)
```

## Ownership — CMI (host) vs B3G (deployed)

The host `172.16.2.39` is **operated by CMI**. B3G owns only **what we deploy** onto it. Full mapping: **[RESPONSIBILITY-SPLIT.md](RESPONSIBILITY-SPLIT.md)**.

| Owner | Scope | Where |
|---|---|---|
| 🏢 **CMI** | host OS + SSH, the `:443` TLS edge/cert, host firewall, the rogue MCP process, host fingerprint info | `remediation/not-our-code/01,02,03` → **hand off to CMI** |
| 🅱️ **B3G — this repo** | Redis, docker-compose port exposure, gateway/authserver headers/cookies/HTTPS/Swagger | `remediation/code-side/*` |
| 🅱️ **B3G — front repo** | `cmibills_web` nginx rebuild + Angular hygiene (separate repo, still ours) | `remediation/not-our-code/04` |

## Priority order
1. **Criticals** — [`00-CRITICAL-FIXES.md`](00-CRITICAL-FIXES.md) (Redis + OpenSSH).
2. **PCI blockers** — TLS edge + HTTPS/HSTS, un-publish all non-gateway ports, kill the **MCP server**, move the **CI stack** off the host, fix the **cert**, cookie flags.
3. **Hardening** — security headers (CSP report-only first), Swagger-off, exception handlers, Kestrel banner.
4. **Accept/Dispute** — ~38 informational items + the false-positive nginx/SSH CVEs → document for the QSA in [`tracking/qid-tracking-matrix.md`](tracking/qid-tracking-matrix.md).

## Source data
Generated from a dual-persona (security analyst + dev/devops) triage of the Qualys PDF, June 2026. Original PDF: `Scan_Results_centr_an_20260622_scan_1781857262_13558.pdf`. This is internal remediation material — do not distribute the raw scan outside the PCI/security team.
