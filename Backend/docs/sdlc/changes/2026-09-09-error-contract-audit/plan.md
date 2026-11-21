# Plan — Every refusal carries a code the caller can act on

**Spec:** [spec.md](./spec.md) · **Branch:** `feature/error-contract-audit` off `dev` ·
**Target:** dev → (cherry-pick, no migration) → `release/v1.0.5`

**Status 2026-09-11 — approved, committed, MerchantConfiguration deployed and PROVEN ON THE WIRE.**

The requester approved both behaviour changes (the 37 gRPC statuses and the three new HTTP statuses).
Committed as `a035d8a`, not pushed. MerchantConfiguration rebuilt and restarted on `.132`, clean
start, and the direct gRPC probe that originally reproduced the defect now passes:

| Call | Before | After |
|---|---|---|
| `GetOperatorByActorId` (Swagger GUID) | `INTERNAL`, `{"Code":null,…}`, no trailers | `NOT_FOUND` + `MerchantConfiguration:Operator:NotFound` |
| `GetOperatorByActorId("not-a-guid")` | `INTERNAL`, same | `INVALID_ARGUMENT` + `MerchantConfiguration:Request:MalformedIdentifier` |
| `GetOperatorByCode("ZZ-NOPE")` | — | `NOT_FOUND` + `MerchantConfiguration:Operator:NotFound` |
| a real operator | OK | OK, unchanged |

**The trailer has now crossed a real HTTP/2 wire between two processes.** That was the one gap this
plan recorded as unproven, and it is closed for the server side.

Still to do in this group: deploy Payment (the translator side), run the Postman collection, then
steps 8-13.

---

**Superseded status, 2026-09-10.** Steps 1-7 are written and unit-proven; steps 8-13 are not started. Nothing is
committed and nothing is deployed. The defect was reproduced on a live environment; the **fix** has not
yet been observed on one. The line between proven and not is marked exactly below.

| | |
|---|---|
| Branch | `feature/error-contract-audit` off `dev`, **23 files uncommitted** |
| Suites | 1494 green (319 + 665 + 510), both-ways proof done |
| Deployed | **nothing.** MerchantConfiguration published and imaged; the registry push was cut off |
| Live baseline | defect reproduced over real gRPC on `.132` — see [audit.md §L1](./audit.md) |
| Blocker | the `192.168.88.x` subnet and the CMI Oracle host are unreachable from the workstation (VPN down, not a box fault) |
| New since the spec | three findings this change does **not** fix — audit.md §L2, §L3, §L4 |


## Files changed — in order

| # | File(s) | Change | Proof | State |
|---|---|---|---|---|
| 1 | `{payment,merchantconfiguration,posauthentication,notification}/…/Grpc/Interceptors/GrpcErrorTrailers.cs` | New, one copy per service (ETO convention). Two wire keys + read/write helpers | builds in all 4; drift tests pin the literals | **done** |
| 2 | Same four services' `Grpc/Interceptors/GrpcExceptionHandlerInterceptor.cs` | `catch (RpcException) { throw; }` ahead of the existing catch; business code onto trailers | 4 of 6 interceptor tests fail without it | **done** |
| 3 | `merchantconfiguration/…/Services/Operators/OperatorsAppService.Extended.cs` + `…Contracts/Services/Operators/IOperatorsAppService.Extended.cs` | Three operator lookups return `null` instead of mapping `null`; interface nullable | MenuTests 319 green; makes the handlers' `NotFound` branches reachable | **done** |
| 4 | `merchantconfiguration/…Contracts/MerchantConfigurationDomainErrorCodes.cs` | +11 codes | compiles; used by step 5 | **done** |
| 5 | `merchantconfiguration/…/Grpc/OutBound/Services/MerchantConfigGrpcService.cs` | `NotFound` / `Invalid` / `Internal` helpers; **all 24** raw `RpcException` throws converted. `grep -c 'throw new RpcException'` = **0**. One of them was putting `ex.Message` on the wire (F-19) | build clean; MenuTests 319 green | **done** |
| 6 | `payment/…Contracts/PaymentErrorCodes.cs` (+3), `PaymentErrorHttpStatusCodes.cs` (+3 → 400 / 503 / 500) | The directory-failure vocabulary, each mapped so none falls to the default 403 | 2 of 7 translation tests fail without the map entries | **done** |
| 7 | `payment/…/Grpc/Interceptors/GrpcErrorTranslator.cs` (new) + `payment/…/Grpc/InBound/Services/MerchantConfigService.cs` | All 9 client methods translate `RpcException` into a Payment code instead of `throw;` | Payment.Tests 665 green | **done** |
| — | — | — **everything below this line is NOT done** — | — | — |
| 8 | `merchantconfiguration` — the 41 non-gRPC throw sites in [audit.md](./audit.md) §1 | Assign codes; map each status | one test per code, plus the step-11 guard | **not started** |
| 9 | `posauthentication` — the 21 sites, and a `POSAuthErrorHttpStatusCodes` map (the service has none, so every code answers 403 today, including the TPE auth refusals) | Codes + a status map wired into the module | as above | **not started** |
| 10 | The 7 `"Invalid download token: " + token` sites | The rejected token stops being the error code and stops being echoed | a test asserting the token is absent from the response | **not started** |
| 11 | A guard test per service | Fails when any declared error code has no entry in that service's HTTP status map | the test itself | **not started** |
| 12 | The three localization resources (`Localization/*/en.json`, `fr.json`, `ar.json`) | An entry per error code, keyed BY THE CODE — without one, ABP sends the generic message and the `message:` argument at every throw site is dead text. 155 of 156 codes have none. Requires moving interpolated values out of messages into `Data` | a test asserting every declared code has an `en.json` entry | **not started — found by live testing, see audit.md §L2** |
| 13 | `B3G.CMIBills.Shared 0.0.5` | Move `GrpcErrorTrailers` + the interceptor in; delete the four copies; bump all four consumers (two jump 0.0.1 → 0.0.5) | consumer rebuilds + all suites | **not started — after TEST proves steps 1-7** |

