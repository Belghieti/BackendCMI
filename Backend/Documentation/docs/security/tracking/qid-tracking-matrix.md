# QID Tracking Matrix

Per-finding status for the Qualys PCI scan (`172.16.2.39`, 2026-06-22). Use this as the working tracker / QSA evidence.

**Disposition:** `FIX` = remediate · `DISPUTE` = false positive, submit evidence to ASV · `ACCEPT` = informational / risk-accepted
**Status:** `Open` → `In progress` → `Done` (update as you go) · **Repo:** ✅ this repo / ⛔ host or front repo

## Critical (S5)
| QID | Finding | Owner | Repo | Disposition | Status | Ref |
|---|---|---|---|---|---|---|
| 19994 | Redis no authentication | DevOps | ✅ | FIX | Open | 00-CRITICAL-FIXES §Fix1 |
| 733259 | Redis RCE CVE-2025-49844 | DevOps | ✅ | FIX | Open | 00-CRITICAL-FIXES §Fix1 |
| 42046 | OpenSSH regreSSHion CVE-2024-6387 | Server-Infra | ⛔ | FIX | Open | not-our-code/01 |
| 38904 | OpenSSH ssh-agent RCE CVE-2023-38408 | Server-Infra | ⛔ | FIX | Open | not-our-code/01 |

## High (S4)
| QID | Finding | Owner | Repo | Disposition | Status | Ref |
|---|---|---|---|---|---|---|
| 732736 | Redis RCE CVE-2025-32023 | DevOps | ✅ | FIX | Open | code-side/01 |
| 732158 | Redis RCE CVE-2024-46981 | DevOps | ✅ | FIX | Open | code-side/01 |
| 732735 | Redis DoS CVE-2025-48367 | DevOps | ✅ | FIX | Open | code-side/01 |
| 150053 | Login form not over HTTPS | Mixed | ✅/⛔ | FIX | Open | code-side/03 + not-our-code/02 |
| 734246/520176 | Nginx rewrite overflow CVE-2026-42945 | Frontend | ⛔ | FIX (rebuild) | Open | not-our-code/04 |
| 734327 | Nginx rewrite CVE-2026-9256 | Frontend | ⛔ | FIX (rebuild) | Open | not-our-code/04 |
| 732383 | Nginx mp4 CVE-2022-41741/42 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 733935/520123 | Nginx dav + SSL-upstream CVE-2026-27654 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 734036/520124 | Nginx mp4 overflow CVE-2026-32647/27784 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 734037/520125 | Nginx mail_auth_http CVE-2026-27651 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 38919 | OpenSSH auth-bypass CVE-2023-51767 | Server-Infra | ⛔ | DISPUTE (cleared by patch) | Open | not-our-code/01 |
| 38968 | OpenSSH CVE-2025-26465 | Server-Infra | ⛔ | FIX (patch) | Open | not-our-code/01 |

## Medium (S3)
| QID | Finding | Owner | Repo | Disposition | Status | Ref |
|---|---|---|---|---|---|---|
| 731821 | Redis RCE CVE-2024-31449 | DevOps | ✅ | FIX | Open | code-side/01 |
| 731824 | Redis DoS CVE-2024-31228 | DevOps | ✅ | FIX | Open | code-side/01 |
| 732157 | Redis DoS CVE-2024-51741 | DevOps | ✅ | FIX | Open | code-side/01 |
| 732457 | Redis DoS CVE-2025-21605 | DevOps | ✅ | FIX | Open | code-side/01 |
| 48001 | CSP header missing | Backend | ✅ | FIX (report-only first) | Open | code-side/03 |
| 150042 | Server returns 5XX during scan | Backend | ✅ | FIX | Open | code-side/03 |
| 86728 | Plain-text form-based auth | Mixed | ✅/⛔ | FIX | Open | code-side/03 + not-our-code/02 |
| 530600 | HTTP/1.0 downgrade accepted | Server-Infra | ⛔ | FIX | Open | not-our-code/02 |
| 38984 | OpenSSH Terrapin CVE-2023-48795 | Server-Infra | ⛔ | FIX (harden) | Open | not-our-code/01 |
| 42017 | Remote mgmt service (SSH) exposed | Server-Infra | ⛔ | FIX (firewall) | Open | not-our-code/03 |
| 38915 | OpenSSH OS-cmd-inj CVE-2023-51385 | Server-Infra | ⛔ | DISPUTE (client-side) | Open | not-our-code/01 |
| 38928 | OpenSSH CVE-2023-51384 | Server-Infra | ⛔ | DISPUTE (client-side) | Open | not-our-code/01 |
| 38999 | OpenSSH CVE-2025-61984 | Server-Infra | ⛔ | DISPUTE (client-side) | Open | not-our-code/01 |
| 39008 | OpenSSH multiple 2026 CVEs | Server-Infra | ⛔ | FIX/pending-vendor | Open | not-our-code/01 |
| 732378/520029 | Nginx mp4 CVE-2024-7347 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 732963 | Nginx buffer overflow CVE-2025-53859 | Frontend | ⛔ | FIX (rebuild) | Open | not-our-code/04 |
| 733929/520128 | Nginx SSL-upstream CVE-2026-1642 | Frontend | ⛔ | DISPUTE (plaintext upstream) | Open | not-our-code/04 |
| 733936 | Nginx SSL-upstream CVE-2026-27784 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 733939 | Nginx mail_smtp CVE-2026-28753 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 734248/520178 | Nginx charset CVE-2026-42934 | Frontend | ⛔ | FIX (rebuild) | Open | not-our-code/04 |
| 734250/520177 | Nginx scgi/uwsgi CVE-2026-42946 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 734251/520180 | Nginx ssl/OCSP CVE-2026-40701 | Frontend | ⛔ | DISPUTE/FIX (verify TLS) | Open | not-our-code/04 |

