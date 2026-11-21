# Pattern sweep — "scope enforced by filtering on read, never re-checked on write"

Sweep for [intent.md](./intent.md), per the standing rule that every intent names the shape and finds
every other instance of it, not just the reported one.

**The shape.** A scope is enforced by FILTERING what a caller is shown. The action path then accepts
the same identifier as free input and checks only that it EXISTS or is referentially consistent —
never that the caller is entitled to it. The catalogue is treated as an authorization boundary when
it is only a convenience.

**Scope of the search.** All of `services/`, excluding `bin`, `obj`, migrations and test projects.
Read paths that filter per actor, paired against action paths taking the same identifier.

## Verification status — read this before acting on any row

This repo has been bitten once by an agent security claim that was wrong (F-29, "auth bypass" that
turned out to require terminal auth all along). So the rows below are labelled by who checked them.

**Verified independently, by reading the exact method boundaries and the resolver:** rows 1, 2, 3, 4, 5, 6,
and the ActorPaymentModes reference implementation. For rows 1-3 the method spans were extracted by
brace-matching rather than a line window, because a fixed window gave a false negative on the first
attempt — `GetPaymentStatusAsync` looked guarded only because the next method's guard fell inside it.

**Verified 2026-09-11, on the requester's instruction to check them before anything else:** rows 7
through 14 have now all been read. **Two of the eight were wrong** — see below — which is why they
were labelled rather than trusted. Row 12 alone remains unsettled.

## Findings

| # | Verdict | Read path that filters | Action path that does not re-check | Consequence |
|---|---|---|---|---|
| 1 | **CONFIRMED — verified** | `EnsurePaymentInCallerScopeAsync` (F-17 BOLA guard), used by `GetPaymentByReferenceAsync` (`:2445-2468`) and `GetPaymentDetailsAsync` (`:1403-1583`) | `UpdatePaymentStatusAsync` `PaymentsAppService.Extended.cs:1339-1382` — **no scope guard of any kind**. Reached from `POST api/payment/confirm` (`[POSAuthorize]`) | A terminal session confirms another terminal's payment given its reference. **Correction 2026-09-11:** I first wrote that the sibling `CancelFromTpeAsync` binds. It does not. `EnsureReturnedTerminalCodeMatchesPaymentAsync` (`:877-910`) compares a terminal code the device **echoes in the request body** against the payment, and skips that comparison entirely when the device echoes nothing. It is a consistency check on a client-supplied value, not an authorization check on the session. So it is a seventh instance, not a counter-example. |
| 2 | **CONFIRMED — verified** | same guard | `CancelFromBackofficeAsync` `:1906-1929` — no guard. `POST api/payment/cancel-from-backoffice` | A back-office user anchored to one operator cancels any payment on the platform, and the cancellation is then pushed to the victim's terminal. |
| 3 | **CONFIRMED — verified** | same guard | `GetPaymentStatusAsync` `:1383-1402` — no guard | Read status and failure reason of any payment. One route over from the guarded `GET {reference}`, same identifier. |
| 4 | **CONFIRMED — verified** | same guard | `GetPaymentQrCodeAsync` `:2401-2444` — no guard. `GET api/payment/{reference}/qr-code` | Retrieve the payable QR artifact of another merchant's payment. |
| 5 | **CONFIRMED — verified** | same guard | `CheckPaymentStatusAsync` `:2751-2839` — no guard. `POST api/payment/{reference}/sync-fatourati-status` | Drive an upstream Fatourati call and a state transition on someone else's payment. |
| 6 | **CONFIRMED — verified** | `UserActorAssignmentsAppService.Extended.cs:60-61` — `GetAsync` carries `[RequireActorAccess(EntityKind = UserActorAssignment)]`; `GetListAsync` scopes to the caller's actor ids | Same file: `CreateAsync:122`, `UpdateAsync:129`, `DeleteAsync:141` — **none carries the attribute** | **Privilege escalation.** `ActorAccessResolver` resolves the caller's anchors from `IUserActorAssignmentRepository`, so this table *is* the scope model. A user with the Create permission writes themselves an assignment to any operator and widens their own access tree, which every other scoped check then honours. |
| 7 | **CONFIRMED — verified** | `ActorMenuLinesAppService.cs:54-77` list scoped, `:84-85` `GetAsync` gated | `CreateAsync:102`, `UpdateAsync:113`, `DeleteAsync:90` — permission attributes only | Write a menu-visibility override onto any actor id. `ActorEntityKind.ActorMenuLine` already exists, so the gate was expressible. |
| 8 | **CONFIRMED — verified, and it IS anonymous** | the known BillGroupId walk, `BillsAppService.Extended.cs:198-232` | `BillGroupsAppService.Extended.cs:272` `GetBillsByGroupCodeAsync` — checks only that the code is non-empty; auto-API route, no `[Authorize]` found | Enumerate any bill group's catalogue by naming its code. **Settled:** the method has no `[Authorize]`, the base class carries only `[IgnoreAntiforgeryToken]`, it is on the public `IBillGroupsAppService` so auto-API exposes it, and the module's only `AddDefaultPolicy` is **CORS, not authorization**. There is no authorization fallback. The route is anonymous. |
| 9 | **WRONG — corrected** | billers and bills intersected with the accessible set (`BillersAppService.Extended.cs:190-277`, `BillsAppService.Extended.cs:410-424`) | `GetFatouratiFormsAsync` `FormsAppService.Extended.cs:94-114` | **The claim that this method does no terminal resolution is false.** It calls `OwningOperatorResolver.ResolveByTerminalCodeAsync(request.TerminalCode, request.OperatorCode, "forms")` and derives the merchant from the terminal's PDV — the ADR-006 / S1.2 work already on `dev`. The comment there even records that this endpoint *used to* proceed with the client's operator code. What remains true is narrower and belongs to the parent intent, not this sweep: it does not intersect the bill group, so it is an **entitlement** gap, not a scope bypass. |
| 10 | **CONFIRMED — verified** | same | `GET api/merchantconfiguration/declarative/forms/bills/{billId}` — conditional-auth only, no `[RequireActorAccess]`, unlike its sibling at `:48` | Read any bill's declarative form by id. |
| 11 | **WRONG — corrected** | Payment derives the operator and never trusts the body (`:179-199`) | **`FatouratiRequestMapper` no longer reads the body.** All three overloads take a required `aquereurId` parameter and the line reads `AquereurID = aquereurId, // DERIVED from the terminal's PDV, never the request body (ADR-006)`. Every call site passes a resolved value. This was fixed by the `2026-09-08-mc-aquereurid-derivation` change already on `dev`; the finding described the code as it was before it | Name another acquirer's operator code and have the platform sign the outbound Fatourati request with that acquirer's key. **This is the same gap the requester raised about AquereurID, on the other service.** The extractive read filters key off `request.TerminalCode`, also caller-supplied, where Payment refuses a body terminal that disagrees with the claim. |
| 12 | **UNSETTLED** | menu mode gate reads `terminal_modes` via `vw_terminal_configuration2` | the payment path checks Payment's own `ActorPaymentModes` | Two independent sources of truth for "is this mode on for this terminal". Plausible and worth resolving, but it is a consistency question rather than an authorization one, and I did not finish tracing it. **Left explicitly unsettled rather than claimed either way.** |
| 13 | **CONFIRMED — verified** | `GetAsync` gated on Bills, Billers, PointsOfServices, Operators | the inherited `UpdateAsync(id, …)` and `DeleteAsync(id)` on the same four services carry a permission attribute only | An entity the caller may not *see* can be *edited or deleted* through the plain auto-API route. |
| 14 | **CONFIRMED — verified** | `ActorRelationsAppService.Extended.cs:50-74` list scoped both ways | inherited create, update and delete are unscoped | Wire an arbitrary actor relation. This table is the hierarchy `ResolveAncestryChainAsync` walks, so a write retroactively changes every scope answer. |

