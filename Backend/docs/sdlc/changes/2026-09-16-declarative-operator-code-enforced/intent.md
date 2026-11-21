# Intent — the declared operator code is compared, and can now be refused

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-16 |
| **Status** | **BUILT** — mechanism shipped, refusal switch **OFF** by default (see Measurement) |

## Raw request (unedited)

> i m still missing some intents reggading the declarative flow man the in the declare payment the
> operator code isn't chief that belong to the toe man i though you covers all this in your
> validation intent man

## The requester is right, and I said otherwise

I previously reported the operator-code mismatch as covered because
`MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch` was set to `true`. That
flag is **MerchantConfiguration's**. Payment read no switch at all.

What was actually in Payment:

- `ResolveOwningOperatorAsync` **derives** the merchant from the named terminal's PDV and ignores the
  body's `OperatorCode` for that decision. That part was always right — the money has always gone to
  the merchant the terminal belongs to.
- `WarnOnDeprecatedOperatorCodeMismatch` compared the two and **only logged**, under every
  configuration.
- `PAYMENT_OPERATOR_CODE_MISMATCH` was declared, was whitelisted by `ExtractiveBillFlowController` so
  it would reach the client, and its own XML doc said it was *"raised only when
  MultiMerchant:RejectDeprecatedOperatorCodeMismatch is true"* — **and was thrown by nothing,
  anywhere in the service.**

So the code looked enforced and was not. A TPE could declare a foreign operator code on the payment
path indefinitely and never learn it was wrong. This affects **all** the derivation flows, not only
declare-payment: extractive impayés, extractive create, declare, and push all route through the same
resolver.

## What changed

`EnforceDeprecatedOperatorCodeMismatch` (renamed from `Warn…`) keeps the log exactly as it was and
then refuses when the node is configured to, with `PAYMENT_OPERATOR_CODE_MISMATCH` carrying both
values in exception data.

New per-node switch, the same name and default as MerchantConfiguration's own:

```
Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch    default false
```

The derived operator is used **either way**. The switch decides whether a disagreeing caller is
TOLD, never which merchant is transacted with.

## Measurement — why the switch ships OFF

Replayed over every payment on the dev database:

| mode | total | would be refused |
|---|---|---|
| EXTRACTIVE | 386 | **80%** |
| DECLARATIVE | 47 | **72%** |
| TPE_PUSH | 10 040 | 11% |

Turning refusal on today would reject most extractive and declarative traffic. The **mechanism** is
what was missing; enabling it is a data decision, taken once those `E1/S1.4` logs are clean. That is
the same shape the entitlement switch shipped in, and the same shape MerchantConfiguration used.

## Tests

`OperatorCodeMismatchTests` pins the invariant — refused **iff** the node is configured to refuse —
rather than a particular default, because a test that encodes the default goes red when the decision
changes rather than when the behaviour does. Also pinned: a matching code is never refused, an
**absent** code is never refused (the field is deprecated and omitting it is the direction callers
are being moved in), and the switch stays present in appsettings so it cannot silently revert to
warn-only.

`AquereurIdFlowDerivationCharacterizationTests…MismatchIsLogged…` previously asserted "and the call
still goes out" — the warn-only shape encoded as a contract. It now pins the LOG on every node and
the outbound call only on a node that does not refuse.

**Verified both ways:** with the switch temporarily ON, the refusal path throws
`PAYMENT_OPERATOR_CODE_MISMATCH` with both codes in its data.

## KNOWN — five tests assume the permissive default

With the switch ON, five existing tests fail, all for the same legitimate reason: their fixtures
deliberately supply a FOREIGN operator code to prove the derivation ignores it, which requires the
request to be **accepted**.

```
AquereurIdFlowDerivationCharacterizationTests.DeclarativeFlow_SignsAsThePdvsParentOperator_NotAsTheBodySuppliedOne
AquereurIdFlowDerivationCharacterizationTests.ExtractiveCreate_PersistsThePdvsParentOperator_NotTheBodySuppliedOne
AquereurIdFlowDerivationCharacterizationTests.Characterization_ExtractiveImpayesProxy_WithNoCallerIdentity_IsDeniedBeforeAnythingIsSigned
MultiMerchantAuditAttributionTests.DeclarativeOnABox_IsAttributedToTheMerchant
MultiMerchantAuditAttributionTests.ExtractiveConsultationOnABox_IsAttributed_EvenThoughItPersistsNothing
```

They are correct as written for a permissive node and are green on the shipping default. **Anyone
turning the switch on must rework these five first** — their fixtures need to send the DERIVED code
and assert the derivation another way. Left as-is deliberately rather than churned now, because the
switch is not being turned on in this change.

## Localization

`PAYMENT_OPERATOR_CODE_MISMATCH` had an English entry that was the code restated
("Payment operator code mismatch.") and no French or Arabic at all. Rewritten and translated; it is
terminal-facing, so `ErrorMessageCoverageTests` now demands fr/ar for it.
