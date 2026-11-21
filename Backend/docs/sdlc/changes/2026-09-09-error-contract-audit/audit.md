# Audit — the measured state of the error contract (2026-09-09)

Evidence for [intent.md](./intent.md). Everything here is reproducible:

```bash
python docs/sdlc/changes/2026-09-09-error-contract-audit/audit_throws.py   # writes throws.json
python docs/sdlc/changes/2026-09-09-error-contract-audit/summarize.py      # the tables below
```

Scope: `services/**` production code. Excluded: `bin`, `obj`, `Migrations`, `.migrations_backup`, and every
`*Tests*` project. Comments are stripped before parsing, so commented-out throws are not counted (that alone
removed 18 sites and one misleading POSAuthentication finding).

## Why the first argument matters

```csharp
// ABP 9.2 — the two signatures are inverted:
BusinessException    (string code = null,  string message = null, ...)
UserFriendlyException(string message,      string code = null,    ...)
```

`throw new BusinessException("Failed to fetch actor")` therefore sets the **error code** to a sentence, not the
message. This is the single most common mistake in the repo and it is invisible at the call site. A first count
of this audit used a line-based grep and reported "111 codeless throws"; that number was wrong because it read
the first argument as a message. The tables below replace it.

## 1. Every throw site, classified

| Bucket | Sites | What a client receives |
|---|---:|---|
| A. no code at all | 50 | `"code": null` + the F-19 generic message. Nothing to branch on. |
| B. code is built at runtime | 24 | A different code string per request. Unbounded cardinality, never matchable. |
| C. code is an English/French sentence | 11 | A code no client can be written against, and prose that leaks intent. |
| D. code is a localized message | 1 | The code changes with the caller's language. |
| E. code is an inline `UPPER_SNAKE` literal | 58 | Works, but declared nowhere, so it is in no status map → **403**. |
| F. code is a declared constant | 206 | Correct. |
| G. code is some other expression | 7 | Depends on a runtime value; needs case-by-case review. |
| **TOTAL** | **357** | |

**93 sites (A–D, G) need a real code.** 58 more (E) have a usable code that no status map knows about.

| Service | Needs a code | Total throws |
|---|---:|---:|
| merchantconfiguration | 41 | 67 |
| payment | 26 | 191 |
| posauthentication | 21 | 87 |
| tpe-configuration | 3 | 3 |
| notification | 2 | 2 |

## 2. The gRPC propagation path

### 2.1 The interceptor rewrites every deliberate status

`GrpcExceptionHandlerInterceptor` — four hand-copied 66-line files, identical but for the namespace:

```
services/payment/CMIBills.Payment/Grpc/Interceptors/GrpcExceptionHandlerInterceptor.cs
services/merchantconfiguration/CMIBills.MerchantConfiguration/Grpc/Interceptors/GrpcExceptionHandlerInterceptor.cs
services/posauthentication/CMIBills.POSAuthentication/Grpc/Interceptors/GrpcExceptionHandlerInterceptor.cs
services/notification/CMIBills.Notification/Grpc/Interceptors/GrpcExceptionHandlerInterceptor.cs
```

Registered as a **server** interceptor in all four modules (`CMIBillsPaymentModule.cs:725-730`,
`CMIBillsMerchantConfigurationModule.cs:660-665`, `CMIBillsPOSAuthenticationModule.cs:633-638`,
`CMIBillsNotificationModule.cs:588-593`). It catches `Exception`, and `RpcException` is an `Exception`, so it
catches the handler's own deliberate status and falls through the switch to `_ => StatusCode.Internal`.

ASP.NET Core translates an `RpcException` into a response status **above** the interceptor pipeline, so the
interceptor always sees it first. Deliberate statuses thrown by handlers:

| Service | `throw new RpcException` | `NotFound` | `InvalidArgument` | `Internal` |
|---|---:|---:|---:|---:|
| MerchantConfigGrpcService | 32 | | | |
| NotificationGrpcService | 9 | | | |
| POSAuthenticationGrpcService | 8 | | | |
| **Total across the three** | **49** | **19** | **18** | **12** |

