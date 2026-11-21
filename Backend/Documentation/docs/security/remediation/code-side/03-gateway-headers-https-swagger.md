# Code-side · Gateway hardening (headers, HTTPS/HSTS, Swagger, 5XX, Kestrel banner)

**Closes:** 48001 (CSP), 48131 (Referrer-Policy ×19), 530600 (HTTP/1.0), 150042 (5XX), 150004 (forced browsing), 45266/banner; optional 150823 (TRACE).
**Owner:** Backend · **Repo:** ✅ · **Effort:** Med

All of these are missing middleware/config in the two YARP gateways, the AuthServer, and the MVC hosts.

## 1) Security headers (48001 CSP, 48131 Referrer-Policy)
Both gateways add **no** security headers today; AuthServer calls `app.UseAbpSecurityHeaders()` (`CMIBillsAuthServerModule.cs:183`) but ABP 9.2 does **not** emit Referrer-Policy and CSP is off by default.

In `gateways/web/CMIBills.WebGateway/CMIBillsWebGatewayModule.cs` and `gateways/public/CMIBills.PublicGateway/CMIBillsPublicGatewayModule.cs` `OnApplicationInitialization` (after `UseRouting`, before `MapReverseProxy`):
```csharp
app.UseAbpSecurityHeaders();                     // X-Content-Type-Options, X-Frame-Options, X-XSS
app.Use(async (ctx, next) =>                      // ABP doesn't set Referrer-Policy
{
    ctx.Response.OnStarting(() =>
    {
        ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        return Task.CompletedTask;
    });
    await next();
});
```
CSP (in `ConfigureServices`) — start **report-only** so the Angular SPA / OpenIddict login don't break:
```csharp
Configure<Volo.Abp.AspNetCore.Security.AbpSecurityHeadersOptions>(o =>
{
    o.UseContentSecurityPolicyHeader = true;       // promote to enforcing after a monitoring period
    o.ContentSecurityPolicyValue =
        "default-src 'self'; object-src 'none'; frame-ancestors 'self'; form-action 'self'";
});
```
> Per-service Referrer-Policy: ~13 microservices are scanned directly. Either un-publish their ports (`02-docker-port-exposure.md`) so only the gateway is scanned, **or** uncomment the existing `//app.UseAbpSecurityHeaders(); //TODO` at `services/administration/.../CMIBillsAdministrationServiceModule.cs:160` and `services/identity/.../CMIBillsIdentityServiceModule.cs:138` and add the same to the other service modules.

## 2) HTTPS redirect + HSTS (530600, and enables 150053/86728/cookies)
No host calls `UseHttpsRedirection`/`UseHsts` today. Add (non-Development) to both gateways and the AuthServer so the code is ready when the TLS edge lands:
```csharp
if (!env.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
```
Then in `apps/auth-server/CMIBills.AuthServer/appsettings.json`: set `AuthServer:Authority` to the `https://` URL, `RequireHttpsMetadata=true`, and drop `DisableTransportSecurityRequirement` once TLS is real. (`UseForwardedHeaders` is already present, so `X-Forwarded-Proto` from the proxy is honored.) The TLS edge itself is in `../not-our-code/02-host-tls-certificate.md`.

## 3) Production exception handler (150042 — raw 5XX during scan)
Both gateways only register `UseDeveloperExceptionPage()` in Development → unhandled/proxied faults surface as raw 500s. Add a non-dev handler (mirror what AuthServer does at `CMIBillsAuthServerModule.cs:~173` with `app.UseErrorPage()`):
```csharp
if (env.IsDevelopment()) app.UseDeveloperExceptionPage();
else app.UseExceptionHandler();      // or app.UseErrorPage();
```

## 4) Stop advertising predictable endpoints (150004 — forced browsing)
- `gateways/web/CMIBills.WebGateway/appsettings.json` and the public gateway: set `Swagger:IsEnabled=false` in prod.
- Remove/guard the `HomeController` `/` → `/swagger` redirect (`gateways/*/Controllers/HomeController.cs`).
- Restrict `/health-ui`, `/health-api`, `/metrics` to internal/IP-filtered access (mapped in `CMIBillsWebGatewayModule.cs`).

## 5) Optional banner/TRACE hardening (45266, 150823)
- Kestrel `Server` header: in the 6 `Program.cs` (gateways/web, gateways/public, auth-server, web, public, backoffice) add `builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);`.
- TRACE is already 405'd by Kestrel; the ×15 come from the front nginx → `../not-our-code/04-frontend-nginx-angular.md`. Optional defense-in-depth: a tiny middleware that 405s `TRACE` in the gateways.

## Verify
Re-scan or `curl -I https://<host>/` → headers present; `/swagger` 404 in prod; an unmapped path returns a clean 404/error page, not a stack trace; `Server` header gone.
