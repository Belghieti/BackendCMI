# Validation Plan — proving each step worked

Pairs 1:1 with the 8 phases in [`01-REMEDIATION-PLAN.md`](01-REMEDIATION-PLAN.md). No phase is "done" until it passes **three layers** of validation and is signed off.

## Validation principles
1. **Prove, don't claim.** Every control needs a **positive test** (the good behaviour is present) *and* a **negative test** (the bad behaviour is gone). Example — Redis: "auth is required" (positive) **and** "the external port refuses connections" (negative).
2. **Independent of Qualys.** Verify with your own tools (`redis-cli`, `nmap`, `testssl.sh`, `ssh-audit`, `curl`) first, so you're not waiting on a scan and not trusting a single source.
3. **Staging → Prod → Re-scan.** Validate in a non-prod copy first where one exists. If there is **no staging**, do a **canary in a maintenance window** with rollback staged and validate **one service at a time**.
4. **Functional regression is mandatory.** Every one of these changes can break the app (auth flows, cache, gRPC, messaging). A control that passes but breaks login is **not** done.
5. **Capture evidence as you go** into [`evidence/`](evidence/) — it's both the internal record and the QSA package.

## The three validation layers (per phase)
| Layer | Question | Owner |
|---|---|---|
| **A · Control test** | Is the vulnerability actually gone? (positive + negative) | Security/DevOps |
| **B · Functional regression** | Does the app still work end-to-end? | QA/Backend |
| **C · Re-scan** | Does the scanner agree? (targeted per-QID, then full) | Security |

## Sequencing / gates
```
For each phase:
  staging: apply → Layer A → Layer B → sign-off  ──►  prod: apply → Layer A → Layer B → sign-off
Then, after the batch of phases:  Layer C targeted re-scan  ──►  (end) full ASV re-scan + attestation
```
**Gate rule:** do not apply a phase to **prod** until Layers A+B pass in staging (or, if no staging, until the canary passes and rollback is confirmed working). Do not close a phase until its **targeted re-scan** is clean or its dispute is filed.

---

## P1 — Redis lockdown + patch
**Acceptance:** QIDs 19994, 733259, 732736, 732158, 732735, 731821, 731824, 732157, 732457, 45310, 45312 → Fixed on re-scan.

**A · Control tests**
```bash
# NEGATIVE: external port must be dead
redis-cli -h 172.16.2.39 -p 6379 ping            # expect: connection refused / timeout
nmap -p 6379 172.16.2.39                          # expect: closed/filtered

# POSITIVE: auth required + patched version
docker exec redis redis-cli ping                             # expect: NOAUTH Authentication required
docker exec redis redis-cli -a "$REDIS_PASSWORD" ping        # expect: PONG
docker exec redis redis-cli -a "$REDIS_PASSWORD" INFO server | grep redis_version   # expect: 7.4.6
# hardening: dangerous commands neutralised
docker exec redis redis-cli -a "$REDIS_PASSWORD" CONFIG GET dir   # expect: unknown command 'CONFIG'
```
**B · Functional regression**
- All app containers `healthy` (`docker ps` / health endpoints) — none crash-looping on Redis connect.
- **Login** works (AuthServer data-protection + session use Redis).
- **One end-to-end payment** completes (cache path).
- App logs: `grep -i "redis\|StackExchange" ` → no `NOAUTH` / connection errors.

**Evidence:** `evidence/P1/` → the 4 command outputs, `docker ps` health, a login+payment screenshot/log, targeted re-scan PDF.
**Rollback trigger:** any app can't reach Redis after 5 min → restore `.bak` compose + previous connection string, `docker compose up -d`.
**Sign-off:** DevOps + Backend lead.

---

## P2 — OpenSSH patch + harden + firewall
**Acceptance:** 42046, 38904, 38919, 38968, 38928, 38984, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259, 42017 → Fixed/Disputed; 38047/38050 accepted.

**A · Control tests**
```bash
ssh -V                                            # expect: patched 9.x build
ssh-audit 172.16.2.39                             # expect: no Terrapin, no ssh-rsa(SHA1), no CBC/chacha-poly weak
sshd -T | grep -Ei 'allowagentforwarding|x11forwarding|kexalgorithms'   # forwarding no; modern KEX
# NEGATIVE: port 22 not open to the world
nmap -p 22 172.16.2.39   (from a NON-admin network)   # expect: filtered
nmap -p 22 172.16.2.39   (from the admin CIDR)        # expect: open
```
**B · Functional regression**
- From a **second terminal**, an admin can still log in with a key **before** the first session is closed.
- Deploy/CI still works (deploy uses the Docker TCP context `cmibills-tcp`, not SSH — confirm a test deploy).
- Any automation that SSHes in (backups/cron) still authenticates.

**Evidence:** `evidence/P2/` → `ssh -V`, `ssh-audit` report, `sshd -T` extract, nmap from both networks, a successful test login + test deploy log.
**Rollback trigger:** admins locked out or deploy breaks → `cp /etc/ssh/sshd_config.bak.* /etc/ssh/sshd_config` (via the open session/console) + reload.
**Sign-off:** Server-Infra + whoever owns deploys.

