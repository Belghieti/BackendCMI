# Remediation Plan & Coverage Burndown

A phased plan to take the Qualys PCI scan of `172.16.2.39` from **0 → 100%** dispositioned. Every one of the **110 unique findings** is assigned to exactly one phase, so the coverage percentages add up cleanly.

## How coverage is measured
- **Findings coverage** = of **110 unique QIDs**, how many are *resolved* — where "resolved" means **fixed**, **false-positive disputed** (evidence filed to the ASV), or **documented-accept** (informational).
- **PCI-pass coverage** = of the **~51 scan-failing findings** (CVSS ≥ 4.0 ≈ Qualys S3+, plus the cookie & cert items the analysts flagged as ASV auto-fails), how many are cleared. *This is the number that decides whether the quarterly ASV re-scan passes.*
- **Instances (393)** are mentioned where a phase clears a large repeat-count (e.g. nginx `150247 ×20`, default pages `×45`, Referrer-Policy `×19`).

## The conversion funnel
```
110 unique findings
 ├─ ~48  ACCEPT  (informational / unavoidable)      → document for QSA, no change
 ├─ ~17  DISPUTE (false positive)                   → file evidence to ASV (nginx 2026 CVEs, disputed SSH)
 └─ ~45  FIX     (real remediation)
          ├─ ~28 in THIS repo   (Redis, compose ports, gateways, cookies)
          └─ ~17 host / front   (SSH, TLS cert, nginx rebuild, MCP kill)
```
So the *real engineering* surface is **~45 fixes**, ~28 of them in this repo. The other 65 findings are paperwork (accept) or disputes.

---

## Phase plan

| Phase | Goal | Problems it fixes (themes) | QIDs | Owner | Effort | Depends on |
|---|---|---|---|---|---|---|
| **P1** | Redis lockdown + patch | unauth Redis, RediShell RCE + 7 Redis CVEs, exposure, version | 11 | DevOps | ~0.5 d | — |
| **P2** | OpenSSH patch + harden + firewall :22 | regreSSHion, ssh-agent RCE, Terrapin, weak crypto, SSH exposure | 17 | Server-Infra | ~2 h | — |
| **P3** | Un-publish host ports + kill MCP + relocate CI | metrics ×14, RabbitMQ mgmt, AMQP, open-ports, **MCP server** | 5 | DevOps/Infra | ~1–2 d | — |
| **P4** | TLS edge: valid cert + protocol hardening | cert CN mismatch, cert expiry, HTTP/1.0, SSL inventory | 12 | Server-Infra | ~0.5–1 d | — |
| **P5** | Enforce HTTPS + fix cookies | login-over-HTTP, plaintext form auth, Secure/SameSite cookies | 7 | Backend | ~1 d | **P4** |
| **P6** | Gateway app hardening | CSP, Referrer-Policy ×19, 5XX handler, Swagger-off, banner | 5 | Backend | ~1 d | — |
| **P7** | Rebuild front nginx + Angular hygiene | all nginx CVEs, default page, TRACE, autocomplete, tabnabbing | 35 | Frontend | ~2 h + dispute | — (parallel) |
| **P8** | Accept & document for QSA | TCP/IP, OS, banners, scan diagnostics, external domains | 18 | Mixed | ~1–2 h | all |

**Total: 110 / 110.**

---

## Burndown (cumulative coverage as each phase lands)

| After | QIDs closed | Cum. QIDs | **Findings %** | PCI-blockers cleared | **PCI-pass %** | Milestone |
|---|---|---|---|---|---|---|
| P1 | 11 | 11 | `██░░░░░░░░` 10% | 9 / 51 | 18% | 🔴 2 of 4 criticals gone |
| P2 | 17 | 28 | `███░░░░░░░` 25% | 19 / 51 | 37% | 🔴 **all 4 criticals gone** |
| P3 | 5 | 33 | `███░░░░░░░` 30% | 19 / 51 | 37% | 🟠 **Req 2.2.2 segmentation met; MCP killed** |
| P4 | 12 | 45 | `████░░░░░░` 41% | 21 / 51 | 41% | 🟠 valid cert / TLS edge live |
| P5 | 7 | 52 | `█████░░░░░` 47% | 26 / 51 | 51% | 🟠 no more cleartext credentials |
| P6 | 5 | 57 | `█████░░░░░` 52% | 28 / 51 | 55% | 🟡 headers / no Swagger in prod |
| P7 | 35 | 92 | `████████░░` 84% | 51 / 51 | **100%** | 🟢 **ASV-pass ready** (disputes accepted) |
| P8 | 18 | 110 | `██████████` 100% | 51 / 51 | 100% | 🟢 fully dispositioned |

> **Read it this way:** *Findings %* is "how much of the report is closed." *PCI-pass %* is "how close to passing the re-scan." They diverge because Phase 7 is 35 findings but mostly low-risk/false-positive nginx items — yet it's the phase that *finishes* PCI because those CVSS≥4 CVEs block the scan until rebuilt-or-disputed.

