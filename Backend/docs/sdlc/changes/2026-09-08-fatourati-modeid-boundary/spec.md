# Spec — Fatourati `modeID`: one internal vocabulary, translated only at the wire

**Intent:** [intent.md](./intent.md) · **Status:** in review

## Approach — and why over the obvious alternative
**Canonical value = the internal method code** (`1` card · `2` Fatourati/QR · `3` cash · `4` cheque) everywhere inside the
platform: `Payment.PaymentMethod`, `ActorPaymentMethods.Code`, TPE request/response DTOs, **and `FatouratiSystemKeys.ModeID`**.
Translation happens in exactly two places, through **one shared mapper** in `B3G.CMIBills.Shared`:
1. **Fatourati SOAP boundary (Payment ×3 requests, MC ×3 requests):** the request builder sets `ModeID = ToFatouratiWire(internal)` for the
   envelope **and** a new `InternalPaymentMethod = internal` used only to select the MAC secret. The MAC helpers hash `ModeID` (what Fatourati
   sees) and resolve the key with `InternalPaymentMethod` (what the backoffice stored). Responses carry no mode — nothing to map back (verified).
2. **Aggregator boundary (Payment):** `FromAggregator` on initiate (`PaymentsAppService.Extended.cs:1062-1063`) and last-token (`:2213-2214`),
   `ToAggregator` on the declarative token request (`FatouratiRequestMapper.cs:555`). The **last-bill response to the TPE (`:2074`) switches to
   internal codes** (requester decision Q3). Line numbers are those of `dev` on 2026-09-08 (the branch base).

Unknown / unsupported codes **throw** `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` (mapped to HTTP 400 in both services) — never `""`.
QR/Fatourati (`2`) on extractive impayés is unsupported by decision (Q2): the push flow never calls Fatourati for method 2.

**Why not the obvious fix** (delete the two raw overrides, make MC map, leave `request.ModeID` doing both jobs)? Because the requester chose
*internal codes in the key table*. With one field, the key lookup would then have to use the *wire* value — i.e. key rows keyed by Fatourati
codes — the opposite of the decision, and it would keep the field's meaning ambiguous, which is how three conventions arose. Separating
"what we hash" from "what we look up" makes the rule mechanical and testable: the MAC helper cannot select a key by the wrong vocabulary.
A second-obvious alternative — copy Payment's mapper into MC — creates the third hand-written copy of a rule; the conditional-auth
divergence closed last week was exactly that pattern.

## Interfaces / contracts affected
| Contract | Kind | Change | Compatible? |
|---|---|---|---|
| `B3G.CMIBills.Shared` | NuGet package | **0.0.3 → 0.0.4**: new `CMIBills.Shared.Payments.{PaymentMethodVocabulary, PaymentMethodCodeMapper, UnsupportedPaymentMethodException}` | additive |
| Payment `FatouratiBaseRequest` (→ `GetImpayesRequest`, `SetConfirmationRequest`, `SetAnnulationRequest`) | internal request model (the SOAP envelope is a hand-built template reading `ModeID` explicitly — `FatouratiEnvelopeBuilder` — so a new property can never leak onto the wire) | add `InternalPaymentMethod` (string) | additive, internal |
| MC.Contracts `FatouratiBaseRequest` (→ `GetBillersRequest`, `GetBillsRequest`, `GetFormsRequest`) | internal request model (same hand-built envelope) | add `InternalPaymentMethod` | additive, internal |
| `PaymentMethodCodes.Pattern` (Payment.Contracts), `FatouratiConsts.PaymentMethodCodePattern` (MC.Contracts), `PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD` | literals repeated because neither Contracts project references the shared package | drift tests pin each to the shared vocabulary | additive |
| Payment `IFatouratiMacHelper` ×3, MC `IFatouratiMacHelper` ×3 | behaviour | key = `(AquereurID, TypeCanal, InternalPaymentMethod)`; hash unchanged (still `ModeID`) | **behavioural** — see data |
| Fatourati wire `<modeID>` | SOAP | push flows: `3→2` (cash), `4→4`; MC catalogue: raw internal → Fatourati code | **behavioural for cash/cheque**; card unchanged (`1`) |
| `GetFatouratiImpayesRequest.PaymentMode`, `CreatePaymentRequest.PaymentMode`, `DeclarePaymentRequest.PaymentMode`, MC `GetBillers/Bills/…Request.PaymentMode` | TPE REST contract | doc fixed to internal codes; `[RegularExpression("^[1-4]$")]` | **stricter validation** (was free text) |
| `LastBillResponseDto.PaymentMethod` | **aggregator** REST contract (`POST /api/payment/last-bill`, `[Authorize("CmiPayment")]` — *not* `[POSAuthorize]`) | external (`PAYMENT_CARD`…) for card/QR, raw digit for cash/cheque → **internal** code for all four | documented as an untyped `string, optionnel` (`PaymentEndpoints.md:204`); confirm with the **aggregator** integration, not the TPE team (concern 1, corrected 2026-09-09) |
| `PaymentMethodMapper` (Payment) + `PaymentConsts.{FatouratiPaymentBy*Method, External*}` | code | **deleted** — 5 production call sites and 1 test move to the shared mapper; the `FatouratiPaymentByFatouratiMethod = "1"` constant (never wired, wrong) goes with it | internal |
| `PaymentErrorCodes` (+ HTTP map), `MerchantConfigurationHttpStatusCodes` | code | `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` → 400 | additive |