---

## P3 — Un-publish ports + kill MCP + relocate CI
**Acceptance:** 152736, 45329, 48080, 82023, 48288 → Fixed; Req 2.2.2 segmentation demonstrable.

**A · Control tests**
```bash
# NEGATIVE: from off-host, only 443 should answer
nmap -p 1-65535 172.16.2.39                       # expect: only 443 open (and 22 from admin CIDR)
# spot-check the offenders are gone from the network:
for p in 6379 5672 15672 9090 3001 8081 8080 9001 44306 44324 7002; do nc -zv 172.16.2.39 $p; done   # expect: all refused (except gateway/web if still public)
# MCP process gone
ssh admin@172.16.2.39 'sudo ss -tlnp | grep -i mcp'   # expect: no output
```
**B · Functional regression** (this is the highest-connectivity-risk phase)
- Gateway reachable on 443; SPA loads; API calls succeed.
- **Inter-service gRPC** works (payment↔posauth etc.) — verified after re-pointing URLs to docker DNS names.
- **RabbitMQ/MassTransit** messaging flows (publish→consume) still work.
- **Prometheus** targets `UP` (scraping over the internal network); Grafana dashboards render.
- Health checks green.
- CI jobs run on the **relocated** build server.

**Evidence:** `evidence/P3/` → before/after `nmap` full port scan, `ss -tlnp` showing MCP gone, a gRPC + a messaging round-trip log, Prometheus targets page, CI build on new host.
**Rollback trigger:** any inter-service call fails → restore the specific `ports:`/URL change for that service only.
**Sign-off:** DevOps + Backend lead + Infra.

---

## P4 — TLS edge (cert + protocol)
**Acceptance:** 38170, 38600, 530600, 38597 → Fixed; 86002/38116/38291/38704/38706/38718/42350/48340 → resolved/accepted.

**A · Control tests**
```bash
testssl.sh https://cmibills.b3gweb.com            # expect: valid CA cert, SAN matches FQDN, TLS1.2/1.3 only, A grade
echo | openssl s_client -connect 172.16.2.39:443 -servername cmibills.b3gweb.com 2>/dev/null | openssl x509 -noout -subject -dates   # CN/SAN + not-expiring
curl -sI --http1.0 https://cmibills.b3gweb.com    # expect: 426 / refused (no HTTP/1.0)
curl -sI https://cmibills.b3gweb.com | grep -i strict-transport-security   # expect: HSTS present
```
**B · Functional regression**
- Browser shows a **trusted** padlock (no warning) for web + auth FQDNs.
- **OIDC login** completes (redirect URIs are https, no scheme mismatch).
- Mobile/POS/API clients trust the new cert (no pinning break).

**Evidence:** `evidence/P4/` → `testssl.sh` report, cert subject/dates, HSTS header, a clean browser padlock screenshot, an OIDC login trace.
**Rollback trigger:** cert untrusted by clients / login redirect loop → revert to previous cert at the edge; keep old cert until new one validated.
**Sign-off:** Infra + Backend (auth).

---

## P5 — Enforce HTTPS + fix cookies
**Acceptance:** 150053, 86728, 150226, 13162, 150319 → Fixed; 150028/150018 accepted.

**A · Control tests**
```bash
curl -sI http://cmibills-auth.b3gweb.com/         # expect: 301 → https
curl -sI https://cmibills-auth.b3gweb.com/Account/Login | grep -i set-cookie
# expect every Set-Cookie: ... Secure; HttpOnly; SameSite=Lax
```
**B · Functional regression** (auth-flow risk is high — SameSite can break OIDC)
- Full **login → consent → callback** works on web.
- **"Remember me"/persistent session** works across requests.
- **Mobile & POS auth** flows still succeed (they hit the same cookies/redirects).
- No mixed-content console errors on the SPA.

**Evidence:** `evidence/P5/` → 301 redirect, `Set-Cookie` flags, a complete login trace on web + mobile, targeted re-scan.
**Rollback trigger:** login/redirect loop or cookie dropped → revert cookie policy commit; keep TLS edge (P4) in place.
**Sign-off:** Backend (auth) + QA.

---

## P6 — Gateway hardening (headers / Swagger / 5XX / banner)
**Acceptance:** 48001, 48131, 150042, 150004, 45266 → Fixed.

**A · Control tests**
```bash
curl -sI https://cmibills.b3gweb.com/ | grep -Ei 'content-security-policy|referrer-policy|x-frame|x-content-type'
curl -sI https://cmibills.b3gweb.com/swagger        # expect: 404 in prod
curl -s  https://cmibills.b3gweb.com/<bad-path> -o /dev/null -w '%{http_code}'   # expect: clean 404, no stack trace
curl -sI https://cmibills.b3gweb.com/ | grep -i server   # expect: no Kestrel/version
```
**B · Functional regression**
- **CSP is report-only first** — confirm the SPA + OpenIddict login still fully work and collect violation reports for a monitoring period **before** switching to enforcing.
- Health/metrics reachable **only** internally now, not publicly.

