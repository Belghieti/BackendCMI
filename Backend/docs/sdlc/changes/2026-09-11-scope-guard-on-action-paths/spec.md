# Spec — An action path must re-check the caller's scope

**Intent:** [intent.md](./intent.md) · **Status:** draft

## Approach — and why over the obvious alternative

Two moves, both copying a pattern that already exists in this repo.

**1. Payment: call the existing guard in the six methods that skip it.** Each already loads the
payment by reference. Insert `await EnsurePaymentInCallerScopeAsync(payment, reference)` immediately
after the null check and **before** any state transition or upstream call, so a refused caller
changes nothing and triggers nothing. That ordering is what `CancelFromTpeAsync` already does with
its echo check, and what `GetPaymentDetailsAsync` does with this guard.

**2. MerchantConfiguration: put `[RequireActorAccess]` on the five unguarded assignment writes.**
`CreateAsync` gets `ActorIdArgument`/`ActorIdProperty` pointing at the input's `ActorId`; the
by-id methods get `EntityKind = ActorEntityKind.UserActorAssignment`, which the resolver already
supports (it is what `GetAsync` uses).

**Why not a cross-cutting interceptor or a base-class hook?** Tempting, because seven call sites is
seven chances to forget the eighth. Rejected for this change: an interceptor would have to know which
argument carries the payment reference and which entity it resolves to, and getting that wrong fails
*open* on a path we are fixing precisely because it fails open. Six explicit calls in one file are
reviewable in one screen and each is provable by a test. The generalisation belongs with the wider
entitlement work, once the shape is settled.

**Why not change the guard to answer 403?** It answers `PAYMENT_NOT_FOUND` on purpose: telling an
out-of-scope caller that a payment exists is itself a disclosure. Keeping the convention the two
existing call sites established.

## Interfaces / contracts affected

| Contract | Kind | Change | Compatible? |
|---|---|---|---|
| `POST api/payment/confirm` | REST, `[POSAuthorize]` | a terminal acting on a payment outside its scope now gets `PAYMENT_NOT_FOUND` | **Behaviour change, and the point.** In scope: unchanged |
| `POST api/payment/cancel-from-backoffice` | REST | same | same |
| `GET api/payment/{reference}/status` | REST | same | same |
| `GET api/payment/{reference}/qr-code` | REST | same | same |
| `POST api/payment/{reference}/sync-fatourati-status` | REST | same | same |
| TPE cancel | REST, `[POSAuthorize]` | session guard added; the existing echoed-code check stays on top | same |
| `UserActorAssignments` create / update / delete ×3 | REST, back office | a caller writing an assignment for an actor outside its scope is refused | **Behaviour change.** A super-admin is unrestricted and unaffected |
| DB schema, gRPC, ETOs, TPE payload, Fatourati wire | — | untouched | — |

No new error codes, no new statuses, no package change. Everything raised here already exists.

## Data & environments

- No migration, no data script, no cache change.
- Deploy unit: Payment + MerchantConfiguration. Shares the image set with the error-contract change
  already on this branch line.
- **Nothing to prepare on `.132`**, but the Postman case needs two terminals on different PDVs, which
  `18000003` (PDV `1800000003`) and any terminal under merchant `987` satisfy.

## Open concerns

- **A legitimate caller could be relying on the looseness.** The one I can name is a multi-merchant
  box acting for a hosted merchant, and the resolver already covers it — verified in
  `AccessibleActorScopeResolver.ResolveForCurrentCallerAsync`, which adds the box's hosted terminals
  to a terminal session's scope. Anything else is unknown, which is why the deploy is watched rather
  than assumed safe.
- **The aggregator push flow does not go through these methods**, so `[Authorize("CmiPayment")]`
  callers are unaffected. Worth re-confirming on the deploy, because a false assumption here would
  break CMI's own integration.
- `CancelFromBackofficeAsync` is reached by a back-office user whose scope is anchors plus
  descendants. A user with no assignments resolves to an empty scope and will now be refused
  everything. That is correct, and it is also how someone discovers their account was never set up.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| An interceptor or filter applied to every payment route | Would have to infer which argument is the reference; failing open on the exact paths being fixed |
| Move the guard inside `FindByReferenceAsync` | The repository would need the caller's identity, and internal callers legitimately bypass scope |
| Answer 403 instead of not-found | Confirms a payment exists to a caller who may not see it |
| Tighten the permission on `UserActorAssignments` instead | The requester decided delegation is intended: anyone with the permission, for actors in their own scope |

## Test strategy (0 regression)

- Suites that must stay green: `CMIBills.Payment.Tests` (665), `CMIBills.MerchantConfiguration.MenuTests` (319), `CMIBills.POSAuthentication.Tests` (510).
- **New tests, one per guarded method**, each proving the guard is load-bearing: a payment belonging
  to terminal A, a caller scoped to terminal B, expect `PAYMENT_NOT_FOUND`; and the same call from a
  caller scoped to terminal A still succeeds. Removing any single guard must fail its test.
- A multi-merchant test: a **host** session acting on a payment booked against one of its **hosted**
  terminals must still succeed. This is the regression that would break CMI's multi-merchant boxes,
  so it is the one I most want failing if someone later "simplifies" the resolver.
- A `UserActorAssignments` test: creating an assignment for an out-of-scope actor is refused.
- Postman: a second terminal cannot confirm, cancel, read the status of, or fetch the QR for the
  first terminal's payment.

## Sign-off

| Who | Role | When | Decision |
|---|---|---|---|
| Ibrahim Lamrabet | backend lead | 2026-09-11 | approved as an urgent split; rows 6 and 7 decided explicitly |
