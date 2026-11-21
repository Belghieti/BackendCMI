> 🏢 **CMI RESPONSIBILITY — host / edge.** The `:443` terminator + certificate live on CMI's edge, not the B3G deployment; **hand this off to CMI**. (B3G's part is only the app-side HTTPS-enforce, which depends on this.) See [RESPONSIBILITY-SPLIT.md](../../RESPONSIBILITY-SPLIT.md).

# Not-our-code · TLS certificate + edge hardening (`:443`)

**Closes:** 38170 (cert CN ≠ FQDN), 38600 (cert expiring < 6 months), 530600 (HTTP/1.0), 38597 (protocol tolerance); resolves the SSL-inventory S1 set (86002, 38116, 38291, 38704, 38706, 38718, 42350, 48340) as a side effect.
**Owner:** Server-Infra · **Where:** the edge proxy that terminates TLS on the host (NOT in this repo) · **Effort:** Med (~0.5–1 day)

## Why it's not in the repo
The whole stack is published as **plain HTTP** in `etc/docker/*.yml`; the gateways run Kestrel HTTP-only and AuthServer expects an upstream terminator (`UseForwardedHeaders`, `X-Forwarded-Proto`). There is **no `nginx.conf`, no `:443` mapping, no `ssl_*` config** anywhere under `etc/docker/`. Whatever answers on `172.16.2.39:443` (a host-level nginx, or the `cmibills_web` image) holds the cert/TLS settings **outside this repo**.

> ✅ First action: confirm *what actually terminates `:443`* (`docker ps` / `ss -tlnp` on the host, check the `cmibills_web` nginx). That tells you which config file to edit.

## What to fix
**1) Certificate (38170 + 38600).** Replace the self-signed/IP/mismatched cert with a **CA/Let's Encrypt cert whose SAN covers the real FQDNs** — `cmibills.b3gweb.com` and `cmibills-auth.b3gweb.com` (already declared in `apps/auth-server/CMIBills.AuthServer/appsettings.json:29-30` as `App:SelfUrl`/`CorsOrigins`). Automate renewal (certbot/acme.sh cron, or replicate the existing Helm `cert-manager` `letsencrypt` issuer pattern — see `etc/helm/create-tls-secrets.ps1`, `etc/helm/cmibills/charts/*/templates/*-ingress.yaml`). One cert clears both QIDs.

**2) Protocol hardening (530600 + 38597).** On the edge proxy:
```nginx
ssl_protocols TLSv1.2 TLSv1.3;          # drop TLS1.0/1.1/SSLv3
ssl_ciphers <modern suite>;
ssl_prefer_server_ciphers on;
add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;
if ($server_protocol = HTTP/1.0) { return 426; }   # stop honoring HTTP/1.0 downgrade
server_tokens off;
proxy_hide_header Server;
```

**3) Informational SSL inventory** (86002/38116/38291/38704/38706/38718/42350/48340): no separate action — they resolve once the cert is valid and TLS1.2/1.3-only is enforced. Mark **Accept** in the PCI worksheet.

## Make it version-controlled (recommended)
Codify the edge by adding a TLS-terminating reverse-proxy service (nginx/Traefik) + its `nginx.conf` under `etc/docker/` (alongside `docker-compose.front.yml`), mirroring the Helm ingress settings. Then the cert/protocol config stops living untracked on the host. *(This part can live in this repo even though the current edge does not.)*

## Verify
`sslyze`/`testssl.sh 172.16.2.39:443` → valid SAN cert for the real FQDN, TLS1.2/1.3 only, HSTS present, HTTP/1.0 refused.

---

## ✅ ACTUAL STATE — dev host `dev-cmi-bills` (inspected 2026-07-03)
The TLS edge is a **host nginx on RHEL** (`/etc/nginx/conf.d/cmibills.conf`, nginx **1.20.1**), already reverse-proxying to the backends and **already good** in most respects:
- **Cert:** real **Sectigo OV wildcard `*.cmi.co.ma`** (SAN `*.cmi.co.ma`, `cmi.co.ma`), valid **2026-04-11 → 2026-10-26**. Not self-signed. `/etc/nginx/ssl/CMI-Global2026-Cert.crt` + `.key`.
- **Vhosts:** `dev-cmibills-gateway.cmi.co.ma`→`44396`, `…authserver`→`44306`, `…backoffice`→`44324`, `…ntfy`→`8066`; `ssl_protocols TLSv1.2 TLSv1.3`; **`X-Forwarded-Proto $scheme` already forwarded**.
- **SELinux:** Disabled (no `httpd_can_network_connect` blocker).

### Gaps to close on this host nginx (checklist for CMI / host admin)
1. **`dnf update nginx`** — 1.20.1 is the scanned `:443`; owns the nginx CVEs (mp4/dav/mail modules are compiled but **not used** by this pure reverse proxy → not exploitable, but patch anyway / dispute rationale = "module not configured").
2. **`systemctl enable nginx`** — service is currently **`disabled`** → won't start on reboot.
3. **Add HSTS** — `add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;` on the 443 vhosts.
4. **`server_tokens off;`** in `http{}` — stops version disclosure.
5. **Catch-all 80→443** — make the default `listen 80; server_name _;` block `return 301 https://$host$request_uri;` (keep a `location /.well-known/acme-challenge/` for renewal); today only the authserver vhost redirects.
6. **Reject HTTP/1.0** — `if ($server_protocol = HTTP/1.0) { return 426; }` (finding **530600**).
7. **Modern ciphers** — `ssl_ciphers …; ssl_prefer_server_ciphers on; ssl_session_cache shared:SSL:10m;` (finding **38597**).
8. **Baseline headers at the edge** — `add_header X-Content-Type-Options nosniff; X-Frame-Options SAMEORIGIN; Referrer-Policy strict-origin-when-cross-origin;` so the front/backoffice/ntfy vhosts (which don't traverse the gateway) also get them (gateway vhost sets them in-app — skip there or accept a duplicate).
9. **firewalld** — appears **inactive** → allow only `443` (+`22` from admin), block raw backend ports (`44xxx`, `6379`, `15672`, `9000/9443`, `8066`). (Wave 3 exposure win.)
10. **Prod CN-mismatch (38170)** — ensure a no-SNI/IP request to `:443` doesn't fall back to the commented-out self-signed `/etc/pki/nginx/server.crt`; serve the real cert or `return 444`.
11. **Renewal** — cert expires **2026-10-26** (finding 38600); confirm CMI's renewal process.
12. **`systemctl enable nginx`** — service is `disabled`; won't survive a reboot.

> Because the edge already forwards `X-Forwarded-Proto`, the **app-side** Wave 2 work is mostly **env vars** (`AuthServer__Authority=https…`, `AuthServer__RequireHttpsMetadata=true`, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`) — cookies emit `Secure` automatically once the app sees https. Only CSP-enforce is a (small, optional) code change.