**Blast radius.** `graphify affected` returned no nodes for these symbols (the graph does not index them), so the radius is the exhaustive grep
inventory (re-verified against `dev` on 2026-09-08): every `ModeID =` assignment (Payment `FatouratiRequestMapper.cs:77,131,169,351`;
`PaymentsAppService.Extended.cs:1510,2329`; MC `FatouratiRequestMapper.cs:16,31,47`), every key lookup (Payment `FatouratiMacHelper.cs:31,59,89`,
MC `FatouratiMacHelper.cs:30,48,67` — all pass `request.ModeID`; the hash lines `sb.Append(request.ModeID)` stay), every use of
`PaymentMethodMapper.*` (`PaymentsAppService.Extended.cs:1062-1063, 2074, 2213-2214`; `FatouratiRequestMapper.cs:555`), and the DTO docs above.
No other service builds Fatourati requests (grep across `services/`).

## Data & environments
- **Schema:** none. No migration on Postgres or Oracle.
- **Key rows (`FatouratiSystemKeys`, internal codes):** per aquereur in use — `1` card, `3` cash, `4` cheque (`2` not needed: refused).
  `.132` (DB preview 2026-09-08): rows are `789/9/1`, `987/9/1`, `987/9/3`; the SoftPOS test PDV `1800000003` belongs to operator **`789`**
  → add `789/9/3`, `789/9/4` and `987/9/4` (same secret, clone recipe of 2026-09-07). CMI TEST/QA/PROD: rows to be created by the key owner
  (concern 2). Until this ships, a running build may still need wire-convention rows (e.g. `x/9/2`) for mapped flows — do **not** delete
  rows before the deploy.
- **Caches:** `FatouratiSecretKey` (Redis, per triplet, `CMIBills:c:FatouratiSecretKey,k:{aq}|{canal}|{mode}`) — new triplets are new keys; stale
  old ones expire (no clear needed). Nothing else cached on this path.
- **Config:** none.

## Open concerns (things we are unsure about)
1. ~~**TPE app and last-bill codes**~~ — **answered 2026-09-09, and the premise was wrong.** `LastBillResponseDto` is returned by `POST /api/payment/last-bill`, which carries `[Authorize("CmiPayment")]` — the **aggregator's** server-to-server scope, the same one as `/initiate`, `/cancel` and `/notify-status` — not `[POSAuthorize]`. Its only written contract is the aggregator integration guide (`services/payment/CMIBills.Payment/PaymentEndpoints.md:1-5, 141-155, 204`), which describes `paymentMethod` as `string` / *optionnel* and promises no vocabulary. The **TPE's** last bill is `GET /api/payment/last-bill-fatourati` → `PaymentHistoryDto`, which maps the entity column verbatim and has always returned the internal code (`PaymentApplicationAutoMapperProfile.cs:149-150`). `SoftPOS-Integration-Guide-v1.0.4.md` never mentions last-bill or `paymentMethod` at all. So the change makes the two endpoints agree rather than breaking a documented TPE promise; what remains is a courtesy check with the **aggregator** integration. Residual risk: low. Owner: requester (aggregator counterpart).
2. **Key rows on CMI environments** — who creates internal-code rows `1/3/4` per aquereur on TEST/QA/PROD and whether Fatourati holds one secret for all `modeID`s there (true on TEST). Resolve: CMI key owner; the data step is in the plan as a human gate.
3. **Aggregator mapping correctness** — `ToAggregatorPaymentMethod` maps `CHEQUE → EXTERNAL` and `FATOURATI → EXTERNAL` (`PaymentMethodMapper.cs:120-129`). We move it into the shared mapper **unchanged**; whether CHEQUE should be `EXTERNAL` is a business question for a separate ticket. Resolve: CMI/aggregator spec.
4. **Coordination with the conditional-auth branch** — both bump `Payment.csproj` / `MC.csproj` package lines; trivial conflict, but the deploy sequence (one image set or two) is the requester's call (plan gate).
5. ~~**Existing `PaymentMethodMapper.IsValidPaymentMethod`**~~ — unused (grep); deleted with the mapper.
6. ~~**QR (2) on SOAP confirmation / annulation**~~ — **answered by the requester 2026-09-09, concern closed.** *"we are not the one confirming the QR in getImpayes or setConfirmation, we only show the QR and it's paid by the app, then we get a notify from the aggregator."* So no production flow confirms a QR payment over SOAP: the refusal in the request builder is purely defensive, for a call the TPE does not make. Two corrections to what this concern previously said. (a) The route IS reachable — `CanTransitionToConfirmation` admits `PushedWaitingFatourati`, which is exactly where a QR payment waits (519 of them on `.132` right now), and `POST /api/payment/confirm` carries no method field — so the guard earns its place even though nobody exercises it. (b) The claim that a refused QR confirm "leaves the payment `Autorized`, which then satisfies `CanTransitionToCancelation`" was **wrong**: those writes are in the request's unit of work, which the throw abandons, so they roll back exactly like the audit row in sweep finding 2. Nothing persists, and there is no follow-on cancellation exposure. No code change.
7. **`dev` does not restore on a clean machine** (found while building this branch): `POSAuthClient 1.3.3` on `dev` depends on `POSAuthClient.Contracts 1.3.3`, which no feed has. Both this branch and the auth branch move to `1.4.0`. Owner: requester (merge order).

