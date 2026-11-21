# Intent — `ActorPaymentMode` create with `AuthRequirement` answers 404 (re-read of an unsaved insert) · CORS origin missing on dev-cmi

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-08 |
| **Change folder** | `docs/sdlc/changes/2026-09-08-actor-payment-mode-create-404/` |

## Raw request (unedited)
> go for all 4 , when you end start the inten of teh aquireur and the intent of this new bug "[16:21:49 INF] Executed endpoint 'CMIBills.Payment.ActorPaymentModes.ActorPaymentModesAppService.CreateAsync (CMIBills.Payment)'
> [16:21:49 INF] Request finished HTTP/1.1 POST http://cmibills_payment:44380/api/payment/actor-payment-modes - 404 null application/json; charset=utf-8 24.1251ms
> [16:21:51 INF] Request starting HTTP/1.1 POST http://cmibills_payment:44380/api/payment/actor-payment-modes - application/json 197
> [16:21:51 INF] CORS policy execution failed.
> [16:21:51 INF] Request origin https://dev-cmibills-gateway.cmi.co.ma does not have permission to access the resource.
> [16:21:51 INF] Executing endpoint 'CMIBills.Payment.ActorPaymentModes.ActorPaymentModesAppService.CreateAsync (CMIBills.Payment)'
> […]
> [16:21:51 ERR] ---------- RemoteServiceErrorInfo ----------
> { "code": null, "message": "Il n'y a pas d'entité ActorPaymentMode avec id = 3a239400-420f-43ef-6724-599b2d2af2b0!", "details": null, "data": null, "validationErrors": null }
> [16:21:51 ERR] There is no such an entity. Entity type: CMIBills.Payment.ActorPaymentModes.ActorPaymentMode, id: 3a239400-420f-43ef-6724-599b2d2af2b0
> Volo.Abp.Domain.Entities.EntityNotFoundException: There is no such an entity. […]
>    at Volo.Abp.Domain.Repositories.EntityFrameworkCore.EfCoreRepository`3.GetAsync(TKey id, Boolean includeDetails, CancellationToken cancellationToken)
> […stack trace elided…]
> [16:23:33 INF] Request finished HTTP/1.1 POST http://cmibills_payment:44380/api/payment/actor-payment-modes - 404 null application/json; charset=utf-8 18.9768ms
> [root@dev-cmi-bills ilamrabet]#"

*(The request also carried a diagnosis produced in another session — its conclusions are checked against the code below and reused where they hold.)*

## Problem statement
Creating an `ActorPaymentMode` **with an `AuthRequirement` in the body** answers **404** on `POST /api/payment/actor-payment-modes`; the same body
without `authRequirement` answers 200. The override `ActorPaymentModesAppService.CreateAsync`
(`services/payment/CMIBills.Payment/Services/ActorPaymentModes/ActorPaymentModesAppService.Extended.cs:92-106`) calls the Suite-generated
`base.CreateAsync(input)`, which goes through `ActorPaymentModeManager.CreateAsync` → `InsertAsync(actorPaymentMode)` **without `autoSave`**
(`Entities/ActorPaymentModes/ActorPaymentModeManager.cs:33`). Inside the ambient unit of work the row is only *tracked as Added*; nothing has
reached the database. The override then does `_actorPaymentModeRepository.GetAsync(dto.Id)` (`:98`) — a **query**, which cannot see a pending
insert — and EF Core throws `EntityNotFoundException` on the row the same request just created; ABP maps it to 404 and rolls the unit of work
back (no orphan row — verified on `.132` by the diagnosing session: 200 without `authRequirement`, 404 with, table unchanged afterwards).

The path only exists when `input.AuthRequirement.HasValue`, i.e. exactly when the backoffice sets the **conditional-auth requirement at
creation time** — the configuration surface the `null ≡ Both` change relies on. Workaround that works today: create without `authRequirement`,
then `PUT /api/payment/actor-payment-modes/{id}` with the requirement and the `concurrencyStamp` from the create response.

Blast radius (grep 2026-09-08): the "insert without save, then re-read" shape exists **once** — this override is the only `GetAsync(dto.Id)` after a
`base.CreateAsync` in the repo. Seven Payment managers insert without `autoSave` (`ActorPaymentMethodManager:32`, `ActorPaymentModeManager:33`,
`PaymentMethodManager:44`, `PaymentModeManager:32`, `PaymentManager:41`, `ReceiptManager:40`, `RefundManager:37`) — correct on their own; only this
consumer re-reads. Present on `dev`, `release/v1.0.5` and the feature branches (the code predates all of them).

**Second finding in the same log — separate fix, configuration not code.** `CORS policy execution failed … Request origin
https://dev-cmibills-gateway.cmi.co.ma does not have permission`: Payment's `App:CorsOrigins` on dev-cmi does not list the CMI dev gateway
origin (the repo default is `http://192.168.88.132:44396` only — `appsettings.json:27`). The server still executes the request (CORS is enforced by
the browser), so the backoffice cannot *read* even a 200 from that origin. Env-override per environment (`App__CorsOrigins=<existing>,https://dev-cmibills-gateway.cmi.co.ma`
+ restart), and the other services on that box very likely have the same omission.

