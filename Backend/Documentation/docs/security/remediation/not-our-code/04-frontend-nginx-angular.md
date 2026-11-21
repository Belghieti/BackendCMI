> 🅱️ **B3G RESPONSIBILITY — Angular front repo.** "Not-our-code" here means *not this backend repo* — it's still **B3G's** (the separate Angular/nginx front repo), **not CMI**. See [RESPONSIBILITY-SPLIT.md](../../RESPONSIBILITY-SPLIT.md).

# Not-our-code · Front-end nginx rebuild + Angular hygiene

**Closes:** all NGINX CVEs (S4/S3/S2 — see detail report), 12230/13910 (default page), 86672 (dir listing), 45433/150731 (version banner), 150823 (TRACE, the front portion), 86729/150112 (autocomplete), 150222 (reverse tabnabbing).
**Owner:** Frontend · **Where:** the **separate Angular/nginx repo** that builds `cmibills_web` · **Effort:** Low–Med (~1–2h there + image rebuild)

## Why it's not in this backend repo
The web front ships as a **prebuilt image tar** (`etc/docker/cmibills_web_package/cmibills_web_latest.tar`, registry `172.16.2.186:5001/cmibills_web:v1.0.0`). There is **no `Dockerfile`, no `nginx.conf`, no Angular source** in this repo — only the image **tag** referenced in `etc/docker/cmibills_web_package/docker-compose.web.yml:6` and `etc/docker/docker-compose.front.yml:43`. All `.NET` services/gateways run on Kestrel, so the "nginx" findings come **only** from this one front image.

## The single root fix (clears almost the whole NGINX cluster)
In the front repo:
1. Change the Dockerfile base to a **current patched nginx**: `FROM nginx:1.27-stable-alpine`.
2. In `nginx.conf` `http{}`: add `server_tokens off;` (kills the version banner that drives every 2026-CVE banner match).
3. Remove the stock default vhost + welcome page: delete `/etc/nginx/conf.d/default.conf` and the `/usr/share/nginx/html` welcome page; ensure the only `server{}` has a real `server_name`, `root` at the Angular `dist`, and `location / { try_files $uri $uri/ /index.html; }`.
4. Disable TRACE/TRACK: `if ($request_method ~ ^(TRACE|TRACK)$) { return 405; }`.
5. (If this front terminates TLS) add the security headers + HSTS here too.
6. Rebuild, push a new tag to `172.16.2.186:5001/cmibills_web:<newtag>`.

Then **in this backend repo (DevOps, one line each):** bump the tag `v1.0.0 → <newtag>` in `docker-compose.web.yml:6` and `docker-compose.front.yml:43`, `docker compose up -d cmibills_web`, re-scan.

## Most NGINX CVEs here are false positives — verify, then dispute
A static-file SPA does not compile/use the modules behind most of these CVEs. Confirm once:
```bash
docker exec cmibills_web nginx -V 2>&1 | tr ' ' '\n' | grep -iE 'mp4|mail|dav|with-http_'
```
Expect **no** `mp4`, `mail`, `dav`. With that output you can mark these as false positives and dispute them in Qualys (also auto-cleared by the rebuild):
- **mp4** (732383, 732378/520029, 734036/520124, 150247), **mail** (734037/520125, 733939/520126), **dav** (733935/520123), **scgi/uwsgi** (734250/520177), **client-cert bypass** (732377 — no mutual-TLS), and the **SSL-upstream/OCSP** CVEs (733929/520128, 733936, 734251/520180) since the front talks **plaintext** to upstreams.
- **Genuinely worth the rebuild** (default modules, may be reachable): rewrite (734246/520176, 734327), charset (734248/520178), buffer-overflow (732963).

## Angular template hygiene (Low / near-zero real risk)
In the Angular source:
- Password input → `autocomplete="new-password"` (login) / `"current-password"`; other sensitive fields → `autocomplete="off"` (86729, 150112).
- Every `target="_blank"` anchor → add `rel="noopener noreferrer"` (150222) — modern browsers already imply this, so it's scanner hygiene.
- Front CSP/Referrer-Policy headers (the SPA portion of 48001/48131) via `add_header` in the same `nginx.conf`.

> If Qualys flagged autocomplete on the **AuthServer login** specifically (ABP Account/LeptonX page from a NuGet module), that one *can* be fixed in this repo by scaffolding an override at `apps/auth-server/CMIBills.AuthServer/Pages/Account/Login.cshtml` — but it doesn't exist today and is a vendor-page override, not core code.

## Verify
`docker exec cmibills_web nginx -v` shows the patched version; `curl -I` has no `Server` version + no default page; TRACE → 405; re-scan clears the cluster.