**37 meaningful refusals (19 `NotFound` + 18 `InvalidArgument`) are reported to callers as `Internal`.** A
client that retries on 5xx and gives up on 4xx does the wrong thing on every one of them.

Second effect, same file: `BusinessException => StatusCode.FailedPrecondition` collapses every business error
to one status, so `PaymentErrorHttpStatusCodes` and `MerchantConfigurationHttpStatusCodes` have no effect at
all on anything reached through gRPC.

Third effect: the `Detail` field carries two competing formats. The interceptor writes
`{"Code":…,"Message":…,"Details":…}` as JSON; the handlers write bare prose
(`$"Operator with ActorId {request.ActorId} not found"`).

### 2.2 The client side destroys what is left

Six files catch `RpcException`, 21 times, each translating differently:

| File | Catches | What it throws on |
|---|---:|---|
| `posauthentication/…/Grpc/InBound/Servcies/MerchantConfigService.cs` | 8 | `BusinessException($"Failed to fetch Actor with id {id}")` — a code containing a GUID |
| `posauthentication/…/Grpc/InBound/Servcies/NotificationService.cs` | 4 | same shape, user id in the code |
| `merchantconfiguration/…/Grpc/InBound/Services/POSAuthenticationService.cs` | 5 | `BusinessException("TERMINAL_NOT_FOUND")` — correct |
| `payment/…/Grpc/InBound/Services/POSAuthenticationService.cs` | 2 | — |
| `payment/…/Fatourati/GrpcFatouratiSecretKeyResolver.cs` | 1 | — |
| `notification/…/Grpc/OutBound/Services/NotificationGrpcService.cs` | 1 | — |

`payment/…/Grpc/InBound/Services/MerchantConfigService.cs` catches `RpcException` **nowhere**. Its 
`GetOperatorByActorIdAsync` ends `catch (Exception ex) { _logger.LogError(…); throw; }` (`:160-162`), so the
raw `RpcException` reaches Payment's ABP HTTP pipeline, which renders `code: null` and a message that is the
exception's `ToString()`. **That is the second level of encoding in the screenshot.**

### 2.3 The full chain behind the reported incident

1. QA data: PDV `1488000001` has `ParentActorId = 3fa85f64-5717-4562-b3fc-2c963f66afa6` (Swagger's example GUID).
2. `OperatorManager` → `FirstOrDefaultAsync()` → `null`.
3. `OperatorsAppService.GetOperatorByActorIdAsync:116-117` maps the null unconditionally → AutoMapper throws.
4. The `if (operatorInfo == null) → NotFound` branch at `MerchantConfigGrpcService.cs:186-191` is **never
   reached** — and would have been rewritten to `Internal` by the interceptor if it had been.
5. Interceptor → `_ => StatusCode.Internal`, `Detail` = `{"Code":null,"Message":"An internal error occurred
   during your request!","Details":null}`.
6. Payment's client re-throws the raw `RpcException`.
7. Payment's HTTP pipeline wraps it → `code: null`, message = the stringified exception.
8. CMI's `CmiBillsClient#pushTokenToTpe` logs the doubly-nested result.

Nine `_objectMapper.Map<…>` calls in MerchantConfiguration's service layer share step 3's shape.

## 3. Why the messages are empty by design

All four services set, correctly, as the F-19 pentest remediation:

```csharp
options.SendExceptionsDetailsToClients = false;
options.SendStackTraceToClients = false;
```

ABP then replaces the message with `"An internal error occurred during your request!"` — and **this applies to
`BusinessException` too**, not only to unanticipated exceptions. ABP first tries to localize using the error
**code as the localization key**, and falls back to the generic string when there is no entry. Since 155 of
the 156 declared codes have no entry (§L2), the `message:` argument written at the throw site is dead text
almost everywhere. `UserFriendlyException` is the exception: it implements `IUserFriendlyException`, so its
message is sent verbatim — which is why 48 sites use it, and why those sites usually carry no code.

**The hardening assumed the code carries the meaning. The codes were never added, and neither were the
localization entries that would let a message through.** F-19 is right and stays; this audit is the other
half of it.

*(Corrected 2026-09-10. The first version of this section said ABP only replaces the message of a
non-`BusinessException`. That was wrong, and the live captures in §L2 are what disproved it.)*

## 4. Status mapping

Only **two** services configure `AbpExceptionHttpStatusCodeOptions`:

| Service | Map | Entries |
|---|---|---|
| payment | `PaymentErrorHttpStatusCodes.Map` (`CMIBillsPaymentModule.cs:236`) | 14 |
| merchantconfiguration | `MerchantConfigurationHttpStatusCodes.Apply` (`:157`) | see file |

Everything else answers ABP's default **403 Forbidden** (`DefaultHttpExceptionStatusCodeFinder`,
Volo.Abp.AspNetCore 9.2.0). That includes **all** of POSAuthentication — every entry of
`TerminalHostingErrorCodes` and `SoftPosLoginErrorCodes`, and the TPE authentication refusals below, which are
exactly the ones a device needs to tell apart:

```
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.cs:265   "Invalid signature provided"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.cs:469   "Current public key mismatch"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.cs:481   "Invalid signature for key refresh"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.Extended.cs:163  "Public key does not match stored key"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.Extended.cs:191  "Challenge does not belong to the specified terminal"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.Extended.cs:208  "Challenge has expired"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.Extended.cs:217  $"Challenge is not in pending status (current: {challenge.Status})"
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.Extended.cs:69   $"Terminal {terminalId} is deleted"
```

Each of those sentences is the **code**. A TPE cannot distinguish "your signature is wrong" from "your
challenge expired" without string-matching English prose, and both answer 403.

## 5. Six sites echo a download token back to the caller

```
merchantconfiguration/…/Services/BillGroups/BillGroupsAppService.cs:96
merchantconfiguration/…/Services/Forms/FormsAppService.cs:93
merchantconfiguration/…/Services/MenuLines/MenuLinesAppService.cs:96
merchantconfiguration/…/Services/UserActorAssignments/UserActorAssignmentsAppService.cs:95
payment/…/Services/ActorPaymentModes/ActorPaymentModesAppService.cs:95
payment/…/Services/Payments/PaymentsAppService.cs:101
payment/…/Services/Refunds/RefundsAppService.cs:99
```

All are `"Invalid download token: " + input.DownloadToken` — ABP Suite generated, so it is seven copies of one
template. The rejected token becomes the error **code**, which is returned to the caller and written to logs.
Low severity (the token is already invalid and was supplied by that caller) but it is a credential-shaped value
in a response field and in log storage, and it makes the code unbounded.

## 6. Messages that carry an internal identifier

24 sites build the code from a runtime value. The ones that embed an entity id or a device identifier:

```
merchantconfiguration/…/Entities/PointsOfServices/PointsOfServiceManager.Extended.cs:203,207,210,213
posauthentication/…/Grpc/InBound/Servcies/MerchantConfigService.cs:122,201,237,286,341
posauthentication/…/Grpc/InBound/Servcies/NotificationService.cs:54,67,126,143,152
posauthentication/…/Services/Authentication/TPEAuthenticationAppService.Extended.cs:69,217
payment/…/HttpCommunications/Fatourati/Helpers/FatouratiRequestMapper.cs:520
```

Plus ABP's own `EntityNotFoundException`, seen in production as
`"Il n'y a pas d'entité ActorPaymentMode avec id = 3a239400-420f-43ef-6724-599b2d2af2b0!"` with `code: null` —
client-facing, French, and carrying a primary key.

## 7. What is already right, and is the model to copy

- `PaymentErrorHttpStatusCodes.Map` — the status contract as an asserted table, with the reasoning for each
  entry written down and a test reading the same dictionary.
- `ExtractiveBillFlowController.MustReachTheClientWithItsCode` — an explicit whitelist of codes that must
  survive to the client instead of a blanket flatten.