## Why now
- Blocks the backoffice from configuring the conditional-auth requirement on a new actor × mode — the feature the auth landing just made strict
  (`null ≡ Both` means an unconfigured pair now *requires* an operator on both services; the fix path for that is exactly this create).
- Reproduced on `.132` and seen on CMI TEST (`dev-cmi-bills`, 2026-09-08 16:21); ships in every image built from `release/v1.0.5` today.
- Evidence: the log above; `ActorPaymentModesAppService.Extended.cs:92-106`; `ActorPaymentModeManager.cs:33`.

## Known constraints
- **Environments:** fix on `dev`, prove on `.132` (Postgres), cherry-pick to `release/v1.0.5` (Oracle) — **no schema change**, no migration.
  The CORS fix is a per-environment env override (dev-cmi now; QA/PROD gateway hostnames to be listed) — any CMI action names host + container first.
- **Branch line:** a `fix/*` branch off `dev`; rides the next image set or its own — requester's call.
- **Non-negotiables:** 0 regression on Payment.Tests (+ the existing `ActorPaymentModes` characterization tests); Suite-generated base files stay
  untouched (fix in the `.Extended.cs` override / the manager); one save per create — no write-after-write.
- **Binding prior decisions:** conditional auth `null ≡ Both` (vault 2026-09-08); Payment caches the resolved requirement in Redis including
  "not configured" — the override already calls `AuthRequirementResolver.InvalidateAsync` and publishes `ActorConfigChanged` (`:104-105`); the fix
  must keep both.

## Explicitly out of scope
- Changing the other six managers' `autoSave` behaviour (they have no re-reading consumer).
- The CORS allow-lists of the other services (inventory them, fix in the same env pass, but not this code change).
- Backoffice UI changes.

## Open questions for the requester
1. **Fix shape:** (a) `InsertAsync(actorPaymentMode, autoSave: true)` in the manager — smallest diff, one extra flush for every create, including
   the ones that never re-read; (b) the override stops calling `base.CreateAsync`, builds the entity through the manager, sets
   `SetAuthRequirement` **before** the insert is saved, maps to the DTO — no re-read, one save (preferred); (c) keep the re-read but flush first
   (`UnitOfWorkManager.Current.SaveChangesAsync()`) — still two writes. Which?
2. **Rollout:** ride the auth + modeID image set (adds a Payment rebuild to a set already being deployed) or its own hotfix image on
   `release/v1.0.5` for CMI TEST first?
3. **CORS:** which gateway origins per CMI environment (TEST `https://dev-cmibills-gateway.cmi.co.ma`; QA and PROD hostnames?) — and do you want
   the origin list moved out of the baked `appsettings.json` into the deploy scripts' `-e` block so it stops drifting per environment?