## Low (S2)
| QID | Finding | Owner | Repo | Disposition | Status | Ref |
|---|---|---|---|---|---|---|
| 152736 | Prometheus /metrics ×14 | DevOps/Backend | ✅ | FIX (un-publish) | Open | code-side/02 |
| 150823 | HTTP TRACE ×15 | Frontend | ⛔ | FIX | Open | not-our-code/04 |
| 150319 | Weak cookies | Backend | ✅ | FIX | Open | code-side/04 |
| 13162 | Session cookie missing Secure | Backend | ✅ | FIX | Open | code-side/04 |
| 150004 | Predictable resource / forced browsing | Backend | ✅ | FIX (Swagger off) | Open | code-side/03 |
| 38170 | TLS cert CN ≠ FQDN | Server-Infra | ⛔ | FIX (cert) | Open | not-our-code/02 |
| 86729 | Autocomplete on password | Frontend | ⛔ | FIX | Open | not-our-code/04 |
| 150112 | Sensitive-field autocomplete | Frontend | ⛔ | FIX | Open | not-our-code/04 |
| 38909 | SSH SHA1 (ssh-rsa) | Server-Infra | ⛔ | FIX (harden) | Open | not-our-code/01 |
| 38979 | OpenSSH CVE-2025-32728 | Server-Infra | ⛔ | FIX (patch) | Open | not-our-code/01 |
| 38900 | OpenSSH CVE-2021-36368 | Server-Infra | ⛔ | DISPUTE | Open | not-our-code/01 |
| 38903 | OpenSSH user-enum CVE-2016-20012 | Server-Infra | ⛔ | DISPUTE | Open | not-our-code/01 |
| 732377 | Nginx client-cert bypass CVE-2025-23419 | Frontend | ⛔ | DISPUTE (no mutual-TLS) | Open | not-our-code/04 |
| 520126 | Nginx mail_smtp CRLF CVE-2026-28753 | Frontend | ⛔ | DISPUTE | Open | not-our-code/04 |
| 45266 | Web server HTTP protocol versions/banner | Mixed | ⛔/✅ | FIX (banner) | Open | code-side/03 + not-our-code/04 |
| 45017 | OS detected | Server-Infra | ⛔ | ACCEPT | Open | reports/detail |
| 82063 | Host uptime (TCP timestamp) | Server-Infra | ⛔ | ACCEPT | Open | reports/detail |
| 150018 | Connection error during scan | DevOps | ✅ | ACCEPT (re-scan) | Open | reports/detail |

## Informational (S1) — elevated items first
| QID | Finding | Owner | Repo | Disposition | Status | Ref |
|---|---|---|---|---|---|---|
| 48288 | **MCP server detected** | Server-Infra | ⛔ | FIX (kill process) | Open | not-our-code/03 |
| 45329 | RabbitMQ Management UI (15672) | DevOps | ✅ | FIX (un-publish) | Open | code-side/02 |
| 48080 | RabbitMQ AMQP (5672) ×2 | DevOps | ✅ | FIX (un-publish) | Open | code-side/02 |
| 45310 | Redis not bound to localhost | DevOps | ✅ | FIX | Open | code-side/01 |
| 48131 | Referrer-Policy missing ×19 | Backend | ✅ | FIX | Open | code-side/03 |
| 38600 | TLS cert expiring < 6 months | Server-Infra | ⛔ | FIX (renew) | Open | not-our-code/02 |
| 150226 | Pages collecting sensitive info over HTTP | Mixed | ✅/⛔ | FIX (TLS edge) | Open | not-our-code/02 |
| 45312 | Redis version disclosed | DevOps | ✅ | FIX (image bump) | Open | code-side/01 |
| 150222 | Reverse tabnabbing | Frontend | ⛔ | FIX | Open | not-our-code/04 |
| 48259 | SSH ChaCha20/CBC-EtM detected | Server-Infra | ⛔ | FIX (harden) | Open | not-our-code/01 |
| 150845 | Business-logic abuse: external domains | Backend | ✅ | ACCEPT (legit Fatourati/CMI) | Open | reports/detail |

## Informational (S1) — accept / document
| QIDs | Group | Disposition |
|---|---|---|
| 12230, 13910, 86672, 45433, 150731 | nginx default page / version banner (front image) | FIX-optional / ACCEPT (rebuild covers) |
| 86002, 38116, 38291, 38597, 38704, 38706, 38718, 42350, 48340 | SSL/TLS inventory (edge) | ACCEPT (resolved by cert+TLS hardening) |
| 82023, 82038, 82040, 82045, 82046, 82048, 82056, 6 | TCP/IP + DNS fingerprint | ACCEPT |
| 45038, 45426, 150009, 150020, 150021, 150010 | scanner diagnostics | ACCEPT |
| 48118, 86565, 150028 | HTTP method/header/cookie inventory | ACCEPT (opt: `AddServerHeader=false`) |
| 38047, 38050 | SSH banner | ACCEPT (dup of OpenSSH cluster) |

---

### Roll-up
| Disposition | Approx. count |
|---|---|
| FIX | ~45 |
| DISPUTE (false positive) | ~17 |
| ACCEPT (informational) | ~48 |
| **Total unique QIDs** | **110** |
