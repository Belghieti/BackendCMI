# Plan — Fatourati `modeID`: one internal vocabulary, translated only at the wire

**Spec:** [spec.md](./spec.md) · **Branch:** `feature/fatourati-modeid-boundary` off `dev` · **Target:** dev → tar → CMI TEST → QA → PROD

## Files to change — in order
| # | File(s) | Change | Proof |
|---|---|---|---|
| 1 | `services/shared/CMIBills.Shared/Payments/PaymentMethodVocabulary.cs` (new) | Internal codes (`Card="1"`, `Fatourati="2"`, `Cash="3"`, `Cheque="4"`), Fatourati wire codes (`Card="1"`, `Cash="2"`, `Cheque="4"`), aggregator codes (`TPE`, `CASH`, `EXTERNAL`, `MULTI_CANAL`), external aggregator names (`PAYMENT_CARD`, `QR_CODE_FATOURATI`). XML docs state the boundary rule. | builds |
| 2 | `services/shared/CMIBills.Shared/Payments/UnsupportedPaymentMethodException.cs` (new) | `BusinessException` with code `PAYMENT_UNSUPPORTED_PAYMENT_METHOD`, `.WithData("PaymentMethod", code)` | builds |
| 3 | `services/shared/CMIBills.Shared/Payments/PaymentMethodCodeMapper.cs` (new) | `ToFatouratiWire(internal)` (1→1, 3→2, 4→4, else throw), `FromAggregator(external)`, `ToAggregator(internal)`, `IsKnownInternal`, `EnsureKnown` | step 5 tests |
| 4 | `services/shared/CMIBills.Shared/CMIBills.Shared.csproj` | `Version`/`PackageVersion` 0.0.3 → **0.0.4** | pack OK |
| 5 | `services/shared/CMIBills.Shared.Tests/` (new xunit project) + `etc/git-hooks/test-gate.projects` | mapper matrix tests; register in the gate | `dotnet test` green |
| 6 | pack 0.0.4 → seed `~/.nuget/packages/b3g.cmibills.shared/0.0.4` (local proof, same trick as POSAuthClient 1.4.0) | consumers restore locally **before** any Nexus push | restore OK |
| 7 | `services/payment/CMIBills.Payment/CMIBills.Payment.csproj`, `services/merchantconfiguration/CMIBills.MerchantConfiguration/CMIBills.MerchantConfiguration.csproj` | `B3G.CMIBills.Shared` 0.0.3 → 0.0.4 | builds |
| 8 | `services/payment/CMIBills.Payment.Contracts/Services/Dtos/HttpCommunications/Fatourati/FatouratiDtos.cs` (`FatouratiBaseRequest`, inherited by the three requests) | add `public string InternalPaymentMethod { get; set; }` (doc: key selection only, never on the wire); document `ModeID` as the wire code | builds |
| 9 | `services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/FatouratiRequestMapper.cs` (`:77,131,169,351`) | `ModeID = PaymentMethodCodeMapper.ToFatouratiWire(x)`, `InternalPaymentMethod = x` | Payment.Tests |
| 10 | `services/payment/CMIBills.Payment/Services/Payments/PaymentsAppService.Extended.cs` `:1510`, `:2329` (line numbers of `dev`, 2026-09-08) | **delete** `request.ModeID = methodCode;` | lifecycle test |
| 11 | `services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/FatouratiMacHelper.cs` (`:31`, `:59`, `:89`) | `ResolveAsync(req.AquereurID, req.TypeCanal, req.InternalPaymentMethod)`; hash (`:48,77,107`) unchanged | triplet test |
| 12 | `PaymentsAppService.Extended.cs` `:1062-1063`, `:2213-2214`, `:2074`; `FatouratiRequestMapper.cs:555` | use shared `FromAggregator` / `ToAggregator`; last-bill returns the internal code | Payment.Tests |
| 13 | `services/payment/CMIBills.Payment/Helpers/PaymentMethodMapper.cs` + `PaymentConsts.{Fatourati*,External*}` | **deleted outright** (5 production call sites and 1 test moved to the shared mapper — a forwarder would have kept a second name for one rule); `PaymentMethodCodes` gains `Pattern` and the ADR-002 doc | builds |
| 14 | `services/payment/CMIBills.Payment.Contracts/PaymentErrorCodes.cs` + `PaymentErrorHttpStatusCodes.cs`; `…/Controllers/ExtractiveBillFlowController.cs` whitelist | `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` → 400, reaches the client with its code | status-map test |
| 15 | Payment.Contracts DTOs `GetFatouratiImpayesRequest`, `CreatePaymentRequest`, `DeclarePaymentRequest` | fix `PaymentMode` doc to internal codes; `[RegularExpression("^[1-4]$")]` | validation test |
| 16 | MC.Contracts `Services/Fatourati/Dtos/FatouratiBaseRequest.cs` (inherited by billers/bills/forms) + `Consts/FatouratiConsts.cs` | add `InternalPaymentMethod`; add `PaymentMethodCodePattern` (Contracts cannot reference Shared — drift test in MenuTests) | builds |
| 17 | MC `HttpCommunications/Fatourati/Helpers/FatouratiRequestMapper.cs` (`:16,31,47`) | `ModeID = ToFatouratiWire(input.PaymentMode)`, `InternalPaymentMethod = input.PaymentMode` | MenuTests |
| 18 | MC `HttpCommunications/Fatourati/Helpers/FatouratiMacHelper.cs` (`:30`, `:48`, `:67`) | resolve with `InternalPaymentMethod`; hash (`:38,56,77`) unchanged | MenuTests |
| 19 | MC `Services/Authorization/MerchantConfigurationHttpStatusCodes.cs`; MC.Contracts `GetBillers/Bills/…Request.PaymentMode` | code → 400; `[RegularExpression("^[1-4]$")]` + doc | MenuTests |
| 20 | `Documentation/docs/architecture/adrs/002-payment-method-vocabulary.md` (new, first real ADR since `001`) + `AGENTS.md` §6/§8 pointer | record the decision and the boundary rule | review |
| 21 | `tests/postman/build-fatourati-modeid-parity.py` → `fatourati-modeid-parity.postman_collection.json` | REQ-06 collection (spec test strategy) | newman on `.132` |

