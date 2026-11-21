# Code-side · Cookie security (Secure / SameSite / HttpOnly)

**Closes:** 13162 (session cookie missing Secure), 150319 (weak cookies / SameSite stripped), 150028 (cookies collected — informational).
**Owner:** Backend · **Repo:** ✅ · **Effort:** Easy–Med
**Dependency:** `Secure` only emits over HTTPS → pair with the TLS edge (`../not-our-code/02-host-tls-certificate.md`) and the HSTS/forwarded-headers in `03-gateway-headers-https-swagger.md`.

## Root cause
The auth surface runs over **plain HTTP**, and the cookie policy is conditional on the request being HTTPS:
- `apps/auth-server/CMIBills.AuthServer/CMIBillsAuthServerModule.cs:185` — bare `app.UseCookiePolicy()` (default `SameAsRequest` → no `Secure` over HTTP).
- `apps/auth-server/CMIBills.AuthServer/Utils/SameSiteCookiesServiceCollectionExtensions.cs:7-30` — a custom `CheckSameSite` that **downgrades SameSite to Unspecified whenever the request is not HTTPS** → the "weak cookie" signature.
- `apps/web/CMIBills.Web/CMIBillsWebModule.cs:248,403,427,429` — `CookieSecurePolicy.None` hard-coded (UseCookiePolicy + auth cookie + OIDC Correlation/Nonce).
- `apps/backoffice/CMIBills.Backoffice/BackofficeModule.cs:119-126` and `apps/public/CMIBills.Web.Public/CMIBillsWebPublicModule.cs:150-157` — `Secure = Always` set **only inside `IsDevelopment()`** → production falls back to `SameAsRequest` (backwards).

## The change
**AuthServer** — replace the bare `UseCookiePolicy()` with explicit policy and stop the unconditional SameSite downgrade:
```csharp
app.UseCookiePolicy(new CookiePolicyOptions
{
    Secure = CookieSecurePolicy.Always,
    HttpOnly = HttpOnlyPolicy.Always,
    MinimumSameSitePolicy = SameSiteMode.Lax,
});
```
Gate the `CheckSameSite` helper so it only rewrites for known legacy user-agents, not for the whole HTTP transport (once HTTPS fronting + `X-Forwarded-Proto` are in place, the default already yields `Secure`).

**CMIBills.Web** — flip the four `CookieSecurePolicy.None` → `CookieSecurePolicy.Always` (lines 248, 403, 427, 429). *First confirm this MVC app is actually deployed — the host's `cmibills_web` is the Angular SPA; treat as latent-prod-misconfig regardless.*

**Backoffice / Public** — move the `CookiePolicyOptions { Secure = Always }` **out** of the `IsDevelopment()` branch so production forces `Secure`.

## Note on the front SPA cookies
If Qualys attributed any cookie (e.g. `XSRF-TOKEN`) to the static front (`cmibills_web` image), those attributes are controlled by the Angular build/nginx in the separate front repo → `../not-our-code/04-frontend-nginx-angular.md`. Confirm via the `Set-Cookie` source host:port in the scan evidence.

## Verify
Over HTTPS, `curl -I` the login → every `Set-Cookie` carries `Secure; HttpOnly; SameSite=Lax`. QID 150028 quiets once the attributes are correct.