## Searched and found clean

- **Payment mode and method on initiate, create and declare.** All three gate on the
  hierarchy-resolved config and throw `PAYMENT_MODE_NOT_ENABLED` / `PAYMENT_NO_METHODS_CONFIGURED`,
  with the repository filtering on `IsEnabled` and `IsActive`. This is the one scope the platform
  enforces symmetrically.
- **`ActorPaymentModesAppService` and `ActorPaymentMethodsAppService` CRUD** — gated on both sides,
  `[RequireActorAccess]` on create by input property and on update and delete by entity kind.
  Verified. **This is the reference implementation rows 6, 7, 13 and 14 deviate from.**
- `TerminalConfigurationController` (all three routes), the declarative billers-with-bills route,
  `GetPaymentHistoryAsync`, `RetrieveLastBillFatouratiAsync`,
  `GetPaymentDetailsAsync`, Payment's operator-code handling, `MenuLinesAppService` (a global
  catalogue, no per-actor filter on either side, so no asymmetry), `FatouratiSystemKeysAppService`.
- **PDV limits** — `MaxDailyLimit`, `MaxMonthlyLimit`, `CurrentDailyVolume` are persisted and
  filterable but enforced nowhere, on read or on payment. A different defect, tracked in the
  [derived-value sweep](../2026-09-10-derived-imprint-not-stored/intent.md).

## Not verified

`ConfirmMonetiqueCancellationAsync` (`POST api/payment/confirm-a2a-cancellation`, `[POSAuthorize]`)
delegates into `PaymentProcessingService`, which was not read. Given rows 1 to 5 it is worth opening.

## What the sweep changes about the intent

The reported gap — biller and bill entitlement on initiate — is **one instance of fourteen, and not
the most severe.** Rows 1, 2, 3 and 6 are reachable authorization defects on live routes, and row 6
is privilege escalation into the mechanism every other check depends on. Row 11 is the requester's
own AquereurID concern, unfixed on the MerchantConfiguration side.

Three consequences for how this should be scheduled:

1. **The intent as written is too narrow.** Either widen it to "re-check scope on the action path" as
   one change with a shared mechanism, or split rows 1-6 out as a security fix ahead of it.
2. **There is already a correct pattern to copy.** `ActorPaymentModesAppService` does exactly the
   right thing on all three writes. Most of these rows are one attribute.
3. ~~Verify rows 7-14 before acting.~~ **Done 2026-09-11.** Rows 7, 8, 10, 13 and 14 confirmed; rows 9 and 11 were wrong and are corrected above; row 12 left unsettled. Original caution: They are agent-reported and this repo has seen a confidently
   wrong agent security claim before. Rows 1-6 are now all verified: **five of them are unscoped
   methods in one file**, `PaymentsAppService.Extended.cs`, so the fix there is one pattern applied
   five times rather than five separate investigations.

Mitigating context worth carrying into triage, not as a reason to defer: the gateway is the sole
ingress, and production network isolation limits who can reach these routes at all.