Shared package touched → step 4 bump · step 6 local seed · **Nexus `publish.ps1` only on go-ahead** (human gate) · both consumers bumped (step 7).

## Tests that must pass
- [ ] `dotnet test services/shared/CMIBills.Shared.Tests` (new)
- [ ] `dotnet test services/payment/CMIBills.Payment.Tests` (612 + new)
- [ ] `dotnet test services/merchantconfiguration/CMIBills.MerchantConfiguration.MenuTests` (277 + new)
- [ ] `dotnet test services/posauthclient/POSAuthClient.Tests`, `services/posauthentication/CMIBills.POSAuthentication.Tests` (regression guard)
- [ ] Postman `fatourati-modeid-parity` green against `.132`; `<modeID>` grep shows one value per method on both services' logs
- [ ] Manual: one cash + one card payment end-to-end on SoftPOS `18000003` on `.132`

## Data / env steps (order matters)
1. `.132` (verified against the DB on 2026-09-08): the SoftPOS test PDV `1800000003` is owned by operator **`789`** (DGSN 789), which has
   only `789/9/1`; `987` has `1` and `3`. Clone `789/9/1 → 789/9/3, 789/9/4` and `987/9/1 → 987/9/4` (same secret — the AES protector is
   not per-row; recipe of the 2026-09-07 `987/9/3` clone). Preview/apply script: session scratchpad `clone_fatourati_key.py` (preview by
   default, `--apply` to write). There is no wire-convention row to retire on `.132`.
   **Applied 2026-09-08 17:00 (requester "go"):** rows now `789/9/{1,3,4}`, `987/9/{1,3,4}`, all active, same secret per aquereur.
2. Deploy the new Payment + MC images on `.132` (`deploy.ps1`), run the collection, smoke.
3. CMI TEST: key owner creates `1/3/4` rows per aquereur (internal codes); promote the **same** tar; run the collection with the TEST env; smoke.
4. QA → PROD: same order, same tar, rows first.

## Rollback procedure
- **Code:** redeploy the previous Payment / MC image (tag from `deploy/build-manifest.json` on the release branch for CMI; `:latest` predecessor kept locally on `.132`). Command per env: `docker pull <registry>/cmibills.<svc>:<prev>` → `deploy.ps1`-style restart. No schema to revert.
- **Data:** nothing to revert — new rows are additive; old `987/9/2`-style rows can stay.
- **Cache:** none required (new triplets = new keys).
- **Decision:** requester; trigger = any `PAYMENT_FATOURATI_ERROR` (MAC) on card, which must never change.

## Human gates in this plan
- [ ] spec signed off (requester + TPE team for last-bill + CMI key owner) before step 1
- [ ] go-ahead before Nexus `publish.ps1` of `B3G.CMIBills.Shared 0.0.4` (irreversible)
- [ ] go-ahead before any run against CMI TEST / QA / PROD (name host + container)
- [ ] go-ahead before `git push`

## Execution notes (2026-09-08, branch `feature/fatourati-modeid-boundary` off `dev` @ 1c40698)
- **Step 0 (unplanned):** `dev` does not restore on a clean machine — `B3G.CMIBills.POSAuthClient 1.3.3` (referenced by Payment and MC on `dev`)
  declares a dependency on `POSAuthClient.Contracts 1.3.3`, which exists on no feed (the Contracts csproj is 1.3.2; Nexus has ≤ 1.3.2).
  Fixed here the same way the auth branch fixes it: both csproj → `POSAuthClient 1.4.0` (depends on Contracts 1.3.2). Identical line
  change on both branches → merges clean. **Open defect on `dev` until one of them lands.**
- Step 5: `etc/git-hooks/test-gate.projects` lives on `chore/sdlc-scaffold`, not here → the Shared.Tests line is added on that branch
  (see follow-ups). Step 6: `B3G.CMIBills.Shared 0.0.4` packed and seeded into the global NuGet cache + `C:\LocalNuGet` (local proof only;
  the folder feed alone was not consulted by restore, the cache seed is what resolves). Nexus publish untouched.
