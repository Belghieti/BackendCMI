# Plan — `pdvCode` on payments + terminal sessions list

Items **A** and **C** only. **B** held pending the backoffice dev's answer (intent, open question 1).

## Files to change — in order

### A · `pdvCode` on payments (service: Payment)

1. `Contracts/Services/Dtos/Payments/PaymentDto.Extended.cs` — `+ public string? PdvCode`.
   The Suite base (`PaymentDtoBase`) is **not** touched; the field goes in the hand-written partial,
   per AGENTS.md §8.2.
2. `Contracts/Services/Dtos/Payments/GetPaymentsInput.Extended.cs` — `+ public string? PdvCode`.
   Same reason.
3. `Data/Payments/IPaymentRepository.cs` — `+ string? pdvCode = null` on `GetListAsync` and
   `GetCountAsync`. **Defaulted**, so no existing call site changes.
4. `Data/Payments/EfCorePaymentRepository.cs` — thread the parameter into the shared filter builder
   (`ApplyFilter` or equivalent): `.WhereIf(!string.IsNullOrWhiteSpace(pdvCode), x => x.PdvCode == pdvCode)`.
   Exact match, not `Contains` — a PDV code is an identifier, and the neighbouring `OperatorCode`
   filter is already exact.
5. `Services/Payments/PaymentsAppService*.cs` — pass `input.PdvCode` through to both repository calls
   in `GetListAsync`.
6. Mapping: none. `CreateMap<Payment, PaymentDto>()` is convention-based and the names match.

### C · sessions list (service: POSAuthentication)

7. `Contracts/Services/Dtos/Authentication/TerminalSessionDto.cs` — **new**. Explicit field list; no
   `Token`, no `Claims`, no `Metadata`, no `HardwareFingerprint`.
8. `Services/Authentication/TPEAuthenticationAppService.Extended.cs` — `+ GetActiveSessionsAsync(Guid)`
   marked `[RemoteService(false)]`, projecting `SessionTokenService.GetActiveTokensForTerminalAsync`.
   De-exposed so there is no second, ungated HTTP surface; **no `[Authorize]` on the method** — that
   attribute is evaluated on in-process calls too and is the shape that caused three defects today.
9. `Contracts/Services/Authentication/ITPEAuthenticationAppService.cs` — declare it.
10. `Controllers/TPEAuthenticationController.cs` — `+ GET {terminalId}/sessions`, carrying
    `[Authorize(POSAuthenticationPermissions.Terminals.Default)]` and
    `[RequireActorAccess]`. The gate lives here, on the HTTP surface, and only here.

### Tests

11. `CMIBills.Payment.Tests/.../PdvCodeExposureTests.cs` — new.
12. `CMIBills.POSAuthentication.Tests/.../TerminalSessionProjectionTests.cs` — new.
13. `tests/postman/build-backoffice-ecarts.py` + generated collection — new.

## Tests that must pass

- `dotnet test services/payment/CMIBills.Payment.Tests` — was **684** green before this change.
- `dotnet test services/posauthentication/CMIBills.POSAuthentication.Tests` — was **523** green.
- `dotnet test services/merchantconfiguration/CMIBills.MerchantConfiguration.MenuTests` — **339**,
  untouched by this change; run as the blast-radius check because Payment and MC share a database.
- New: `pdvCode` reaches the DTO; the filter narrows on an exact code; a null filter changes nothing.
- New, and the one that matters: **the session DTO can never carry the token** — asserted by
  reflecting over `TerminalSessionDto`'s properties and failing on any name matching
  `token|secret|claim|fingerprint`, so a later field addition cannot reintroduce it.

## Data / env steps (order matters)

None. No migration, no data script, no cache to clear. `Payments.PdvCode` is already populated
(4 109 / 4 110) and sessions live in Redis with their existing lifetime.

Deploy order on `.132`: Payment first, then POSAuthentication. They are independent; doing Payment
first means the backoffice can start on the transactions screens while the second image builds.

## Rollback procedure

Both changes are additive, so rollback is a redeploy of the previous image — no data to undo.

```
# Payment           (image before this change)
docker --context cmibills-tcp run -d --name cmibills_payment ... <previous image id>
# POSAuthentication (same shape)
```

Capture both image ids with `docker inspect -f '{{.Image}}' <container>` **before** deploying, the way
today's three deployments did. A rollback of A alone is safe even if the backoffice has started
sending `PdvCode`: an unknown query parameter is ignored by ASP.NET Core model binding, so the filter
silently stops narrowing rather than erroring.

## Human gates in this plan

| gate | status |
|---|---|
| Spec sign-off before code | requested in `spec.md`; items A and C carry no open question, B is held |
| Auth / secrets / money | **not crossed by A.** Crossed by C — it publishes session metadata, so the projection excluding the token is the control, and the gate sits on the controller |
| DB migration or data script | none |
| Push outside the machine | `git push` at the end, on explicit ask only |
| Run against a CMI environment | none — `.132` only |
| Deploy / promotion | `.132` deploy on explicit ask |

## Known limitation carried forward, not fixed here

`GetActiveTokensForTerminalAsync` swallows every exception and returns an empty list. A cache failure
therefore reads as "this terminal has no sessions" — the same misleading-empty shape that produced
three defects today. Out of scope for this change (it is the session service's contract, shared with
the revoke path), but it means the new screen can show "no sessions" for a reason that is not "no
sessions". Worth its own intent.
