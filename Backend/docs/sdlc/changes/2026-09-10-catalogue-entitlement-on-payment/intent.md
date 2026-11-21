# Intent — A payment must be for a bill the actor is entitled to, not merely one that exists

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-10 |
| **Change folder** | `docs/sdlc/changes/2026-09-10-catalogue-entitlement-on-payment/` |
| **Status** | **BUILT + DEPLOYED, ENFORCING** (2026-09-15) - `RejectUnentitledBill = true`, refusal proven live on .132 |
| **Pattern sweep** | [pattern-sweep.md](./pattern-sweep.md) — **14 instances of this shape, and the reported one is not the worst.** Four are reachable authorization defects on live routes; one is privilege escalation. Read the sweep before scoping this intent. |

## Raw request (unedited)

> sommething i just relize on a fix that we did in the aquireur id that we pass the derived one but the
> idea man is that we neeed to compare if equal we go if not we reject its avalidation error and this
> wher its come my next intenet that need the validation to happen man in the push mode in the intiate
> we dont test that the creances and creancier actually allwed for that tpe or pdv or whatever we just
> test taht it exist and the db and that the bill linked to teh billers

## First point: the AquereurID compare-and-reject already exists

It is built and it is switched off. `OwningOperatorResolver` compares the declared `OperatorCode`
against the operator derived from the terminal's PDV, and the behaviour on disagreement is a per-node
switch:

```
MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch
```

`false`, the default and what every deployed node runs, logs the disagreement as S1.4 and transacts
with the derived merchant. `true` refuses with `MerchantConfiguration:Terminal:OperatorCodeMismatch`,
mapped to HTTP 400. Payment carries the mirror of both, `PAYMENT_OPERATOR_CODE_MISMATCH`, also 400.

So there is no code to write for this. **It is a decision about whether to flip the flag**, and the
reason it shipped off was deliberate: turning it on refuses requests that deployed TPE apps are
sending today, since they still populate the field. The switch decides whether a disagreeing caller
is *told*; it never decides which merchant is transacted with, and the derived one always wins either
way. Worth scheduling as its own small change, with the client-side field removal ahead of it.

## Second point: the real gap, and it is wider than described

**A payment names a biller and a bill. Nothing checks the actor is allowed to sell them.**

`InitiatePaymentAsync` (`PaymentsAppService.Extended.cs:967`, the aggregator push flow) validates:

| Check | Line |
|---|---|
| the biller code resolves to a row | `:1036-1044` |
| the bill code resolves to a row | `:1047-1055` |
| the terminal belongs to the named PDV | `:1072-1080` |
| the bill belongs to the named biller | `:1083-1090` |
| the serial matches the box | `:1064-1070` |

Every one of those is an existence or a referential-integrity check. **None of them asks whether this
terminal's merchant is entitled to that bill.**

`DeclarePaymentAsync` (`:2490`, the declarative TPE flow) is weaker still: it checks the biller
exists, the bill exists, and a form exists (`:2555-2575`). It does not even check that the bill
belongs to the biller, which initiate does.

### Why that is a hole rather than an omission

The entitlement mechanism exists and is enforced — but only on the **read** path.
`BillsAppService.Extended.cs:202-232` resolves the terminal's `BillGroupId`, falls back to its PDV's,
and returns only the bills in that group. So the catalogue a terminal can *see* is correctly scoped.

The payment path then accepts a biller code and a bill code as free input and never consults the
group. **Entitlement is enforced by filtering what you are shown, and never re-checked on what you
submit.** That treats the catalogue as an authorization boundary when it is only a convenience: any
caller that knows a biller and bill code pair can pay it against any terminal, whatever bill group
that terminal's merchant is assigned.

### How much this matters, honestly

Less on the push flow than it first looks, and more on the declarative one.