- Data step 1 executed on `.132` after the requester's go (see the data section); CMI environments untouched.
- **Merged to `dev` (2026-09-08 20:1x, requester "go for all 4"):** `chore/sdlc-scaffold` → `feature/conditional-auth-null-both` →
  `feature/fatourati-modeid-boundary` (+ its collection fix), all `--no-ff`. One conflict, Payment/MC csproj `Shared 0.0.3 vs 0.0.4`, resolved
  to 0.0.4. Suites on the **merged** tree: Shared 49 · POSAuthClient 37 · Payment 643 · MenuTests 291 · POSAuthentication 504 — all Passed.
  `dev` is 14 commits ahead of `origin/dev`, **not pushed**. Nexus publish of `B3G.CMIBills.Shared 0.0.4` / `POSAuthClient 1.4.0`: the
  `publish.ps1` run was blocked by the assistant's permission classifier (script carries the Nexus API key) — to be run by the requester;
  the `.132` images build from the local publish output and do not need Nexus.
- **Collection run on `.132`:** the SoftPOS test PDV `1800000003` had `AuthRequirement = NULL` on EXTRACTIVE (≡ Both → operator required); for
  the run its EXTRACTIVE row (`ActorPaymentModes` id `3a1ea0df-d4ae-2df9-bbb4-841bc3211500`) was set to `0` (terminal only) and is restored to
  NULL afterwards — no operator token exists in the env file.
- **Deployed to `.132` 2026-09-08 20:24–20:29** (host 192.168.88.132, context `cmibills-tcp`): `cmibills_payment` → image
  `192.168.88.132:5001/cmibills.payment:modeid-20260908-2024` (previous tagged `pre-modeid-20260908-2024`), `cmibills_merchantconfiguration` →
  `…:modeid-20260908-2028` (previous `pre-modeid-20260908-2028`); each container re-created with its previous env carried over (deploy.ps1 would
  have dropped Payment's `AuthServer__*`). Rollback = `docker run` the `pre-*` tag with the same env.
- **Collection run 20:29 (`tests/postman/fatourati-modeid-parity`, newman):** 17 requests · 47 assertions · **0 failed**. Wire evidence from the
  container logs: Payment `<modeID>` `1` ×1, `2` ×1, `4` ×1; MC `1` ×2, `2` ×2, `4` ×2 (billers + bills); `FATOURATI_SYSTEM_KEY_NOT_FOUND` 0 on both;
  QR → 400 `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` on impayés / billers / bills / forms; `9` → 400 validation on all three. Card / cash / cheque
  impayés answered 400 from **downstream** (Fatourati test data), not from the boundary — exactly the case the collection documents. The
  test PDV's EXTRACTIVE row was restored to `AuthRequirement = NULL` after the run.
- Steps 8/16: `InternalPaymentMethod` sits on each service's `FatouratiBaseRequest` (one property per service, inherited by the three
  requests) rather than on six DTOs. Step 13: mapper deleted, not forwarded. Step 20: the `AGENTS.md` pointer goes on the scaffold branch.
- Behaviour notes for review: (a) a QR (2) payment reaching SOAP `SetConfirmation` / `SetAnnulation` now fails with
  `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` before any key lookup — it used to go out as an empty `<modeID>` and fail on a `(op, 9, "")`
  key lookup, so this is a clearer failure on an already-failing path, not a new refusal; (b) MC billers with no `PaymentMode`
  (optional in the contract) now answers 400 with the code instead of a `(op, 9, null)` key-not-found.
- Tests added beyond the plan: last-bill read path (`LastBillPaymentMethodVocabularyTests`, the endpoint had none), Payment.Contracts ↔ Shared
  drift tests, MAC "hash covers the wire code, not the key field" on both services. The flow harness's confirmation leg was **not** extended
  (its capturing client refuses confirmation by design); the details→confirmation same-triplet proof is at mapper + real MAC helper level
  (`FatouratiMacAquereurIdCharacterizationTests`) and at executor level (`PaymentConfirmationFlowTests`).

## Follow-ups (separate tickets)
- On `chore/sdlc-scaffold`: add `services/shared/CMIBills.Shared.Tests/CMIBills.Shared.Tests.csproj` to `etc/git-hooks/test-gate.projects`;
  add the ADR-002 pointer to `AGENTS.md` §6/§8.
- `dev` restore defect (POSAuthClient 1.3.3 → Contracts 1.3.3 missing) — closed by merging either branch; worth a note in AGENTS.md §"never do".
- MC `AquereurID` derived from the terminal's PDV (S1.2 parity) — requester decision Q5.
- Backoffice `FatouratiSystemKey.ModeID` as a validated internal-code set (UI in `apps/web`, currently unbuildable).
- Aggregator `CHEQUE → EXTERNAL` mapping review (spec concern 3).
- Nearest-wins resolution implemented twice (SQL view vs C# resolver).