## Rejected alternatives
| Alternative | Why rejected |
|---|---|
| Canonical = Fatourati wire code (key rows keyed by `1/2/4`) | Requester decision: the backoffice and the key table stay in the platform's own vocabulary. |
| Fix only the two raw overrides + make MC map, keep `ModeID` dual-purpose | Leaves the key lookup on the wire vocabulary and the field's meaning ambiguous — the root of the drift. |
| Copy Payment's mapper into MC | Third hand-written copy of one rule; same failure mode as the two auth enforcers. |
| Default unknown codes to card (`"1"`) | Silent wrong signature → MAC refusal at Fatourati with no pointer to the cause. Fail loud instead. |
| Put the mapper in `POSAuthClient` | It is a Fatourati/payment concept, not auth; `Shared` already hosts the Fatourati key protector both services use. |

## Test strategy (0 regression)
- **New `CMIBills.Shared.Tests`** (xunit + Shouldly, added to `etc/git-hooks/test-gate.projects`): full mapper matrix — every internal code → wire, `2` → throws, unknown/empty → throws, `FromAggregator` (`PAYMENT_CARD→1`, `QR_CODE_FATOURATI→2`, passthrough), `ToAggregator` unchanged behaviour.
- **Payment.Tests** (`FatouratiFlowCharacterizationBase` harness — it records the MAC helper's key triplets and the SOAP):
  `push details cash` → triplet `(op, 9, "3")`, SOAP `<modeID>2`; `impayés cash` → same triplet and wire; **lifecycle**: details then confirmation of one cash payment carry the same wire `modeID` and the same key triplet; card unchanged (`1`/`1`); `impayés` with `2` → `PAYMENT_UNSUPPORTED_PAYMENT_METHOD`, no Fatourati call; last-bill returns internal code; a **drift test** asserting `Payment.Contracts.PaymentMethodCodes` values equal the shared vocabulary.
- **MC MenuTests:** request builders set `ModeID` = wire and `InternalPaymentMethod` = internal for billers/bills/forms; MAC helper resolves with the internal code (capturing resolver); `2` on the catalogue → 400 with the code.
- **Suites that must stay green:** Payment.Tests, MC MenuTests, POSAuthClient.Tests, POSAuthentication.Tests (touches nothing there — regression guard only).
- **Postman (REQ-06)** `tests/postman/fatourati-modeid-parity.postman_collection.json`: cash / card / cheque on `impayés` **and** MC `billers`/`bills` with the same terminal session → none returns `FATOURATI_SYSTEM_KEY_NOT_FOUND`; `paymentMode=2` on impayés → 400 `PAYMENT_UNSUPPORTED_PAYMENT_METHOD`; `paymentMode=9` → 400 validation. Evidence step: `grep -oE '<modeID[^>]*>[^<]*' ` on payment **and** MC logs shows one value per method.
- **Manual smoke on `.132`:** one real cash payment on SoftPOS `18000003` end-to-end (impayés → confirmation) and one card, then the same on CMI TEST after promotion.

## Sign-off
| Who | Role | When | Decision |
|---|---|---|---|
| Ibrahim Lamrabet | requester / backend lead | | |
| TPE team | consumer of `LastBillResponseDto` | | concern 1 |
| CMI key owner | `FatouratiSystemKeys` on TEST/QA/PROD | | concern 2 |
