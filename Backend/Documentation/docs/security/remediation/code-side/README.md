# Remediation — Code-side (fixable in THIS repo)

These are the findings whose fix lives in the CMIBills backend repo: docker-compose, the ABP/.NET gateways, the AuthServer, and the MVC apps. All can be implemented, reviewed, and committed here (branch off `release/v1.0.4`).

| Doc | Theme | QIDs closed | Owner | Effort |
|---|---|---|---|---|
| [`01-redis-hardening.md`](01-redis-hardening.md) | Redis no-auth + CVEs | 19994, 733259, 732736, 732158, 732735, 731821, 731824, 732157, 732457, 45310, 45312 | DevOps | Easy–Med |
| [`02-docker-port-exposure.md`](02-docker-port-exposure.md) | Un-publish host ports (attack surface) | 152736, 45329, 48080, 82023, partial 48131/86728/150004 | DevOps | Med |
| [`03-gateway-headers-https-swagger.md`](03-gateway-headers-https-swagger.md) | Security headers, HSTS/HTTPS, Swagger-off, 5XX handler, Kestrel banner | 48001, 48131, 530600, 150042, 150004, 150823(opt), 45266 | Backend | Med |
| [`04-cookie-security.md`](04-cookie-security.md) | Secure/SameSite/HttpOnly cookies | 13162, 150319, 150028 | Backend | Easy–Med* |

\* Cookie + login-HTTPS fixes only take full effect once a TLS edge exists — see `../not-our-code/02-host-tls-certificate.md`.

**Build/verify note:** this environment restores NuGet offline; build/test the affected projects in CI or a connected dev box, not here. Each doc lists what to smoke-test after the change.
