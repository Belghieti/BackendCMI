# Plan — MerchantConfiguration derives the Fatourati `AquereurID` (S1.2 parity)

**Spec:** [spec.md](./spec.md) · **Branch:** `feature/mc-aquereurid-derivation` off `dev` · **Target:** dev → same image set → CMI TEST → QA → PROD

**Blocked on one answer:** concern 1 — log-and-derive (this plan's default) or reject. Everything below is written for
log-and-derive behind `MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch` (default `false`),
matching Payment; flipping the answer changes step 8's default, not the steps.

## Step 0 — before any code: find out who this will refuse

The change makes the catalogue ask for the key row of the terminal's *actual* owner. Any terminal whose sent
`operatorCode` differs from its PDV's parent starts hitting a different row. Run this on **each** environment and keep
the output with the change folder:

```sql
-- terminals whose PDV owner differs from an operator that has key rows (the ones at risk)
select t."ExternalTerminalId", a_pdv."Code" as pdv_code, a_op."Code" as derived_operator,
       (select count(*) from "FatouratiSystemKeys" k where k."AquereurID" = a_op."Code" and k."IsActive") as key_rows
from   "Terminals" t
join   "PointsOfServices" p on p."ActorId" = t."PdvId"
join   "Actors" a_pdv on a_pdv."Id" = t."PdvId"
join   "Actors" a_op  on a_op."Id"  = p."ParentActorId"
where  t."IsDeleted" = false
order  by key_rows, 1;
```

A terminal whose `derived_operator` has **0 key rows** will start failing at the key store — that is the list the key
owner must provision before the deploy, and the reason this step comes first.

## Files to change — in order

| # | File(s) | Change | Proof |
|---|---|---|---|
| 1 | `MerchantConfiguration/Services/Authorization/IOwningOperatorResolver.cs` + `OwningOperatorResolver.cs` (new) | `Task<OwningOperator> ResolveAsync(string terminalCode, string? declaredOperatorCode, string flow)`: terminal → `PdvId` → `GetPdvByActorIdAsync` → `ParentActorId` → `Actors.Code`. Compares the declared code, logs `S1.2 mismatch` with the correlation id, returns the derived one. Refuses an unknown terminal / missing PDV / missing parent with the existing `TerminalNotFound` / a new `PDV_OWNER_NOT_RESOLVED` code. | step 6 tests |
| 2 | `MerchantConfiguration.Contracts/Consts` or `MerchantConfigurationDomainErrorCodes` | `OperatorCodeMismatch`, `PdvOwnerNotResolved` | builds |
| 3 | `Services/Authorization/MerchantConfigurationHttpStatusCodes.cs` | both codes → 400 (a caller can fix the request; not an authorization verdict) | MenuTests |
| 4 | `Services/Billers/BillersAppService.Extended.cs:182` | resolve **after** the existing host + GUID checks; pass the derived code into the mapper | MenuTests |
| 5 | `Services/Bills/BillsAppService.Extended.cs:390` | same | MenuTests |
| 6 | `Services/Forms/FormsAppService.Extended.cs:92` | **gains** the terminal lookup + the same checks, then resolves | MenuTests |
| 7 | `HttpCommunications/Fatourati/Helpers/FatouratiRequestMapper.cs:21,37,54` | `AquereurID` becomes a required argument — `ToGetBillersRequest(input, aquereurId)` — so the mapper can never lift it out of the request body again (the same shape Payment's `MapImpayesToFatouratiRequest` took in S1.2) | MenuTests |
| 8 | `MerchantConfiguration.Contracts/.../{GetBillersWithPaginationRequest,GetBillsWithPaginationRequest,FormsRequest}.cs` | `[Obsolete]` on `OperatorCode` with Payment's wording; XML doc says derived-and-ignored | builds |
| 9 | `CMIBillsMerchantConfigurationModule.cs` + `appsettings.json` | bind `MultiMerchant:RejectDeprecatedOperatorCodeMismatch` (default `false`) | MenuTests |
| 10 | `MenuTests/Fatourati/OwningOperatorDerivationTests.cs` (new) | the spec's matrix, incl. the flag both ways and the E8/S8.3 ordering | `dotnet test` green |
| 11 | `MenuTests/.../OperatorDerivationParityTests.cs` (new) | same terminal fixture → Payment's rule and MC's resolver agree | green |
| 12 | `tests/postman/build-integration-suite.py` | folder 2 sends a deliberately wrong `operatorCode` like folder 3 already does; asserts success and no `FATOURATI_SYSTEM_KEY_NOT_FOUND` | newman on `.132` |
| 13 | `Documentation/docs/architecture/adrs/002-…` sibling or an ADR-003 note | record that ADR-006's rule now binds both services | review |

## Tests that must pass
- [ ] `dotnet test services/merchantconfiguration/CMIBills.MerchantConfiguration.MenuTests` (291 + new)
- [ ] `dotnet test services/payment/CMIBills.Payment.Tests` (652, regression guard — Payment is untouched)
- [ ] Integration suite folders 0–3, 6, 8 green on `.132`
- [ ] `<aquereurID>` grep on both containers shows the **same** code for one terminal's impayés and its catalogue

## Data / env steps
1. Step 0's query on `.132`, then on CMI TEST / QA / PROD (read-only, needs the go-ahead per environment).
2. Key owner provisions rows for any derived operator that has none — **before** the image is promoted.
3. Deploy MC only (Payment is untouched) or fold into the next image set — requester's call.

## Rollback
Redeploy the previous MerchantConfiguration image; the flag defaults to log-and-derive so nothing else needs undoing.
No schema, no data to revert. Trigger: `FATOURATI_SYSTEM_KEY_NOT_FOUND` appearing on catalogue calls that worked before.

## Human gates
- [ ] concern 1 answered (mismatch policy) — blocks step 1
- [ ] step 0's output reviewed with the key owner — blocks the deploy
- [ ] go-ahead before any CMI-environment query or deploy (name host + container)
- [ ] go-ahead before `git push`
