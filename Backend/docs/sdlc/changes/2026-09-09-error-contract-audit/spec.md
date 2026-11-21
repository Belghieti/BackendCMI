# Spec — Every refusal carries a code the caller can act on

**Intent:** [intent.md](./intent.md) · **Evidence:** [audit.md](./audit.md) · **Status:** draft

## Approach — and why over the obvious alternative

Four moves, in dependency order.

**1. Stop the gRPC interceptor destroying deliberate statuses.** Add `catch (RpcException) { throw; }` ahead of
the existing `catch (Exception ex)` in all four copies of `GrpcExceptionHandlerInterceptor`. A handler that threw
an `RpcException` already chose its status and its detail; ASP.NET Core translates it above the interceptor
pipeline, so the interceptor's job is to leave it alone. Everything else converts exactly as before — same
switch, same JSON detail — so nothing that parses that detail today changes.

**2. Give a refusal a channel for its code: response trailers.** `GrpcErrorTrailers` defines two metadata keys,
`x-cmibills-error-code` and `x-cmibills-error-origin`. The interceptor attaches them to converted exceptions;
handlers attach them to deliberate refusals through `NotFound` / `Invalid` / `Internal` helpers. Reading a
trailer is one call and it survives the hop untouched, which the detail string never did in practice.

**3. Translate on the near side of the hop instead of re-throwing.** `GrpcErrorTranslator` turns a peer's
`RpcException` into a `BusinessException` carrying **Payment's own** code, with the peer's code in
`Data["UpstreamCode"]`. Payment's nine MerchantConfiguration client methods each name the code that fits their
operation: a missing operator behind a PDV is `PAYMENT_PDV_OWNER_NOT_RESOLVED`, a missing bill is
`PAYMENT_INVALID_BILL`, a peer that is down is `PAYMENT_DIRECTORY_UNAVAILABLE`.

**4. Make "no operator" an answer rather than a crash.** The three operator lookups in `OperatorsAppService`
return `null` instead of mapping `null` through AutoMapper, and the interface declares them nullable. That makes
the gRPC handlers' existing `if (operatorInfo == null) → NotFound` branches reachable for the first time.

**Why not put all of this in `B3G.CMIBills.Shared` and delete the four copies?** That is the better end state
and it is the follow-up, not this change. Centralising means a package release plus a `PackageReference` bump in
four services, two of which (`posauthentication`, `notification`) still sit on Shared **0.0.1** and would jump
four versions in the same deploy that changes their error contract. A Nexus push is irreversible and needs a
go-ahead. Meanwhile these are wire constants, the same category as the `[EventName]` strings on the distributed
events, which this repo already keeps as one copy per service by deliberate convention (AGENTS.md §6). Copying
them keeps the fix for a live production defect deployable on its own, and a drift test in each service fails
the build if the copies diverge. Centralise once this has proven itself in TEST.

**Why not simply change `BusinessException => FailedPrecondition` in the interceptor's switch?** Because that
is a status change for every business error crossing gRPC at once, invisible to whoever depends on it today.
The code on the trailer gives callers what they actually need without moving a status anyone is reading.

## Interfaces / contracts affected

| Contract | Kind | Change | Compatible? |
|---|---|---|---|
| gRPC response status, all hosted services | gRPC | 37 refusals stop being reported as `Internal` and arrive as the `NotFound` / `InvalidArgument` the handler always intended | **Behaviour change, and the point of the change.** Strictly more correct. A caller treating `Internal` as retryable stops retrying refusals it can never satisfy |
| gRPC response trailers | gRPC | New: `x-cmibills-error-code`, `x-cmibills-error-origin` | Additive. Absent from an un-upgraded peer, and `ReadCode` returns null for that |
| gRPC status `Detail` | gRPC | Unchanged for converted exceptions (same JSON). Deliberate refusals keep their prose | Compatible |
| `IOperatorsAppService.GetOperatorBy{Code,MerchantCode,ActorId}Async` | internal C# | Return type `OperatorInfoDto` → `OperatorInfoDto?` | Source-compatible; callers already null-check |
| `MerchantConfigurationDomainErrorCodes` | C# constants | +11 codes | Additive |
| `PaymentErrorCodes` | C# constants | +3 codes | Additive |
| `PaymentErrorHttpStatusCodes.Map` | REST status | +3 entries: 400, 503, 500 | Additive. All three answered ABP's default 403 before, which was wrong for all three |
| `POST /api/payment/initiate` and every route reaching MC over gRPC | REST | A mis-provisioned PDV answers 400 `PAYMENT_PDV_OWNER_NOT_RESOLVED` instead of 500 `code: null` | **Status change on a genuine defect path.** Listed for sign-off |
| TPE payload, Fatourati wire, DB schema, ETOs, NuGet packages | — | Untouched | — |