Shared packages touched: **none** in steps 1-7, deliberately. Step 13 is the one that needs a version bump,
`publish.ps1`, a Nexus push (go-ahead required) and a `PackageReference` bump in four consumers.

## Tests

- [x] `dotnet test services/merchantconfiguration/CMIBills.MerchantConfiguration.MenuTests` — `Passed! - Failed: 0, Passed: 319`
- [x] `dotnet test services/payment/CMIBills.Payment.Tests` — `Passed! - Failed: 0, Passed: 665`
- [x] `dotnet test services/posauthentication/CMIBills.POSAuthentication.Tests` — `Passed! - Failed: 0, Passed: 510`
- [x] New: `MenuTests/Grpc/GrpcExceptionHandlerInterceptorTests` (6) · `GrpcErrorTrailerDriftTests` (6 × 3 services) · `Payment.Tests/Services/Grpc/GrpcErrorTranslationTests` (7)
- [x] **Both-ways proof.** Interceptor edits reverted → `Failed: 4, Passed: 2`. Status-map entries removed → `Failed: 2, Passed: 5`. Restored, green again.
- [x] **Postman: run against `.132` on 2026-09-11 after the deploy.** 9 requests, 40 assertions,
      **2 failures, both known open findings this change deliberately does not fix**: a validation 400
      carries `code: null` (audit §L4) and a 401's message is the generic string because the code has
      no localization entry (audit §L2, step 12). Zero regressions. R2 and R3 — no stringified
      `RpcException`, no doubly-encoded envelope — passed on **every** response, which is the guard
      that matters for this change.
      Two requests in the collection were corrected the same day: the extractive billers and bills
      routes proxy Fatourati and do not filter by code, so they cannot produce a "row does not exist"
      refusal and the original premise was wrong. `tests/postman/cmibills-error-contract.postman_collection.json` (built, 5 folders, 9 requests, 4 assertions on every response) against `.132`. **This is the only thing that proves the trailer survives a real hop** — every test above drives the interceptor and translator in-process.
- [ ] Manual smoke: `POST /api/payment/initiate` on `.132` against a terminal whose PDV has a dangling `ParentActorId` → expect 400 `PAYMENT_PDV_OWNER_NOT_RESOLVED`.

## Data / env steps

1. Deploy Payment + MerchantConfiguration + POSAuthentication + Notification to `.132` as one image set.
   Order does not matter: the trailer is additive in both directions, so a new client reads nothing from an
   old server and an old client ignores a trailer it does not know.
2. Run the Postman collection. Folder 3 needs `{{danglingParentTerminalCode}}`; with it unset that case
   reports NOTE and skips rather than passing by accident.
3. To exercise folder 3 on `.132`, point one test PDV's `ParentActorId` at a GUID no actor answers to —
   **on `.132` only, and put it back**. Do not do this on a CMI environment.
4. No migration, no data script, no cache to clear.

## Rollback

- **Code:** redeploy the previous image tag for the four services. Ledger: `deploy/build-manifest.json` on
  `release/v1.0.5`. There is nothing else to undo — no schema, no data, no cached shape.
- **Partial rollback is safe.** Rolling back only MerchantConfiguration leaves Payment translating an
  `RpcException` that once again carries no trailer; `GrpcErrorTrailers.ReadCode` returns null for that and
  the translator falls back to the status. Tested: `A_peer_that_predates_the_trailer_still_translates`.
- **Signal to roll back:** any client reporting a status it did not see before on a path that used to
  succeed. A refusal that changed status is expected and is the change working.
- **Who decides:** the requester.

## Human gates

- [ ] Spec signed off — specifically the **37 gRPC statuses** that stop being `Internal`, and the three new
      HTTP statuses (400 / 503 / 500). Both are behaviour changes on live paths.
- [ ] Go-ahead before `git push`, before any Nexus push (step 12), before any release-branch change.
- [ ] Go-ahead before running anything against CMI TEST / QA / PROD, naming host and container.
- [ ] Steps 8-13 scheduled. Step 9 in particular is user-visible: a TPE cannot currently tell "your signature
      is wrong" from "your challenge expired" — both are prose-as-code and both answer 403.
