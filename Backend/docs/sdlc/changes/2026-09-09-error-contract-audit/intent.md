# Intent — Every refusal carries a code the caller can act on (error-contract audit)

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-09 |
| **Change folder** | `docs/sdlc/changes/2026-09-09-error-contract-audit/` |
| **Evidence** | [audit.md](./audit.md) — measured, reproducible (`audit_throws.py` + `summarize.py` ship here) |
| **Next** | [spec.md](./spec.md) · [plan.md](./plan.md) |

## Raw request (unedited)

> man why this error man we need to enahnce this exeptions and stuf man this could not be happen its not
> informative at all the client don understande lets do an inten to all the stuf like this audit man why

> note also the grpc error propagation and all and handell all man in the intent dev test sdlc always

Sent with a screenshot of what the **CMI aggregator's own client** received from us:

```
[CmiBillsClient#pushTokenToTpe] {"error":{"code":null,"message":"Status(StatusCode=\"Internal\", Detail=\"
{\"Code\":null,\"Message\":\"An internal error occurred during your request!\",\"Details\":null}\")","details":"
RpcException: Status(StatusCode=\"Internal\", Detail=\"{\"Code\":null,\"Message\":\"An internal error occurred
during your request!\",\"Details\":null}\")\n","data":{},"validationErrors":null}}
```

## Problem statement

A caller cannot tell **what went wrong, whether it is their fault, or what to do next** — and the caller here is
not an internal test tool, it is **CMI's aggregator client crossing a partner boundary**. Everything in that
payload is either null, prose, or a stack-shaped string: `code` is `null`, `message` is a stringified
`RpcException` that itself contains a stringified error envelope, `data` is `{}`, `validationErrors` is `null`.
Nothing in it names the actual condition.