**Evidence:** `evidence/P6/` → header dumps, `/swagger` 404, forced-error clean response, CSP report-only sample + the decision log to enforce.
**Rollback trigger:** CSP breaks the SPA when enforced → drop back to report-only; headers themselves are low-risk.
**Sign-off:** Backend lead.

---

## P7 — Rebuild front nginx + Angular hygiene
**Acceptance:** all nginx CVE QIDs → Fixed(rebuild)/Disputed; 12230, 13910, 86672, 45433, 150731, 86729, 150112, 150222, 150823 → Fixed.

**A · Control tests**
```bash
docker exec cmibills_web nginx -v                 # expect: 1.27.x (patched)
docker exec cmibills_web nginx -V 2>&1 | tr ' ' '\n' | grep -iE 'mp4|mail|dav'   # expect: empty → dispute evidence
curl -sI https://cmibills.b3gweb.com/ | grep -i server            # expect: no nginx version
curl -s -X TRACE https://cmibills.b3gweb.com/ -o /dev/null -w '%{http_code}'   # expect: 405
curl -sI https://cmibills.b3gweb.com/index.html                   # no stock "Welcome to nginx"
```
**B · Functional regression**
- SPA loads; **deep-link routes** work (`try_files … /index.html`).
- Static assets, API proxying all fine.

**Evidence:** `evidence/P7/` → `nginx -V` (the dispute proof that mp4/mail/dav aren't compiled), TRACE 405, SPA route test, and the **filed Qualys disputes** for the false-positive CVEs.
**Rollback trigger:** SPA/routing breaks → re-tag to `v1.0.0` in the 2 compose files, redeploy.
**Sign-off:** Frontend + DevOps.

---

## P8 — Accept & document
**Acceptance:** 45017, 82063, 48118, 86565, 150010, 150009, 150020, 150021, 45038, 45426, 6, 82038, 82040, 82045, 82046, 82048, 82056, 150845 → Accepted in the QSA worksheet.

**Validation:** no technical test — the "control" is a **documented risk-acceptance** with rationale (e.g., 150845 = legitimate Fatourati/CMI endpoints). Confirm each has an entry + owner + rationale in [`tracking/qid-tracking-matrix.md`](tracking/qid-tracking-matrix.md).
**Evidence:** `evidence/P8/` → the completed acceptance register.
**Sign-off:** QSA/compliance owner.

---

## Final validation (after all phases)
1. **Targeted re-scans** per phase (Qualys supports re-scanning specific QIDs/host) — fastest feedback loop; run at each phase close.
2. **Full ASV re-scan** of `172.16.2.39` once P1–P7 are prod + validated.
3. **Compare** against this baseline: **0 open S3+ (CVSS≥4)** — every one is either *Fixed* or *Disputed-and-accepted*; S1/S2 informational are *Accepted*.
4. **Dispute pack:** attach the `nginx -V` and TLS-termination evidence for the false-positive CVEs so the ASV can clear them.
5. **Attestation:** archive the clean scan + the completed [`tracking/qid-tracking-matrix.md`](tracking/qid-tracking-matrix.md) as the PCI evidence bundle.

### Exit criteria (definition of "done" for the whole effort)
- ☐ All 4 criticals Fixed and re-scan-confirmed.
- ☐ 0 open CVSS≥4 findings (Fixed or accepted-Dispute).
- ☐ Only 443 (and admin-CIDR 22) reachable from the network → Req 2.2.2 satisfied.
- ☐ Functional regression green on: login (web+mobile+POS), a payment, gRPC, messaging.
- ☐ Evidence pack complete under `evidence/`; QSA worksheet 100% dispositioned.

---

## Validation tracking

| Phase | A · Control test | B · Functional regression | Evidence captured | Targeted re-scan | Signed off |
|---|---|---|---|---|---|
| P1 Redis | ☐ | ☐ | ☐ | ☐ | ☐ |
| P2 OpenSSH | ☐ | ☐ | ☐ | ☐ | ☐ |
| P3 Exposure | ☐ | ☐ | ☐ | ☐ | ☐ |
| P4 TLS | ☐ | ☐ | ☐ | ☐ | ☐ |
| P5 HTTPS+cookies | ☐ | ☐ | ☐ | ☐ | ☐ |
| P6 Gateway | ☐ | ☐ | ☐ | ☐ | ☐ |
| P7 Front nginx | ☐ | ☐ | ☐ | ☐ | ☐ |
| P8 Accept | — | — | ☐ | — | ☐ |
| **Final** full re-scan + attestation | ☐ | ☐ | ☐ | ☐ | ☐ |

## Sign-off matrix
| Role | Responsible for |
|---|---|
| DevOps lead | P1, P3, P7 (compose/tag), evidence infra |
| Server-Infra | P2, P3 (host/firewall/MCP/CI), P4 |
| Backend lead | P1 (conn-strings), P5, P6, auth regression |
| Frontend lead | P7 (image build), Angular hygiene |
| QA | Layer B functional regression across phases |
| Security / QSA owner | Layer C re-scans, disputes, P8 acceptance, final attestation |
