# Plan — An action path must re-check the caller's scope

**Spec:** [spec.md](./spec.md) · **Branch:** `feature/error-contract-audit` (shares the deploy unit) ·
**Target:** dev → cherry-pick to `release/v1.0.5`, no migration

**Status 2026-09-11 — phase 1 deployed to `.132`, merged to `dev` and pushed. Phase 2 implemented.**

## Files changed

| # | File | Change | Proof |
|---|---|---|---|
| 1 | `payment/…/Services/Payments/PaymentsAppService.Extended.cs` | `EnsurePaymentInCallerScopeAsync` added to six methods: confirm, both cancels, status, QR, Fatourati sync. Guard calls go from 2 to 8 | 5 of 9 new tests fail without them |
| 2 | `merchantconfiguration/…/Services/UserActorAssignments/UserActorAssignmentsAppService.Extended.cs` | `[RequireActorAccess(EntityKind = UserActorAssignment)]` on `UpdateAsync` and `DeleteAsync`; in-method checks on `CreateAsync`, `DeleteByIdsAsync`, `DeleteAllAsync` | builds; see the deviation below |
| 3 | `merchantconfiguration/…Contracts/MerchantConfigurationDomainErrorCodes.cs` | `+ ActorAccessDenied`, deliberately unmapped so it answers 403 — unlike most of that file, this one genuinely **is** an authorization verdict | — |
| 4 | `payment/CMIBills.Payment.Tests/Services/Payments/ActionPathScopeGuardTests.cs` | 9 tests | below |

### Deviation from the reference implementation, and why

`ActorPaymentModesAppService` guards its create with
`[RequireActorAccess(ActorIdArgument = "input", ActorIdProperty = "ActorId")]`. That does not compile
in MerchantConfiguration: **the two services hold separate copies of the attribute and MC's has no
`ActorIdProperty`**, so it cannot read an actor id off a DTO argument. Rather than widen an attribute
that already gates a dozen other endpoints, `CreateAsync` checks in-method.

The two bulk writes could not use the attribute either — it resolves one entity or one argument,
while `DeleteByIdsAsync` takes a list and `DeleteAllAsync` takes a filter. Both check every row the
call would touch and refuse the **whole call** if any is out of scope, rather than silently deleting
the subset a caller is allowed to. A caller who asked to delete ten rows and silently got six would
not know which four survived.

This is one more instance of the per-service-copy divergence already recorded for the gRPC
interceptor and the trailers. Worth folding into whatever eventually centralises them.

## Tests

- [x] `CMIBills.Payment.Tests` — `Passed! Failed: 0, Passed: 674` (665 + 9 new)
- [x] `CMIBills.MerchantConfiguration.MenuTests` — `Passed! Failed: 0, Passed: 319`
- [x] `CMIBills.POSAuthentication.Tests` — `Passed! Failed: 0, Passed: 510`
- [x] **Both ways.** Removing the six added guard calls, keeping the two pre-existing ones:
      `Failed! Failed: 5, Passed: 4`. The four that still pass are the positive cases — my own
      payment, a hosted merchant on my box, an unrestricted caller — which must pass either way
      because they assert the guard does **not** block.
- [x] The confirm and back-office cancel tests use a payment in a state the operation could not
      perform anyway, so they only pass if the guard runs **before** the state check. Wrong order
      fails the test.
- [x] A host box acting for its hosted merchant still succeeds — the regression that would break
      multi-merchant deployments if someone later simplified the resolver.
- [ ] Postman: a second terminal cannot confirm, cancel, read the status of, or fetch the QR for the
      first terminal's payment. **Not written yet.**
- [ ] Manual smoke on `.132` after deploy.

## Data / env steps

None. No migration, no data script, no cache to clear.

## Rollback

Redeploy the previous Payment and MerchantConfiguration image tags. Nothing else to undo.

**The signal to roll back is specific:** a legitimate caller newly refused with `PAYMENT_NOT_FOUND`,
or a back-office user refused on `UserActorAssignments`. The known legitimate wide caller is a
multi-merchant box, and the resolver already covers it, so anything else is a case nobody predicted —
which is the reason to watch rather than assume.

