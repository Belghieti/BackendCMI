# Intent — Fatourati `modeID`: one internal vocabulary, translated only at the wire

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-08 |
| **Change folder** | `docs/sdlc/changes/2026-09-08-fatourati-modeid-boundary/` |

## Raw request (unedited)
> i guess i found sommething man before we send to fatourati we do the mapp man in all the code this for the mode id man but the system key stored with the origin we need to ahndel this correttly deeep think amn see all the flows and how we derive it man see full flux

> all thing ok just the wiring to fatourati need the mapping after we send it to the fatourati man soap isnt that the case man see all in detilaes and plan the change man for the key store for me its ok man system key to kepp the our internal man the thing is that the mapping need soulement on the fatourati request and response mapping that it and there is alos in the last bill and in the initiate there is also and extern intern man see alll the others flows that i could issing that i didnt see man and plan the modif man report also the test to the changes on the conditional a changes man what the situatoion now align man

> […] start the modeid pr in a separet branch goal man i neeed 0 regression ina all the aspects this need to be clear man handel this correctly man its critical that the test go as weeel as possible man also note clean code best practices and documentations

## Problem statement
The payment-method code that selects the Fatourati MAC secret and goes on the SOAP wire as `modeID` is produced under **three different conventions** in the same request path:
- Payment's request mappers **translate** the internal method code to Fatourati's code (`PaymentMethodMapper.ToFatouratiPaymentMethod`: cash `3→2`, card `1→1`, cheque `4→4`, **Fatourati/QR `2→""`**, unknown `→""`) — `FatouratiRequestMapper.cs:77,131,169,351`;
- the **push flow overrides that with the raw internal code** right after mapping — `PaymentsAppService.Extended.cs:1510` and `:2329` (`request.ModeID = methodCode;`; line numbers as of `dev` on 2026-09-08);
- **MerchantConfiguration forwards the raw internal code** with no mapping at all — MC `FatouratiRequestMapper.cs:16,31,47`.