### Two things the % table hides
- **P3 looks like 0 PCI-blocker movement but is mandatory.** Its findings are Qualys S1/S2 (so not CVSS-blockers), but exposing RabbitMQ mgmt / Prometheus / the CI stack / an MCP server **violates PCI Req 2.2.2 (only necessary services)** — a QSA/ASV will fail you on segmentation regardless of CVSS. Treat P3 as a **hard gate**, not optional.
- **P7's value is instance-weighted.** It clears the biggest repeat-count findings (`150247 ×20`, default pages `×45`, `150823 TRACE ×15`), so by *instances (393)* it moves the needle far more than its 35-of-110 share suggests.

---

## Critical path & parallelization

```
Backend/DevOps track:   P1 ─► P2 ─► P3 ─► P4 ─► P5 ─► P6 ───► P8
                                          (P4 must precede P5)
Frontend track:         P7 ───────────────────────────────► (merge tag bump in P3/P8)
```
- **P1, P2, P3, P4, P6, P7 have no inter-dependencies** — only **P5 depends on P4** (Secure cookies need the HTTPS edge).
- **P7 runs in parallel** on the front team from day 1; the only repo touchpoint is bumping the `cmibills_web` image tag (1 line in 2 compose files).
- Realistic timeline if resourced: **criticals in day 1 (P1+P2)**, **PCI-pass-ready in ~1–1.5 weeks** (P3–P7), front rebuild in parallel.

---

## Per-phase: what each one converts

**P1 — Redis (11):** `19994 733259 732736 732158 732735 731821 731824 732157 732457 45310 45312`
Fixes the worst technical risk (unauth + RCE). One compose edit + image bump + password. → `remediation/code-side/01`.

**P2 — OpenSSH host (17):** `42046 38904 38919 38968 38928 38984 38999 39008 38915 38909 38900 38903 38979 48259 42017 38047 38050`
`apt upgrade` clears ~10 at once; harden drop-in kills Terrapin/weak-crypto; firewall restricts :22; ~6 are disputed client-side CVEs. → `remediation/not-our-code/01`.

**P3 — Exposure (5):** `152736 45329 48080 82023 48288`
Removes host port mappings, kills the rogue **MCP server**, relocates Jenkins/Sonar/Nexus off the CDE, adds the firewall. **Mandatory for Req 2.2.2.** → `remediation/code-side/02` + `remediation/not-our-code/03`.

**P4 — TLS edge (12):** `38170 38600 530600 38597 86002 38116 38291 38704 38706 38718 42350 48340`
One valid SAN cert + TLS1.2/1.3-only + reject HTTP/1.0 → clears the cert findings and resolves the 8 SSL-inventory items as a side effect. → `remediation/not-our-code/02`.

**P5 — HTTPS + cookies (7):** `150053 86728 150226 13162 150319 150028 150018`
With TLS live, enforce HTTPS/HSTS and set Secure/SameSite/HttpOnly. Ends cleartext credential exposure. → `remediation/code-side/03 + 04`.

**P6 — Gateway hardening (5):** `48001 48131 150042 150004 45266`
CSP (report-only first), Referrer-Policy middleware (×19), prod exception handler, `Swagger:IsEnabled=false`, drop `Server` banner. → `remediation/code-side/03`.

**P7 — Front nginx + Angular (35):** all nginx CVE QIDs + `12230 13910 86672 45433 150731 86729 150112 150222 150823`
Rebuild `cmibills_web` on `nginx:1.27-stable-alpine` + `server_tokens off` + remove default page + Angular `autocomplete`/`rel=noopener`. Most nginx CVEs are **disputed** (modules not compiled); the rebuild covers the genuine rewrite/charset ones. → `remediation/not-our-code/04`.

**P8 — Accept/Document (18):** `45017 82063 48118 86565 150010 150009 150020 150021 45038 45426 6 82038 82040 82045 82046 82048 82056 150845`
Pure information-gathering + the legitimate Fatourati/CMI external domains. No change — record as accepted in the QSA worksheet. → `tracking/qid-tracking-matrix.md`.

---

## Risks / gotchas to plan around
| Risk | Phase | Mitigation |
|---|---|---|
| Redis password not in deployed `.env` → apps can't connect | P1 | the real connection string lives in gitignored host `docker-environnement/*.env`; update it **before** removing the port |
| Locking yourself out of SSH | P2 | keep a second session open; enable `PasswordAuthentication no` only after key login verified |
| Removing gRPC `7xxx` ports breaks inter-service calls | P3 | re-point gRPC URLs from host-IP to docker DNS names first |
| Enforcing CSP breaks the Angular SPA / login | P6 | deploy `Content-Security-Policy-Report-Only` first, monitor, then enforce |
| ASV doesn't accept a dispute | P7 | the patched-base rebuild *also* fixes them, so rebuild rather than rely on dispute alone |
| Front repo is a separate team/codebase | P7 | start it on day 1 in parallel; only the image tag bump touches this repo |

---

## Bottom line
- **Day 1 (P1+P2):** all 4 criticals gone — **25% of findings, 37% of PCI-blockers**.
- **~1 week (through P5):** no cleartext, segmented network, valid cert — **47% findings, 51% blockers**.
- **~1–1.5 weeks (through P7):** **ASV-pass-ready — 84% findings, 100% of blockers** (fixed or disputed).
- **P8 paperwork:** **100%** dispositioned.

The "long tail" (P7's 35 + P8's 18 = 53 findings) is **~80% accept-or-dispute**, i.e. low real effort — the genuine engineering converges by Phase 6.