Push is `[Authorize("CmiPayment")]`, a server-to-server call from the CMI aggregator with no terminal
or user token. The caller is trusted infrastructure, not a device, so this is not an open door for an
attacker with a terminal. It is still an unvalidated boundary: a bug or a bad mapping on the
aggregator side produces a payment booked against a merchant that never offered that bill, and
nothing here would catch it.

Declarative is `[POSAuthorize]` and reachable from a terminal. That one deserves the closer look.

Neither is a reported incident. This is a gap found by reading, and it should be sized before it is
scheduled.

## Questions to settle before a spec

1. **What is the rule, exactly?** "The bill is in the bill group resolved for this terminal, nearest
   wins Terminal then PDV" is the obvious candidate because it mirrors the catalogue. Confirm that is
   the intended entitlement model and not something looser, such as any bill under the same operator.
2. **What happens when a terminal has no bill group at all?** The catalogue path tolerates it and
   falls back to the PDV, then returns nothing. Refusing every payment for such a terminal would be a
   behaviour change on live data, so the live distribution of `BillGroupId` needs checking first.
3. **Does the push flow get the same rule as the TPE flows?** The aggregator may legitimately push
   payments the terminal's own catalogue does not list. If so the rule differs by flow and that has to
   be written down rather than assumed.
4. **Reject, or log first?** The same shape as S1.4. Given the deployed-client risk, landing it as a
   logged comparison and flipping to refusal once the logs are clean is the pattern this repo already
   uses, and it worked.

## Known constraints

- No schema change expected. `BillGroupId` already exists on both the terminal and the PDV.
- The check needs the group, which lives in MerchantConfiguration, so this is another gRPC round trip
  on the payment path unless the existing bill lookup can return the group alongside.
- 0 regression, and a test that fails without the change.
- Both flows touch live payment paths, so a data survey comes before any refusal is turned on.

## Out of scope

- Removing the deprecated `OperatorCode` from the TPE request DTOs. Related, and the prerequisite for
  flipping the S1.4 flag, but its own change.
- The missing bill-to-biller check in `DeclarePaymentAsync`. Cheap and worth doing, but it is a
  referential check like the others, not an entitlement one, and mixing them would blur what this
  change is about.

---

# BUILT — 2026-09-14

Full gate **1 620 passed**, 2 pre-existing `AdministrationService` failures. Six new tests, the check
mutation-proven: forcing entitlement to always-true fails three of them and only those.

## The four questions, answered by the data

A survey replayed the proposed rule over all **4 108** payments on `.132`:

| Verdict | Payments | Share |
|---|---|---|
| Entitled — would pass | 2 603 | 63.4% |
| **Terminal has no bill group at all** | 1 299 | **31.6%** |
| **Not entitled — a strict check refuses** | 206 | **5.0%** |

And **every declarative payment ever taken — 46 of 46 — would be refused.** 13 of 17 live terminals
name no bill group at terminal or PDV level.

**Q1, the rule:** the bill is in the group resolved for this terminal, nearest wins Terminal then PDV
— the catalogue's own order, so the two cannot drift.

**Q2, no bill group at all:** a distinct outcome, `NoCatalogue`, logged and **allowed**. On this data
refusing it would be a configuration rollout wearing the costume of a security control.

**Q3, same rule for push and declarative:** yes, same rule, same helper. The flows differ in the
`flow` label on the log line and nothing else.

**Q4, reject or log first:** **log first.** The switch is `Payment:Entitlement:RejectUnentitledBill`,
default `false` — the same shape as the S1.4 operator-code mismatch this repo already landed
successfully. The decision is reached and logged identically either way, so flipping the flag changes
nothing about what was observed. Strict on day one would refuse up to 37% of traffic.

## What shipped