Every MAC helper (Payment ×3, MC ×3) selects the secret with `request.ModeID` **as last assigned**, so the *same* TPE request looks up different `FatouratiSystemKeys` rows depending on the flow, and one cash payment sends `GetImpayes` as `modeID=3` (key `op/9/3`) then its own `SetConfirmation` as `modeID=2` (key `op/9/2`). Card is `1` under both conventions — the only reason TEST never showed it. Observable as `FATOURATI_SYSTEM_KEY_NOT_FOUND (987/9/X)` or a Fatourati MAC refusal (`PAYMENT_FATOURATI_ERROR`) for any non-card method; the `987/9/3` key row added on `.132` on 2026-09-07 only patches the raw-convention flows. Full trace: [Fatourati Field Trace](https://claude.ai/code/artifact/1e1009e6-d907-4aa5-9af1-4ed37b12efa9) §00–§00c.

## Why now
- Cash / cheque / QR test campaigns on CMI TEST (`dev-cmi`) cannot pass while the key row a flow needs depends on which code path ran; the workaround (adding key rows for both conventions) hides the defect and will be reproduced on QA/PROD.
- The same class of bug ("two hand-written copies of one rule drift") was just closed for conditional auth (`null ≡ Both`, shared `AuthRequirementEvaluator`); doing the same for `modeID` now, on a separate branch, keeps both fixes reviewable and the deploy sequence explicit.
- Related evidence: `etc/docker/set-auth-requirement.sh`, memory/vault entries of 2026-09-07/08, `Documentation/docs/operations/CMIBills-v1.0.5-TEST-Incident-and-Prevention.md` (same TEST env).

## Known constraints
- **Environments:** implement + prove on our dev `.132` (Postgres). Promote as the same image tar to CMI TEST (Oracle) → QA → PROD. **No schema change is expected** → no migration on either provider (to be confirmed in the spec).
- **Decided by the requester (binding):** the **internal method code** (`PaymentMethodCodes`: 1 card · 2 Fatourati/QR · 3 cash · 4 cheque) is canonical everywhere — DB, TPE contract, **and `FatouratiSystemKeys.ModeID`**. Translation happens **only** at the Fatourati SOAP boundary (request out; responses carry no mode — verified) and at the aggregator boundary (initiate / last token in, declarative token out).
- Consequence to design for: the MAC helpers must **select the key with the internal code while hashing the wire value** — today one field (`request.ModeID`) does both.
- One shared mapper for Payment **and** MC → lives in `B3G.CMIBills.Shared` (both reference it) → version bump `0.0.3 → 0.0.4`, `publish.ps1` to Nexus (human gate), `PackageReference` bump in both.
- Separate branch `feature/fatourati-modeid-boundary` cut from `dev`, **after** the conditional-auth branch lands; PR to `dev`; `release/v1.0.5` untouched until told.
- 0 regression = all touched-service unit suites green (Payment, MC MenuTests, Shared tests if any) + Postman collection (REQ-06) covering cash/card/cheque on impayés **and** MC billers/bills hitting the **same** key row + push-lifecycle same-`modeID` assertion + manual cash transaction on a TPE/SoftPOS on `.132`.
- Clean code: no `""` fallbacks — unknown method → explicit `PAYMENT_UNSUPPORTED_PAYMENT_METHOD`; XML docs on the shared mapper; ADR note for the vocabulary decision (there is no ADR file for the cited `ADR-006` — create the first real ADR under `Documentation/docs/architecture/adrs/`).
- Prior binding decisions that apply: conditional-auth `null ≡ Both` (vault, 2026-09-08); "never touch release/v1.0.4"; commit/push only on request.

## Explicitly out of scope
- Backoffice UI for `FatouratiSystemKey.ModeID` validation (touches `apps/web`, which has pre-existing build errors) — follow-up.
- MC `AquereurID` taken raw from the query string (S1.2 parity) — adjacent security ticket, unless the requester pulls it in (Q5).
- Re-unifying the nearest-wins *resolution* (SQL view vs C# resolver) — separate topic.
- Any change to how Fatourati itself keys secrets — on TEST the same secret serves all `modeID`s; on QA/PROD that is CMI's data (Q4).

## Answered by the requester (2026-09-08) — binding for the spec
| # | Question | Decision |
|---|---|---|
| 1 | What does the TPE send in `paymentMode`? | **Internal codes** (1 card · 2 QR · 3 cash · 4 cheque) on impayés and on MC billers/bills. The impayés DTO comment ("1=Carte, 2=Cash, 3=Portefeuille") is wrong and gets fixed. |
| 2 | QR / Fatourati method `2` on extractive impayés | **Refuse** with `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` — the push flow already skips Fatourati for method 2; an impayés call with 2 is a contract error. Fail loud. |
| 3 | Last-bill → TPE returns external codes (`:1966`) | **Switch to internal codes.** TPE app impact to be confirmed with the TPE team before deploy (spec open concern). |
| 5 | MC `AquereurID` raw from the query string (S1.2 parity) | **Separate ticket** — recorded in the plan's follow-ups. |
| 6 | Unknown / unsupported code behaviour | **Fail loud** — `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` (HTTP 400), never a silent default to card and never `""` on the wire. |
| 7 | Rollout | **One image set** — POSAuthClient 1.4.0 + Shared 0.0.4 + Payment + MC deploy together; `feature/conditional-auth-null-both` merges to `dev` first, this branch on top. |
| 8 | "0 regression" evidence | Every suite's `Passed!` line pasted (Shared.Tests, Payment.Tests, MC MenuTests, POSAuthClient.Tests, POSAuthentication.Tests) **+** Postman `fatourati-modeid-parity` green on `.132` **+** `<modeID>` grep on the Payment and MC logs showing one value per method. |

## Still open (answer in prose, or in the spec review)
4. **Key rows on CMI TEST / QA / PROD:** who creates the internal-code rows (`1`, `3`, `4`) per aquereur, and does Fatourati hold the same secret for all `modeID`s there as on TEST? — owner: CMI key owner (spec concern 2, plan data step 3).