- MerchantConfiguration's F-54 envelope — `{error:{code, message, traceId}}`, no `ex.Message`, no `ex.Data`.
- `UnsupportedPaymentMethodException` (ADR-002) — a typed exception carrying a declared code, mapped to 400 in
  both services, with the offending value in `Data` and never in the message.

The remediation generalizes these four, it does not invent anything.

---

# Live evidence (2026-09-09/10) — measured on running environments, not read from source

Everything above this line was derived from the source. Everything below was observed on a running
system. Two of the findings only became visible this way, and neither is fixed by this change.

## L1. The defect reproduced exactly, on `.132`, over real gRPC

MerchantConfiguration's gRPC port is published on the dev box, so the hop can be driven directly with
a generated Python stub (`grpcio` + the service's own `merchantconfig.proto`). Against the build
deployed at the time — which does **not** carry this change:

| Call | Status returned | Detail | Trailers |
|---|---|---|---|
| `GetOperatorByActorId("3fa85f64-5717-4562-b3fc-2c963f66afa6")` | `INTERNAL` | `{"Code":null,"Message":"An internal error occurred during your request!","Details":null}` | none |
| `GetOperatorByActorId("not-a-guid")` | `INTERNAL` | same | none |

The first row is the payload from CMI's screenshot, reproduced on demand. The second is the sharper
one: that handler throws `InvalidArgument`, and it still arrived as `INTERNAL` — the interceptor
rewrite, observed rather than argued. This is the environment-level counterpart to the unit tests
that fail 4-of-6 against the old code.

**Not yet re-run against the new build.** The image was published and built, the push to the dev
registry was interrupted, and the whole `192.168.88.x` subnet then became unreachable from the
workstation (`.131`, `.132` and the CMI Oracle host all dropped together — a VPN drop, not a box
fault). So the fix is unit-proven and the defect is environment-proven, but the **fixed** build has
not yet been observed on a wire.

## L2. The message channel is dead — 155 of 156 codes

Confirmed by counting declared error-code constants against the localization resources:

| Service | Declared codes | With a localization entry | Rendering the generic message |
|---|---:|---:|---:|
| payment | 131 | 1 | 130 |
| merchantconfiguration | 20 | 0 | 20 |
| posauthentication | 5 | 0 | 5 |

With `SendExceptionsDetailsToClients = false` (F-19), ABP does not send a `BusinessException`'s own
message. It tries to localize using the **error code as the key**, and falls back to
`"An internal error occurred during your request!"`. So the `message:` argument written at 206 throw
sites is dead text — the client never sees it.

Observed twice on live systems:

```
.132   GET /api/payment/last-bill-fatourati
       403 {"error":{"code":"AGGREGATOR_TOKEN_NOT_FOUND",
                     "message":"An internal error occurred during your request!"}}

dev-cmi POST /api/payment/confirm
       403 {"error":{"code":"CANAL_MISMATCH",
                     "message":"An internal error occurred during your request!"}}
       server log, same request:  "Pdv reference and Canal ID mismatch. For '72169608982914982'."
```

The second is a real TPE payment on CMI TEST. The server knew the cause precisely and the caller was
told nothing. **This is why the repo has 48 `UserFriendlyException` throws**: that type *is*
`IUserFriendlyException`, so its message does reach the client — and its first argument is the
message, so those sites usually carry no code. Each exception type delivers exactly half the
contract, and the codebase is split between them.

**Design tension to settle before remediating.** These messages interpolate a runtime value
(`$"{message}. For '{actual}'."`). A localization entry keyed by the error code cannot carry one. So
the value has to move into `Data` and the message becomes fixed text, which changes how every
validator in `PaymentValidation` is written.

## L3. The default 403 is live on TPE-facing paths

Neither `AGGREGATOR_TOKEN_NOT_FOUND` nor `CANAL_MISMATCH` appears in `PaymentErrorHttpStatusCodes.Map`,
so both answer ABP's default **403 Forbidden**. A terminal with no last token, and a confirm carrying
the wrong `canalId`, are both reported to the TPE as "you are not allowed". Also observed:

```
GET /api/merchantconfiguration/terminals/{id}/configuration   (terminal is not a multi-merchant host)
403 {"error":{"code":null,
              "message":"Terminal 3a1e0131-116e-5afd-9a3c-eb57f4d82950 is not a multi-merchant host; …"}}
```

`code: null`, a GUID in a client-facing message, and a 403 for a wrong-route condition — three of this
audit's findings in one response, on a live route. It is site 149 of
`TerminalConfigurationAppService.cs` in §1's table.

## L4. Validation failures carry no code at all

```
POST /api/payment/extractive/impayes   paymentMode = "9"
400 {"error":{"code":null,"message":"Your request is not valid!",
              "validationErrors":[{"message":"PaymentMode must be an internal payment-method code…"}]}}
```

`AbpValidationException` renders `code: null`. `validationErrors` is machine-readable, so this is the
least severe of the four, but a client branching on `code` still gets nothing. Not in scope for this
change; recorded so the remediation covers it deliberately rather than by omission.

## L5. What the live run said about the collection itself

Running `cmibills-error-contract.postman_collection.json` against `.132` found three faults in the
**collection**, not the system, and they are worth recording because each was an assumption:

1. The SoftPOS serial default was stale. `AGENTS.md` says `bb71532fc918c31c`; the row on `.132` holds
   `06e2ab6a934d214f`. **Fixed** in the builder, with the source of truth noted inline.
2. The terminal-configuration route is `api/merchantconfiguration/{terminalId}/tpe-configuration`, not
   `…/terminals/{id}/tpe-configuration`. The wrong path returned an empty gateway 404, which the tests
   read as a JSON parse error. **Not yet fixed.**
3. Folder 1 assumed the extractive `billers` / `bills` endpoints filter by an absent code and refuse.
   They do not — they proxy Fatourati and answer 200 with the full list. The "absent row" premise
   needs different endpoints. **Not yet fixed.**

The four collection-level invariants (R1-R4) did their job: R1 caught the null code on the validation
400, and R4 caught the generic message standing in for a real one.

---

# L6. The localization fix does not work, and here is the actual mechanism

**Added 2026-09-14, after deploying it and testing it on `.132`.** Step 12 added a localization entry
for all 197 codes. It was committed as `d975fd9`, deployed, and then measured. **It does not make the
message reach the client**, and the reason invalidates the model the whole step was built on.

## What was measured

Two refusals on `.132`, same session, same terminal, straight after the deploy:

| Endpoint | Exception type | Code | Message the client received |
|---|---|---|---|
| `GET /api/payment/{ref}/status` | `UserFriendlyException` | `PAYMENT_NOT_FOUND` | **"Payment not found."** |
| `GET /api/payment/last-bill-fatourati` | `BusinessException` | `AGGREGATOR_TOKEN_NOT_FOUND` | "An internal error occurred during your request!" |

Both codes have an entry in `en.json`. The new entry is verifiably inside the deployed assembly
(`strings` on `CMIBills.Payment.Contracts.dll` in the running container finds
`"Aggregator token not found"`). The second throw site is the only one for that code and it passes a
message that resolves: `_localizer["Aggregator:TokenNotFound", …]`, and that key exists.

So the entry is present, the message is resolvable, and the client still gets the generic string.

## The mechanism

**`UserFriendlyException` messages reach the client. `BusinessException` messages do not.** The first
implements `IUserFriendlyException`, which ABP's converter sends verbatim. The second does not, so
under `SendExceptionsDetailsToClients = false` its message is replaced.

Code-based localization is supposed to rescue exactly that case, and it cannot here.
`AbpExceptionLocalizationOptions.MapCodeNamespace` keys on the **namespace prefix of the error code**,
the part before the first `:`. Payment configures
`MapCodeNamespace("Payments", typeof(PaymentResource))` — but its codes are `PAYMENT_NOT_FOUND`,
`AGGREGATOR_TOKEN_NOT_FOUND`, with **no colon and therefore no namespace**. Nothing matches, so ABP
never looks in the resource, and the 197 entries are never consulted.

The one case that appeared to work was a `UserFriendlyException` all along. It behaved identically
before the change.

## What this means

The entries are inert for `BusinessException`, which is the large majority of this platform's
refusals. They are harmless — an unused resource key costs nothing — and they become live the moment
the namespace problem is solved. But **step 12 as committed does not close the finding in §L2.**

## The options, none of them small

1. **Rename the codes to `Payments:NotFound` style.** Code-based localization then works as designed
   and the existing `MapCodeNamespace` already matches. It changes every error code on the wire — the
   one thing every client branches on. A contract break on the scale of the thing this audit exists to
   fix.
2. **Throw `UserFriendlyException` where the message is meant for a human.** No contract change, no
   renaming: the code stays, the message starts arriving. It is a mechanical edit across ~200 throw
   sites, and it needs a rule for which refusals are user-facing and which are not — because
   `UserFriendlyException` says "show this to a person", and that is a real distinction worth making
   deliberately rather than globally.
3. **Put the message in `data` instead.** Leave ABP's message alone and return the text in a field of
   our own, which the F-54 envelope already has room for. The client reads `data.reason` rather than
   `message`. Smallest change to the throw sites, but it invents a second message channel beside the
   one HTTP already has.

Option 2 is the one I would put to the requester first: it keeps the codes, keeps F-19, and the
distinction it forces — is this refusal meant for a person? — is one this codebase should be making
anyway.

---

## L6 — RESOLVED for POSAuthentication, 2026-09-14

**L6 generalised from Payment. The three services were in three different states, and one of them was
broken by a single token.**

| | payment | merchantconfiguration | posauthentication |
|---|---:|---:|---:|
| registered namespace | `Payments` | `MerchantConfiguration` | `POSAuthentication` |
| codes with a colon | **0** | 8 of 20 | **34 of 64** |
| prefix matches the registration | 0 | 8 | **0 — every one is `POSAuth:`** |

`MapCodeNamespace("POSAuthentication", …)` was registered while every code the service declares is
prefixed `POSAuth:`. ABP matches the segment **before the first colon**, so the mapping never fired
and ~30 correctly-namespaced codes rendered the generic string. A whole service silently
un-localized by one token, and nothing failed.

**Fixed in the registration, not the codes.** The codes are the wire contract and are pinned verbatim
by the Epic 3 characterization tests precisely so they cannot drift; the registration string is
internal. One line.

That was only half the mechanism — a matched namespace still needs the entry. 23 `POSAuth:Terminal:*`
codes had none, including the three added this week, so they still rendered the generic string after
the fix. All 23 now have a message written for the person who has to act on it.

**`ErrorCodeNamespaceRegistrationTests` stops this recurring.** It derives the expected prefix *from
the codes* by reflection rather than restating it, so renaming either side without the other goes red,
and a second test fails on any colon-namespaced code without an entry.

### Corrected by the verification pass

An earlier draft of this analysis claimed MerchantConfiguration was a pre-existing working
reference implementation of option (a) that L6 had overlooked. **It is not.** At `HEAD~1` only **2**
of those 8 codes had an entry; the other 6 were added by the step-12 commit L6 itself declares inert
— they worked *because their code shape was already right*. A 2-code precedent, not an 8-code one.
MC's surface is also mixed, still emitting non-namespaced codes (`FATOURATI_SYSTEM_KEY_ALREADY_EXISTS`,
`TERMINAL_NOT_FOUND`) and some arg-inverted throws. And 13 of its 21 codes leave only as gRPC
trailers, where ABP exception localization never runs at all.

### Still open — Payment

106 codes, **zero** colons. That is the genuine trade-off L6 identified and it is untouched here:
renaming them is a wire-contract change for every client that branches on the current strings. The
POSAuth fix cost one line because its codes were already shaped correctly; Payment's are not, so it
needs a decision rather than a fix. Recorded, not guessed at.