Blast radius: no shared symbol crosses a package boundary. `graphify affected` not run — the changed symbols
(`GrpcExceptionHandlerInterceptor`, `GrpcErrorTrailers`, `GrpcErrorTranslator`, `OperatorsAppService`) are
service-local, and the compiler proved the call graph by building all four services clean.

## Data & environments

- **Schema / migration: none.** This is response shape and control flow.
- **Data scripts: none required by the code.** Separately, the QA row that triggered the incident still needs
  fixing (PDV `1488000001`'s `ParentActorId`); after this change it is reported as a 400 that names itself
  rather than a 500, but the row is still wrong.
- **Caches: none.** No cached value's shape changes.
- **Deploy unit:** Payment + MerchantConfiguration + POSAuthentication + Notification, one image set. Order does
  not matter — the trailer is additive in both directions, so a new client against an old server reads no
  trailer and falls back, and an old client against a new server ignores the trailer it does not know.

## Open concerns

- **The 37 status changes are real behaviour changes on the wire.** They are corrections, but if any internal
  caller has come to depend on "MerchantConfiguration always answers Internal", it will now see NotFound. All
  callers in this repo are covered by the translator or already branch on `RpcException` generically; a caller
  outside the repo would not be. **Who can answer:** nobody outside B3G calls our gRPC surface — it is
  network-isolated in production (unpublished ports, docker DNS). Recorded as a residual risk, not a blocker.
- **The interceptor claim rests on ASP.NET Core's ordering**, that `RpcException` → status translation happens
  above the interceptor pipeline. **Resolved by test, not by reading docs:** four of the six interceptor tests
  fail against the old code and pass against the new one. That is the discrimination, and it was run both ways.
- **The trailer is unproven on a real wire.** Every test here drives the interceptor and the translator
  directly. The hop itself — two processes, a real HTTP/2 connection, real trailers — is only proven by the
  Postman run against `.132` in the plan. Until that runs, the trailer is **designed, built, and unit-proven,
  not observed end to end.**
- **93 throw sites still need a code**, of which 41 are in MerchantConfiguration outside the gRPC surface. This
  change fixes the propagation path and the gRPC surface; the rest is the plan's step 8 and is not done.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Put the interceptor and trailers in `B3G.CMIBills.Shared 0.0.5` now | Couples a live-defect fix to a package release and a four-version jump in two services. Right end state, wrong first step — see the approach |
| Relax `SendExceptionsDetailsToClients` so messages carry meaning again | Reverses the F-19 pentest remediation. The message is deliberately useless; the code is what should carry meaning |
| Flip ABP's unmapped-code default from 403 to 400 | Changes the status of every unmapped code at once, silently, for deployed clients. A test that fails on an unmapped code is the safe half of the same idea |
| Re-raise the peer's own code in the calling service | Leaks another service's namespace into our contract, and the peer's code is absent from our status map, so it would answer 403 |
| Delete the JSON detail now that a trailer carries the code | Something may parse it. Additive first, remove later |
| Catch `RpcException` at the ABP HTTP layer instead of per client | Loses the operation context. `PAYMENT_INVALID_BILL` and `PAYMENT_PDV_OWNER_NOT_RESOLVED` both arrive as `NotFound`; only the call site knows which |

## Test strategy (0 regression)

**Suites that must stay green** — all three run, all three green:

| Suite | Result |
|---|---|
| `CMIBills.MerchantConfiguration.MenuTests` | `Passed! - Failed: 0, Passed: 319` |
| `CMIBills.Payment.Tests` | `Passed! - Failed: 0, Passed: 665` |
| `CMIBills.POSAuthentication.Tests` | `Passed! - Failed: 0, Passed: 510` |

**New tests, and the proof each one is load-bearing:**

- `MenuTests/Grpc/GrpcExceptionHandlerInterceptorTests` (6). With the two behavioural edits reverted —
  the `catch (RpcException)` arm removed and `GrpcErrorTrailers.For(code)` dropped from the throw — the run is
  `Failed! - Failed: 4, Passed: 2`. The two that still pass are the F-19 opacity guard and the
  `EntityNotFoundException` mapping, both deliberately unchanged behaviour, so passing either way is correct.
- `Payment.Tests/Services/Grpc/GrpcErrorTranslationTests` (7). With the three new entries removed from
  `PaymentErrorHttpStatusCodes.Map`: `Failed! - Failed: 2, Passed: 5`.

**Postman (REQ-06):** `tests/postman/cmibills-error-contract.postman_collection.json`, asserting the **code** of
each refusal and not only its status. Covers the incident path end to end against `.132`.

**Manual smoke:** `POST /api/payment/initiate` on `.132` with a terminal whose PDV has a dangling
`ParentActorId`, confirming 400 + `PAYMENT_PDV_OWNER_NOT_RESOLVED` where it used to be 500 + `code: null`.

## Sign-off

| Who | Role | When | Decision |
|---|---|---|---|
| Ibrahim Lamrabet | backend lead | | pending — the 37 gRPC status changes and the 3 new HTTP statuses are the items that need an explicit yes |
