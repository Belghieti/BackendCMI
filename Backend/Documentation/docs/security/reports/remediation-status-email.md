# Remediation Status — Email (ready to send)

**To:** CMI Security / Infrastructure Team
**Cc:** CMIBills Project Management
**From:** B3G Platform Team
**Subject:** CMIBills — PCI Scan Remediation: Status & Action Split (Application vs. Host)

---

Hello,

Following the Qualys PCI scan of the CMIBills platform, B3G has completed a full triage of the findings and has already remediated the critical application-side items. Below is a consolidated status — Qualys IDs (**QID**) are included so each item can be traced back to the report.

## Summary
- **110 unique findings** reviewed and triaged; each assigned an owner (application vs. host).
- The **highest-severity application item** (unauthenticated, out-of-date Redis) has been **remediated**.
- **Remaining application-side items are low/minor-severity hardening**, in progress and staged for the next release.
- The **outstanding higher-severity items are host/OS-level** (SSH, reverse proxy, firewall) and require **CMI** action.

## ✅ Completed by B3G
- **Full analysis & triage** of all 110 findings, including false positives to be disputed with the ASV.
- **Redis (Critical):** upgraded to a patched release, **authentication enforced**, **network exposure removed**. Validated end-to-end.
  → **QID 19994, 733259** (CVE-2025-49844), **732736, 732158, 732735, 731821, 731824, 732157, 732457, 45310, 45312**.
- **Web Gateway hardening — developed and validated** (controlled deployment, staged for release):
  - HTTP security headers (CSP report-only, X-Frame-Options, X-Content-Type-Options, Referrer-Policy) → **QID 48001, 48131**.
  - Swagger disabled in production → **QID 150004**.
  - Production error handling (no stack-trace exposure) → **QID 150042**.
  - Server-banner suppression → **QID 45266**.
- **Auth Server transport/cookie hardening — prepared and validated by diagnosis** (TLS edge with a valid CA certificate confirmed).
  → **QID 13162, 150319, 150053, 86728, 150226**.

## 🔄 Remaining on B3G side — low / minor severity, in progress
- Release deployment of the gateway & auth-server hardening to the target environment.
- CSP **report-only → enforced** after a short monitoring window → **QID 48001**.
- **Secure-cookie flag over HTTPS** — defense-in-depth (transport already protected by the TLS edge) → **QID 13162, 150319**.
- Internal service-port hygiene — defense-in-depth → **QID 152736, 82023, 45329, 48080**.
- Minor front-end template hardening (autocomplete / external-link attributes / TRACE) → **QID 86729, 150112, 150222, 150823**.

## 🏢 Host / Infrastructure — CMI operational responsibility
- **OpenSSH:** update & harden the host SSH service + restrict administrative access. **[High]**
  → **QID 42046** (CVE-2024-6387 "regreSSHion"), **38904** (CVE-2023-38408), **38919, 38968, 38928, 38984, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259, 42017, 38047, 38050**.
- **Reverse proxy (nginx 1.20.1):** update; add HSTS, `server_tokens off`, enforce HTTP→HTTPS on all vhosts, enable at boot.
  → nginx CVEs: **QID 732383, 733935, 520123, 734036, 520124, 734037, 520125, 734246, 520176, 734327, 732378, 520029, 732963, 733929, 520128, 733936, 733939, 734248, 520178, 734250, 520177, 734251, 520180, 732377, 520126, 150247**; hardening: **530600** (HTTP/1.0), **38597**, **45433, 150731** (version).
- **Host firewall:** restrict inbound to 443 (+ admin SSH); close backend/management ports.
  → **QID 82023, 152736, 45329, 48080, 42017**.
- **TLS certificate:** renewal (expires **October 2026**) and CN/SNI consistency.
  → **QID 38170** (CN), **38600** (expiry), **86002, 38116, 38291, 38704, 38706, 38718, 42350, 48340** (SSL inventory).
- **Host hygiene:** remove non-application tooling from the host; maintain OS patching cadence.
  → **QID 48288** (MCP server detected), **45017, 82063, 82038, 82040, 82045, 82046, 82048, 82056**.

## Noted for the ASV (documentation)
- **False positives:** the nginx CVE QIDs above target modules **not enabled** in our configuration → to be **disputed** once the reverse proxy is updated.
- **~44 informational findings accepted** (banners, default pages, network fingerprinting) → **QID 12230, 13910, 48118, 86565, 86672, 150009, 150010, 150020, 150021, 45038, 45426, 6, 45312, 150028** (full list available on request).

We are on track on the application side and ready to align on a **joint remediation window** so host and application changes land together for a clean re-scan.

Best regards,
**[Your name]**
B3G Platform Team
