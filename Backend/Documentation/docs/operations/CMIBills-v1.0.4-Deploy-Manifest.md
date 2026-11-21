# CMIBills v1.0.4 — Security Release Deploy Manifest

Services touched, what to redeploy, the env/config each needs, and the live status of every rate-limit and anonymous endpoint. Grounded in `main..release/v1.0.4`.

- **DEV** = `.132` · Postgres · `dev` branch — the whole dev stack lives here; this manifest's redeploys target `.132`.
- **Release** = `release/v1.0.4` · Oracle — cherry-picked from dev; run **locally against `.131` Oracle** to test, **then deploy to QA**. Never on `.132`.
- Ingress: WebGateway `:44396`. _As of 2026-08-26._

---

## 01 · Services touched → deploy to DEV (.132)

Each row changed source, so each needs a new dev build deployed to `.132`. POSAuth's dev build is already there (the pubkey fix); the rest still need their `.132` deploy. Every service runs its EF migrator on boot, so schema/view migrations apply themselves.

| Service | Security change | Deploy → .132 | DB on boot |
|---|---|---|---|
| **POSAuthentication** (:44347 / gRPC 7004) | Bind terminal public key on first enrolment only (anti-takeover); session revocation fail-closed; LINQ-sort guard; gRPC parse. `06ad138`, `fcb9321` | **LIVE on .132** | view migrates on boot |
| **Payment** (:44380 / gRPC 7002) | Mass-assignment lockdown; BOLA scope; LINQ-sort guard; gRPC parse; async status persistence; + InternalApiKey to Notification. `1e4016e` | → .132 | migs auto on boot |
| **MerchantConfiguration** (:44301 / gRPC 7005) | Create-with-actor validation; LINQ-sort guard; gRPC parse (52 files). `29727e1` | → .132 | view re-provisions on boot |
| **AuthServer** (:44306) | Pre-auth account-takeover fix (F-01); per-username login rate limit (F-09); secure cookies; PCI headers. `a0345b7`, `04e270a`, `6f39256` | → .132 | — |
| **WebGateway** (:44396 sole ingress) | Block demo pages + health dashboards; drop dead routes; add security headers. `ce812e1` | → .132 | — |
| **Notification** | Internal-API-key handler (`X-Internal-Api-Key`) + endpoint hardening. `ab73c71` | → .132 | — |
| **ThemeManagement** | Server-side allow-list validation (stored XSS). `ccc6c88` | → .132 | — |
| **Identity** | OpenIddict seeder — scope seeding incl. ThemeManagement scope. `ab73c71` | → .132 · **1st** | seeds scopes on boot |
| **FileManagement** | Endpoint hardening (1 file). `ab73c71` | → .132 | — |
| **apps/web** (back-office SPA) | Request ThemeManagement scope; remove committed dev PEM keys (F-31). `a4b0e39` | REBUILD | — |

---

## 02 · Config / env changes a deployer must apply

Only one genuinely-new key pair this release; the rest are baked with working defaults but must be right per environment.

- **Payment ↔ Notification internal key — NEW, must match.** Payment sends `X-Internal-Api-Key` to Notification; both baked to the **same** value (works out-of-box). If you rotate it, rotate **both sides**:
  ```
  Notification__InternalApiKey  ==  RemoteServices__NotificationService__InternalApiKey
  ```
- **AuthServer login rate limit — baked, ON.** `RateLimit:AuthServer:LoginLimit` Enabled=true, 5 attempts / 15 min per username. Override via `RateLimit__AuthServer__LoginLimit__*` if needed.
- **Per-environment essentials (not new, but verify):** `AuthServer__Authority` / `AuthServer__MetaAddress` must point at the real AuthServer (default is `localhost:44306`). `Database__Provider=Oracle` for QA/.131. `Or_*` conn strings, `Redis__Configuration`, `RemoteServices__*__GrpcUrl`.
- **Oracle manual DB divergences (Oracle release only):** 3 `NOT NULL` relaxations (`PaymentMethods.ApiEndpoint`, `Operators.MerchantCode`, `Terminals.ExternalTerminalId`) + 1 data cell. **NOT in any migration** — reproduce on QA.

---

## 03 · Rate-limiting status — is it working?

Yes for the ones that matter. The F-09 per-username login limit is wired correctly now (previously mis-attached per-IP and inert).

| Control | Status | Limit | Notes |
|---|---|---|---|
| AuthServer · Login (F-09) | **ON** | 5 / 15 min per **username** | the real anti-brute-force control on `/connect/token` password grant |
| AuthServer · Global ceiling | **ON** | 1000 / 1 min | blanket safety cap with excluded paths |
| AuthServer · Token-endpoint | OFF | 100 / 1 min | available, not enabled |
| AuthServer · General-IP | OFF | 300 / 1 min | available, not enabled |
| Gateway limiter | **WIRED** | — | `AddGatewayRateLimiter` + `UseRateLimiter` in the pipeline |
| POSAuth · SoftPOS login lockout | **ON** | 5 fails / 15 min per device | code-level consts; opaque errors (no enumeration oracle) |
| POSAuth · verify-reference / auth | CRYPTO-GATED | — | gated by imprint + public-key match + RSA signature; not rate-limited by design |

---

## 04 · Anonymous / no-auth endpoints — status

The endpoints that don't carry a JWT. All hardened or crypto-gated. The gateway is a passthrough (no JWT), so `[Authorize]` stays service-side.

| Endpoint | Status | Detail |
|---|---|---|
| `verify-reference` | **HARDENED** | binds on FIRST enrolment only; a different key on an enrolled terminal → 409, never written. This was the takeover hole. |
| `softpos-login` | **HARDENED** | read + match only, never writes serial; per-device lockout; disabled Actor fails closed; opaque errors. |
| `initiate-auth` / `complete-auth` | CRYPTO-GATED | requires enrolled public-key match + valid imprint + RSA signature; no private key = cannot complete. |
| demos / health dashboards / dead routes | **BLOCKED** | 404 at the WebGateway (`ce812e1`); sole ingress closes the non-API surface in one deploy. |

---

## 05 · Deploy order (dependency-aware)

1. **Identity** first — seeds the OpenIddict scopes (incl. ThemeManagement). Deploy before back-office writes, or ThemeManagement calls 403.
2. **AuthServer** — takeover fix, per-username login limit, secure cookies.
3. **MerchantConfiguration** → **Payment** — MC before Payment (shared DB + gRPC). MC re-provisions the Oracle view on boot.
4. **Notification** with (or just before) **Payment** — they must carry the **same** `InternalApiKey`.
5. **POSAuthentication** (already on .132) · **ThemeManagement** · **FileManagement**.
6. **WebGateway** last among back-end (sole ingress). Then **rebuild apps/web**.

---

## 06 · Oracle release side — the one thing migrations won't do for you

For the **Oracle release track only** (local `.131` test → QA); `.132` is Postgres and unaffected. On Oracle the view/schema migrations re-apply on boot (the two view migs `dba9f02` / `0ef8057` are the Oracle equivalents of the dev Postgres view fixes). These manual divergences do **not** re-apply — reproduce them on QA:

- 3 columns relaxed `NOT NULL → NULL` (Oracle stores `''` as NULL): `PaymentMethods.ApiEndpoint`, `Operators.MerchantCode`, `Terminals.ExternalTerminalId`.
- 1 data cell: `PaymentMethods.ApiEndpoint` NULL → `' '` so Payment boots (model maps it non-nullable).

**Formalize before this leaves dev:** author a small Oracle migration for the three relaxations, or make the three models `string?`.
