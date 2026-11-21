# Spec — MerchantConfiguration derives the Fatourati `AquereurID` from the terminal's PDV

**Intent:** [intent.md](./intent.md) · **Status:** in review — one binding question open (mismatch policy)

## Approach — and why over the obvious alternative

MerchantConfiguration's three catalogue endpoints resolve the merchant the way Payment already does (ADR-006):
**`terminalCode → Terminal.PdvId → PointsOfServices.ParentActorId → Actors.Code`**, and that derived code is what goes out as
`AquereurID` and what selects the MAC signing secret. The `OperatorCode` on the query string is **read only to be compared**,
logged on mismatch, and never transacted with — the S1.4 shape, so a deployed TPE that keeps sending it does not break.

One new collaborator does the resolution for all three services — an `IOwningOperatorResolver` in
`Services/Authorization/` next to the conditional-auth enforcer, because the pieces are already local: `BillersAppService`
and `BillsAppService` load the terminal (`_posAuthenticationService.GetTerminalByCodeAsync`) for the host check they
already perform, and `BillsAppService.Extended.cs:234-260` already walks `pdv.ParentActorId` through
`_pointsOfServicesAppService.GetPdvByActorIdAsync`. The resolver reuses exactly those calls and adds the
`Actors` lookup that turns the parent id into a code.

**Why not copy Payment's `ResolveOwningOperatorAsync`.** It lives in `PaymentsAppService.Extended.cs:167` and is bound to
Payment's gRPC DTOs and its localizer; lifting it would be a third hand-written copy of a rule — the failure mode this
codebase has now hit twice (two auth enforcers, three `modeID` conventions). The *rule* is shared and written down in
ADR-006; the *implementation* is per-service because the data access is per-service. What makes them agree is the
contract test below, not shared code.

**Why the derivation belongs after the existing checks.** `TerminalRoleRules.IsHost` (E8/S8.3) already refuses a box, and
`[RequireActorAccess]` already refuses every terminal id but the caller's own. The resolver runs on the terminal row those
checks validated, so a box never resolves a merchant and a terminal cannot name another terminal's operator.

## Interfaces / contracts affected

| Contract | Kind | Change | Compatible? |
|---|---|---|---|
| `GetBillersWithPaginationRequest.OperatorCode`, `GetBillsWithPaginationRequest.OperatorCode`, `FormsRequest.OperatorCode` | TPE REST contract | still `[Required]`, still accepted, **no longer trusted**; `[Obsolete]` with the same wording Payment's DTOs carry ("REMOVED IN RELEASE v1.1.0") | additive — a client that keeps sending it is unaffected |
| Outbound Fatourati `<aquereurID>` on billers / bills / forms | SOAP | the **derived** operator instead of the query value | **behavioural** — see data |
| MAC key triplet on those three requests | behaviour | `(derived aquereur, TypeCanal, InternalPaymentMethod)` — same first element Payment already uses | **behavioural**, and the point of the change |
| `MerchantConfigurationDomainErrorCodes` (+ HTTP map) | code | `MERCHANTCONFIGURATION_OPERATOR_CODE_MISMATCH` → 400, raised **only** when the reject flag is on | additive |
| `MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch` | config | new, default **false** (log-and-derive) — same name and default as Payment's | additive |
| `IOwningOperatorResolver` | internal | new | additive |

**Blast radius.** Three call sites (`BillersAppService.Extended.cs:182`, `BillsAppService.Extended.cs:390`,
`FormsAppService.Extended.cs:92`) and the mapper's three `AquereurID = input.OperatorCode` lines
(`MC FatouratiRequestMapper.cs:21,37,54` — post-ADR-002 line numbers). `FormsAppService` has **no terminal lookup today**
and gains one. No other MerchantConfiguration code reads `OperatorCode` (grep: those are the only hits).

## Data & environments

- **Schema:** none. The derivation reads `Terminals.PdvId`, `PointsOfServices.ParentActorId`, `Actors.Code` — all present
  on both providers.
- **Key rows:** the whole point — the catalogue starts asking for the *same* `FatouratiSystemKeys` row Payment asks for.
  On `.132` the SoftPOS test PDV `1800000003` belongs to operator **789**, which now has `789/9/{1,3,4}`. **Any environment
  where a TPE has been sending an operator code that is not its PDV's owner needs that owner's key rows before this
  deploys** — otherwise the catalogue starts answering `FATOURATI_SYSTEM_KEY_NOT_FOUND` where it used to work. This is the
  one real rollout risk and the reason for the pre-deploy query in the plan.