## Human gates

- [x] Spec signed off — the requester approved the split on 2026-09-11 and decided rows 6 and 7
      explicitly.
- [ ] Go-ahead before `git push` and before any release-branch change.
- [ ] Go-ahead before running against CMI TEST / QA / PROD, naming host and container.
- [ ] Sweep rows 7-14 still need independent verification before anyone acts on them.


---

# Phase 2 — sweep rows 7, 8, 10, 13, 14

Approved 2026-09-11 after all eight agent-reported rows were verified (two were wrong; see the
[sweep](../2026-09-10-catalogue-entitlement-on-payment/pattern-sweep.md)). Requester's choice: one
change, all five, now.

## Files changed

| # | File | Change |
|---|---|---|
| 1 | `…/Services/Authorization/RequireActorAccessAttribute.cs` | **Ported `ActorIdProperty` from Payment's copy.** Every create needing a scope check takes its actor id as a DTO property, which MC's attribute could not read. Purely additive — null by default, so all existing usages behave identically |
| 2 | `ActorMenuLinesAppService.cs` | create / update / delete attributed (row 7) |
| 3 | `BillGroupsAppService.Extended.cs` | `[Authorize]` on `GetBillsByGroupCodeAsync` — **it was genuinely anonymous** (row 8) |
| 4 | `DeclarativeBillFlowController.cs` | `[RequireActorAccess]` on the form-by-bill read, matching its sibling (row 10) |
| 5 | `Bills`, `Billers`, `PointsOfServices`, `OperatorsAppService.cs` | update / delete attributed; create attributed where the DTO carries an actor id (row 13) |
| 6 | `ActorRelationsAppService.Extended.cs` | create / update / delete overridden with a **two-sided** check (row 14) |

## Two things I did not do silently

**`BillsAppService.CreateAsync` — RESOLVED 2026-09-11.** It was left unguarded because
`BillCreateDto` carries `BillerId`, the biller ENTITY's key, and a biller's id is not its actor's id
(`Biller.ActorId` is a separate column, and the resolver's `ActorEntityKind.Bill` does two hops for
exactly that reason). The requester's answer was to guard it anyway with the actor id, so the hop is
now done in-method through `IActorAccessResolver.ResolveEntityActorIdAsync(Biller, BillerId)` —
reusing the resolver's own one-hop path rather than writing a second implementation of it.

**The ActorRelations rule is mine, not the requester's.** A relation has two actor ends and the
attribute resolves one. I required **both** ends in scope: one end alone would let a caller attach an
actor it does not own into its own subtree, and this table is the hierarchy the resolver walks — the
same property that made `UserActorAssignments` an escalation. Update checks the row as it stands
*and* the row it would become, so an in-scope relation cannot be re-pointed at a foreign actor.
Super-admin is unrestricted and unaffected. **Needs a yes before it ships.**

## Tests

- [x] MerchantConfiguration.MenuTests — `Passed!`
- [x] Payment.Tests — `Passed!`
- [x] `MenuTests/Authorization/WriteGateCoverageTests` (9). **Read this before trusting it.** These
      gates are mostly `[RequireActorAccess]`, an action filter, and this project has no ABP pipeline
      host — so a unit test here *cannot execute the attribute* and cannot show it denies anyone. What
      it asserts is PLACEMENT, which is the regression that actually happens: the sweep found the
      reads gated and the writes not, and nothing failed because nothing asserted it.
- [x] **The coverage test was itself wrong first, and was caught by trying to break it.** Version one
      used `BindingFlags.DeclaredOnly` on the concrete service type. The Suite declares all CRUD on
      the abstract `…AppServiceBase`, so it found no write methods at all and passed green with a gate
      deliberately deleted. Fixed to walk the hierarchy; re-verified by deleting a gate again —
      `Failed: 1` — and restoring it. There is a `<para>` in the test telling the next person not to
      reintroduce that flag.
- [x] Suites after all of it: MerchantConfiguration 328, Payment 674.
- [ ] Postman: the anonymous bill-group route now refuses without a token.
