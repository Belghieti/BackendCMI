# Evidence Pack

Proof captured while executing [`../02-VALIDATION-PLAN.md`](../02-VALIDATION-PLAN.md). This is both the internal record and the PCI/QSA package. One folder per phase.

```
evidence/
├── P1/   Redis: port-refused output, NOAUTH proof, version, login+payment log, re-scan
├── P2/   OpenSSH: ssh -V, ssh-audit, sshd -T, nmap both networks, test login+deploy
├── P3/   Exposure: before/after full nmap, MCP-gone ss output, gRPC+messaging logs, CI-on-new-host
├── P4/   TLS: testssl.sh report, cert subject/dates, HSTS header, padlock screenshot, OIDC trace
├── P5/   HTTPS+cookies: 301 redirect, Set-Cookie flags, web+mobile+POS login traces
├── P6/   Gateway: header dumps, /swagger 404, forced-error response, CSP report-only sample
├── P7/   Front nginx: nginx -V (dispute proof), TRACE 405, SPA route test, filed Qualys disputes
├── P8/   Accept register (from tracking/qid-tracking-matrix.md)
└── final/ full ASV re-scan PDF, completed tracking matrix, attestation
```

## Naming convention
`P<n>_<QID-or-control>_<test>_<YYYYMMDD>.<ext>` — e.g. `P1_19994_external-port-refused_20260702.txt`, `P4_38170_testssl_20260703.html`.

## What counts as evidence
- **Command output** (text/screenshot) showing the **negative** test (vuln gone) **and** the **positive** test (app still works).
- **Targeted re-scan** result per phase; **full re-scan** at the end.
- **Sign-off**: who validated + date (record in `../02-VALIDATION-PLAN.md` tracking table).

## Handling (contains scan detail)
Internal only — do not distribute outside the PCI/security team. Prefer text/redacted screenshots over raw scan exports where possible.