| Change | Where |
|---|---|
| `CheckBillEntitlement` RPC | `merchantconfig.proto` ×4 copies |
| `IsBillInGroupAsync` + interface | `EfCoreBillGroupRepository.Extended.cs` |
| gRPC handler | `MerchantConfigGrpcService.cs` |
| `IsBillEntitledAsync`, fails **open** | Payment's `MerchantConfigService.cs` |
| `BillEntitlement` enum, `EvaluateBillEntitlementAsync`, `EnforceBillEntitlementAsync` | `PaymentsAppService.Extended.cs` |
| Wired into **push** (`InitiatePaymentAsync`) and **declarative** (`DeclarePaymentAsync`) | same |
| `PAYMENT_BILL_NOT_ENTITLED` → **403** + en/fr/ar | contracts |
| 6 tests | `BillEntitlementTests.cs` |

## Three judgements worth challenging

**The membership check matches on bill CODE or bill ID — deliberately a superset of the catalogue.**
The catalogue joins `BillGroups.BillId` to `Bills.Id`, and that join is known to miss when a `BillId`
was written with the wrong GUID byte order, silently dropping the bill. Inheriting that here would
*refuse a payment* for a bill genuinely in the group. A refusal check should err towards permitting:
never refuse what the operator can legitimately see.

**The lookup fails OPEN.** A MerchantConfiguration hiccup must not become a payment outage. That
inverts the house default and is the one place it is the safer error, since this check refuses money
and is new. Logged as `BILL_ENTITLEMENT_UNRESOLVED`.

**403, not 400.** The request is well formed and the bill exists; the caller simply is not entitled.
A 400 sends an integrator hunting a malformed field that is not there.

## Next

Watch `BILL_ENTITLEMENT_REFUSED` and `BILL_ENTITLEMENT_NO_CATALOGUE`. Flipping the switch is a
one-line config change once those are clean — and the 46 declarative payments say they are not yet.
Still out of scope, as the intent set out: removing the deprecated `OperatorCode` from TPE DTOs, and
the missing bill-to-biller check in `DeclarePaymentAsync`.

## Sweep — every payment path that carries a bill code

The first cut wired push and declarative and **silently missed both EXTRACTIVE paths**. A rule
enforceable on two flows and bypassable on a third is not a rule, and the survey had already found
20 live extractive payments a strict check refuses, so the gap was real rather than theoretical.

Swept by reading the DTOs rather than by memory — four request types carry a bill code:

| Entry point | Flow | DTO | State |
|---|---|---|---|
| `InitiatePaymentAsync` | TPE_PUSH | `InitiatePaymentDto` (`CreanceId`) | gated |
| `GetFatouratiImpaysAsync` | EXTRACTIVE consultation | `GetFatouratiImpayesRequest` | **gated — was missing** |
| `CreatePaymentAsync` | EXTRACTIVE payment | `CreatePaymentRequest` | **gated — was missing** |
| `DeclarePaymentAsync` | DECLARATIVE | `DeclarePaymentRequest` | gated |
| `CancelPaymentAsync` | push cancel | `PushCancelRequestDto` | **exempt, with reason** |

The consultation is gated **before** the Fatourati round trip, not after: a consultation for a bill
the merchant may not sell still reaches the biller as that merchant, and the answer discloses whether
the bill exists and what is owed.

**Cancellation is exempt and should stay exempt.** It undoes a payment that already happened, so
entitlement was decided when it was created. Gating it would trap money — a payment taken before this
rule, or under a bill group that has since changed, could never be cancelled, which is strictly worse
than allowing the cancel.

### The gate that stops this reopening

`BillEntitlementCoverageTests` reads the DTOs by reflection and brace-matches each entry point's body
in the source. Add a payment request carrying a bill code and it goes red until that flow calls the
check or is added to `Exempt` with a reason. **Mutation-proven:** deleting the extractive-create call
turns it red.

Two bugs in the gate itself, both found by running it rather than reading it: anchoring the repo walk
on a folder named `services` matched the test project's own `Services` directory (Windows paths are
case-insensitive), and matching a bare `MethodName(` matched call sites and `<see cref>` references
instead of the declaration, reporting two gated flows as ungated. It now anchors on the target file
and on the method signature.