The actual condition, traced on QA the same day (`POST /api/payment/initiate`, terminal `14880001`, PDV
`1488000001`), was mundane and perfectly reportable: **the PDV's `ParentActorId` points at an operator that does
not exist** (it holds `3fa85f64-5717-4562-b3fc-2c963f66afa6`, Swagger's default example GUID). "This PDV has no
owning operator" is a sentence a support engineer fixes in a minute. What CMI got instead was 500 / `code: null`.

### Why an empty message is the *designed* behaviour, and why that makes codes mandatory

All four gRPC-hosting services set, deliberately and correctly:

```csharp
options.SendExceptionsDetailsToClients = false; // F-19: no internal exception details to clients
options.SendStackTraceToClients = false;
```

(`CMIBillsPaymentModule.cs:141-145`, `CMIBillsMerchantConfigurationModule.cs:151-155`,
`CMIBillsPOSAuthenticationModule.cs:119-123`, `CMIBillsNotificationModule.cs:117-121`.)

That is the F-19 pentest remediation and it must stay. Its consequence is that ABP replaces the message of any
non-`BusinessException` with the fixed string `"An internal error occurred during your request!"`. **The
hardening made messages deliberately uninformative on the assumption that the error code carries the meaning
instead. The codes were never added.** So the platform now has the security posture of a system with a strict
error contract and the diagnosability of one with none.

### The five faults, each separately fixable

**1. The gRPC interceptor destroys every deliberate status a handler sets.** This is the largest one and it was
not visible until the propagation path was traced end to end.

`GrpcExceptionHandlerInterceptor` exists in four hand-copied versions (identical 66-line bodies, differing only
in namespace: `payment`, `merchantconfiguration`, `posauthentication`, `notification`, each at
`Grpc/Interceptors/GrpcExceptionHandlerInterceptor.cs`) and is registered as a **server** interceptor in all
four modules. It catches `Exception` — which **includes `RpcException`** — and maps through:

```csharp
var grpcStatus = ex switch
{
    AbpAuthorizationException => StatusCode.PermissionDenied,
    AbpValidationException    => StatusCode.InvalidArgument,
    ArgumentException         => StatusCode.InvalidArgument,
    BusinessException         => StatusCode.FailedPrecondition,
    EntityNotFoundException   => StatusCode.NotFound,
    NotImplementedException   => StatusCode.Unimplemented,
    _                         => StatusCode.Internal      // ← RpcException lands here
};
```

ASP.NET Core's gRPC server translates `RpcException` into a response status **outside** the interceptor
pipeline, so an interceptor that catches `Exception` sees the handler's `RpcException` first and rewrites it.
The handlers throw **49 deliberate `RpcException`s** — 32 in `MerchantConfigGrpcService`, 9 in
`NotificationGrpcService`, 8 in `POSAuthenticationGrpcService` — carrying **19 `NotFound`** and **18
`InvalidArgument`** between them. Every one of those 37 meaningful statuses is rewritten to `Internal`, and its
message replaced with the F-19 generic string. **37 correct refusals are reported as server crashes.** The
`NotFound` branch of `GetOperatorByActorId` (`MerchantConfigGrpcService.cs:186-191`) is dead twice over: the
null-map below throws before it, and the interceptor would have flattened it if it hadn't.

A second consequence: `BusinessException => StatusCode.FailedPrecondition` collapses **every** business error
to one status, so the HTTP status map that Payment and MerchantConfiguration maintain has no effect at all on
anything reached through gRPC.

**2. A missing row is reported as `Internal` before the null check runs.**
`OperatorsAppService.GetOperatorByActorIdAsync:116-117` maps the manager's result unconditionally; the manager
returns `FirstOrDefaultAsync()` → `null`; AutoMapper throws on the null. The author of the gRPC handler wrote
the correct `NotFound` contract and a null-map silently deleted it. Nine `_objectMapper.Map<…>` calls in
MerchantConfiguration's service layer sit on the same shape.

**3. The caller re-throws the raw `RpcException` into its own HTTP pipeline.**
`Payment/Grpc/InBound/Services/MerchantConfigService.cs:160-162` is `catch (Exception ex) { log; throw; }`.
The `RpcException` reaches Payment's ABP HTTP exception handler, which has no idea what it is, so it renders
`code: null` and a `message` that is the exception's `ToString()`. That is the second level of encoding in the
screenshot, and it is why the inner JSON envelope arrives escaped inside a string. Payment's MC client is the
one client of the six that catches `RpcException` **nowhere**; the other five catch it 20 times between them
and translate it, though each in its own way.

**4. 93 throws carry no code a client can use.** Of 357 throw sites in production code, 206 pass a declared
constant and 58 pass an inline `UPPER_SNAKE` literal. The remaining 93 break down as: **50** with no code at
all, **24** whose code is built at runtime (`$"Failed to fetch Actor with id {id}"` — a different code string
every request, matchable by nobody), **11** whose code is an English or French sentence, **1** whose code is a
localized message, and **7** other expressions. By service: MerchantConfiguration 41, Payment 26,
POSAuthentication 21, TpeConfiguration 3, Notification 2. Full tables and every site in [audit.md](./audit.md).

The reason this went unnoticed is a signature inversion in ABP 9.2 that is invisible at the call site:

```csharp
BusinessException    (string code = null, string message = null, ...)   // first arg is the CODE
UserFriendlyException(string message,     string code = null,    ...)   // first arg is the MESSAGE
```

So `throw new BusinessException("Failed to fetch actor")` sets the *code* to a sentence. A first pass of this
audit used a line-based grep and reported "111 codeless throws"; that number read the first argument as a
message and is wrong. The corrected figures above come from a parser that resolves the arguments properly and
strips comments, and it ships in the change folder so anyone can re-run it.

**5. No shared definition of a refusal.** Six error-code classes exist across three services; the other 17
services have none. **Two** services configure `AbpExceptionHttpStatusCodeOptions` (Payment
`CMIBillsPaymentModule.cs:236`, MerchantConfiguration `:157`) — so every POSAuthentication code, including all
of `TerminalHostingErrorCodes` and `SoftPosLoginErrorCodes`, answers ABP's default **403**, which reads to a
client as "you are not allowed" for conditions that are nothing of the sort. Three response envelopes are in
use on client-facing routes: Payment's flattened `{error, code, upstreamCode, upstreamMessage, upstreamRef}`,
MerchantConfiguration's F-54 `{error:{code, message, traceId}}`, and ABP's own. Even the gRPC `Detail` field
carries two competing formats — the interceptor writes JSON, the handlers write bare prose.

**6. Messages carry internals and a language.** `"Il n'y a pas d'entité ActorPaymentMode avec id =
3a239400-420f-43ef-6724-599b2d2af2b0!"` — client-facing, French, containing a primary key, with `code: null`.

## Why now

- **It has already crossed to CMI.** The screenshot is the aggregator's client, not our logs. Every opaque
  refusal we emit becomes a support ticket for someone who cannot read our stack traces.
- **The gRPC finding is a live production defect, not a style issue.** 37 deliberate `NotFound` /
  `InvalidArgument` refusals are being reported to callers as `Internal`. A caller that retries on 5xx and gives
  up on 4xx is doing the wrong thing on all 37 today.
- **The security hardening depends on it.** F-19 is right and stays. It only works if codes carry the meaning.
- **It keeps hiding real defects.** Today alone an opaque refusal concealed a mis-provisioned PDV on QA, a
  never-ticked SoftPOS flag on dev-cmi (0 of 9 terminals), and a rolled-back audit row.
- **The pattern is fresh.** `PAYMENT_UNSUPPORTED_PAYMENT_METHOD` → 400 in both services,
  `PaymentErrorHttpStatusCodes` as an asserted table, the extractive controller's whitelist, the F-54 envelope:
  each solved one instance of this by hand. Generalising now is cheaper than a fourth time.

Evidence: the screenshot above; the QA `initiate` trace of 2026-09-09; `docs/sdlc/changes/
2026-09-08-actor-payment-mode-create-404/pattern-sweep.md` (same "the refusal is not diagnosable" theme).

## Scope

**In scope.** The gRPC propagation path end to end — the four interceptors, the 49 handler throws, the six
client-side translators. The null-map class in MerchantConfiguration. An error-code class and an HTTP status
map for POSAuthentication. Codes for the codeless throws that are reachable from a TPE, aggregator, or gRPC
route. Removal of internal identifiers from client-facing messages. A test that fails when a code has no status
mapping. A Postman collection asserting the **code** of each refusal, not only the status (REQ-06).

**Out of scope.** Collapsing the three response envelopes into one — worth doing, breaks deployed clients, its
own ticket once "what a code is" is settled. Message wording and localization content. Full coverage of the 17
services with no error-code class; this change sets the rule and applies it to the three client-facing services.
The data fixes themselves (QA's PDV parent, dev-cmi's SoftPOS flags), which are separate and already in hand.

## Known constraints

- **Environments:** implement and prove on `.132` (Postgres); promote the same image set to CMI TEST → QA →
  PROD. No schema change — this is response shape and control flow, not data.
- **Branch line:** `feature/error-contract-audit` off `dev`; cherry-pick to `release/v1.0.5`.
  `release/v1.0.4` frozen.
- **F-19 stays.** `SendExceptionsDetailsToClients = false` is not relaxed anywhere, for any reason.
- **Backward compatibility.** Deployed TPE apps and the aggregator branch on what they get today. Changes are
  additive: a field a client already reads keeps its meaning and its value. A status changes only where the
  current one is provably wrong — the 37 gRPC `Internal`s and the unmapped-403s — and each such change is
  listed individually in the spec for sign-off.
- **Non-negotiables:** 0 regression on every touched suite, `Passed!` line pasted; a fix is not done until a
  test fails without it.

## Decisions taken (previously open questions)

The requester's instruction was *"handell all"*, so these are decided rather than parked. Each is reversible in
the spec if the requester disagrees.

1. **Three fields on a refusal, not one.** `code` (machine, stable, `UPPER_SNAKE`), `message` (localized,
   safe, no internals), `traceId` (support). The entity id a message used to interpolate moves into `data`.
   This is already the F-54 envelope shape, so it is a generalization of a decision, not a new one.
2. **The 403 default stays, and a test enforces the map.** Flipping the default to 400 would change the status
   of every unmapped code at once, invisibly, on deployed clients. Instead every code must appear in its
   service's map, and a test fails when one does not. Safer, and it makes the omission loud.
3. **gRPC carries the code in trailers, not only in the detail string.** The status stays a real gRPC status
   (`NotFound` stays `NotFound`), and the business code rides a response trailer the client reads back. That
   removes the double encoding and lets a client re-raise a real `BusinessException` with the original code.
   The JSON detail string is kept as-is for backward compatibility with any consumer already parsing it.
4. **First pass covers routes reachable from a TPE, aggregator, or gRPC caller.** Internal jobs and seeders get
   a code when touched. Assigning a code to a throw nobody can reach buys nothing.
5. **One change, staged.** Audit and remediation ship together on one branch, in the plan's step order, because
   the audit's finding #1 is a live defect and splitting it would leave 37 broken statuses in production for
   another cycle.