- **Caches:** `FatouratiSecretKey` is keyed by the triplet, so a new aquereur is a new key — nothing to clear.

## Open concerns

1. **Mismatch policy — binding, needed before code.** Log-and-derive (Payment's default) or reject with a 400 code? The
   plan is written for log-and-derive behind the same flag, so the answer changes a default, not the design.
2. **Fleets that legitimately send another operator.** If any TPE population is provisioned to read a catalogue under an
   operator that is not its PDV's parent, this change refuses them at the key store. The pre-deploy query in the plan
   (`compare each terminal's sent operator against its PDV owner`) is what turns that from a surprise into a list.
3. **`FormsAppService` gains a terminal lookup**, so a forms call for an unknown terminal now fails where it previously
   proceeded with the client's operator. That is the intended direction, but it is a new refusal on that endpoint.

## Rejected alternatives

| Alternative | Why rejected |
|---|---|
| Keep trusting `OperatorCode`, document it | It is the merchant identity *and* the key selector: a terminal can make the service sign as any merchant with a key row. Payment closed exactly this in Epic 1. |
| Reject immediately (no compare-and-log window) | A deployed TPE sending a stale value would break on deploy with no telemetry about how many do. The window costs one release and produces the list. |
| Derive in `FatouratiRequestMapper` | The mapper is pure and static; resolution needs the terminal, the PDV and the actor. Keeping I/O out of it is why the modeID change was reviewable. |
| Copy Payment's resolver method | Third copy of one rule — the pattern that produced the two auth enforcers and three `modeID` conventions. |

## Test strategy (0 regression)

- **MenuTests** (MC's live suite): the resolver returns the PDV owner for a standalone terminal; a HOST terminal is
  refused *before* resolution (E8/S8.3 order preserved); an unknown terminal is refused; a mismatching `OperatorCode`
  is **logged and ignored** with the flag off, and **rejected 400** with it on; the three request builders carry the
  derived code; the MAC helper resolves the key with it.
- **Contract test** pinning the two services to the same rule: same terminal fixture, Payment's derivation and MC's
  resolver produce the same operator code. This is what keeps two implementations honest.
- **Integration suite** (`tests/postman/cmibills-integration.postman_collection.json`): folder 2 already sends
  `operatorCode` and folder 3 already sends a deliberately wrong one (`"000"`) on impayés to prove Payment ignores it —
  extend that to billers / bills / forms, asserting the call still succeeds and never answers
  `FATOURATI_SYSTEM_KEY_NOT_FOUND`.
- **Wire evidence on `.132`:** `grep -oE '<aquereurID[^>]*>[^<]*'` on both containers' logs shows the *same* code for a
  terminal's impayés and its catalogue — today they can differ, which is the defect in one line.

## Sign-off

| Who | Role | When | Decision |
|---|---|---|---|
| Ibrahim Lamrabet | requester / backend lead | | concern 1 (mismatch policy) |
| CMI key owner | `FatouratiSystemKeys` rows per aquereur on TEST/QA/PROD | | concern 2 |

---

# PROVEN LIVE — 2026-09-15

> "for the acureirire id derviations we said that we gonna compare the configured operateur with the
> one passed in params i guess so go 4"

**It is built, deployed and firing.** Exercised deliberately against `.132` rather than inferred: a
`GET /api/merchantconfiguration/extractive/billers` for terminal `18000003` with
`operatorCode=000000` produced

```
[WRN] S1.4: the deprecated OperatorCode disagrees with the operator derived from the terminal's PDV.
      Declared=000000 Derived=789 TerminalId=3a1e0131-… Flow=billers
```

The derived operator is **789**, which is the correct owner of PDV `1800000003`. The declared value
was logged and **not transacted with**. The same call with the correct code logged nothing, so
agreement is silent — exactly the S1.4 shape.

## The one thing still open: whether it REFUSES

`MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch` is still `false`, so a
disagreement is logged and the derived merchant wins. Flipping it to `true` makes the disagreement a
400.

**That flip cannot be justified by measurement on `.132`, and it would be dishonest to claim
otherwise.** Over 16 hours the environment served 572 HTTP requests to MerchantConfiguration and
**zero** of them touched the operator-comparison paths — all of that traffic was this session's own
testing. Zero mismatches out of zero relevant requests is not evidence of agreement; it is absence of
traffic. The same mistake was nearly made earlier in this session by measuring immediately after a
container restart.

So the flip is a judgement call about deployed TPEs, not a data question. What *is* now certain:
the comparison works, the derivation is correct, and turning it on would refuse precisely the
requests that carry a disagreeing code.
