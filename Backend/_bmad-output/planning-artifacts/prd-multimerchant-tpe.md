---
title: Multi-Merchant TPE
type: prd
status: final
created: 2026-08-21
updated: 2026-08-22
branch: feature/multimerchant-tpe
projectType: brownfield
domain: fintech / payment terminals
relatedDocs:
  - arch-multimerchant-tpe.md
  - epics-multimerchant-tpe.md
primaryConstraint: ZERO REGRESSION
---

# PRD — Multi-Merchant TPE

## 1. Summary

A single physical payment terminal (TPE) must serve **several merchants simultaneously**. The CMI launcher's app2app call, which today returns the terminal's serial number plus **one** `(terminalCode, pdvCode)` tuple, will return the serial plus an **array** of tuples — one per merchant hosted on that counter.

**Governing model:** one host, several hosted terminals. The host authenticates; the hosted terminals take the money.

## 2. Problem statement

CMIBills assumes one physical box equals one merchant, and that assumption is load-bearing in five places:

1. `Terminals.PdvId` is a single scalar FK — one terminal, one PDV, one parent operator.
2. The session token carries exactly one `terminal_id`, so "which merchant am I acting as" is answered implicitly by the token.
3. The TPE configuration is fetched per `terminalId` and returns exactly one `MerchantAffiliation`.
4. The ntfy push topic is keyed on the terminal's `ActorId`, and the TPE opens one WebSocket per topic. **It cannot hold one socket per merchant.** This is the constraint that determined the whole design.
5. The merchant derived from the PDV's parent operator becomes `payment.OperatorCode` → `AquereurID` → **selects the MAC signing secret**.

Point 5 is why this is not a UI feature: a wrong merchant context is a wrong signing key, which is money settling to the wrong merchant.

## 3. Goals

| # | Goal | Measure |
|---|---|---|
| G1 | One physical TPE serves N merchants concurrently | A box with 3 hosted terminals transacts against 3 distinct acquirer ids in one session |
| G2 | **Zero regression on the existing fleet** | Every standalone terminal behaves byte-identically, proven against a baseline captured before any change |
| G3 | Wrong-merchant settlement is structurally impossible | The merchant is never accepted from the client; it is derived and cross-checked against the authenticated host |
| G4 | One box, one WebSocket | Exactly one ntfy topic per host regardless of merchant count |
| G5 | Reversible until the last step | Every phase before enablement rolls back by redeploying the previous image |

## 4. Non-goals

- SoftPOS multi-merchant. SoftPOS stays single-merchant on its current login path.
- API versioning (`/api/v2/...`). None exists today; contracts change additively.
- Replacing the Actor / PDV / Operator hierarchy.
- Cashier-facing merchant-selection UX — the backend exposes the hosted terminals; the selection experience is the TPE app's scope.
- **The anonymous public-key overwrite defect** (see §10 R0). Real, live, and being fixed on its own branch in a separate workstream. This PRD depends on that fix but does not contain it.

## 5. Actors

| Actor | Role |
|---|---|
| **Back-office admin** | Provisions the host row and one hosted terminal per merchant |
| **Physical TPE** | Enrols once with the full array, authenticates once, holds one token and one WebSocket |
| **Cashier** | Selects which merchant a transaction belongs to |
| **CMI launcher (app2app)** | Supplies serial + array; **not** a source of truth — a tuple naming an unknown terminal is rejected, never created |
| **CMI Fatourati** | Receives `AquereurID` per transaction and validates the MAC computed with that merchant's secret |

## 6. Current state — reuse, don't rebuild

- Terminal → PDV → Operator hierarchy with nearest-wins config resolution in `vw_terminal_configuration2` and in C#.
- Terminal-level overrides keyed on each `Terminals.ActorId` with `ActorType = 3`.
- Per-row columns already suitable for per-merchant use: `PushModeActive`, `ExtractiveModeActive`, `DeclarativeModeActive`, `BillGroupId`.
- RSA challenge/response enrolment issuing a JWE session token.
- `RequireActorAccess` with `TerminalCallerRule.SelfOnly` / `WithinChain`.
- Redis-cached config reads keyed `GetCacheKey(terminalId)`.
- PUSH-mode payment already derives the operator server-side — the correct pattern, already in production.

## 7. Functional requirements

### Model
- **FR-01** A terminal's **role is derived, not stored**: `PdvId NOT NULL & ParentTerminalId NULL` = **Standalone**; `PdvId NULL & ParentTerminalId NULL` = **Host**; `PdvId NOT NULL & ParentTerminalId NOT NULL` = **Hosted**. A CHECK constraint makes any other combination unrepresentable.
- **FR-02** `TerminalTypes` and `IsSoftPos` are not modified. They describe hardware kind and remain orthogonal to role. A hosted terminal inherits its host's `TerminalTypeId`, read-only.
- **FR-03** A Host has no PDV and therefore no merchant. Its `PdvId` is null and its `ExternalTerminalId` is `DEV-{serial}`.
- **FR-04** A Host keeps a real `ActorId` — it is the ntfy topic and the device-level config scope. Its Actor is not linked into the merchant chain.
- **FR-05** A Hosted terminal carries an empty `SerialNumber` (the pattern SoftPOS already uses) and references exactly one Host.
- **FR-06** One host may hold at most one hosted terminal per PDV.
- **FR-07** A hosted terminal's parent must itself be a Host — no hosted-of-hosted.
- **FR-08** `PdvId`, `ExternalTerminalId` and `ParentTerminalId` are immutable after creation. Moving a merchant is delete-and-recreate.
- **FR-09** Deleting a hosted terminal removes one merchant; siblings and the host are unaffected. Deleting a host with live children is refused.
- **FR-10** Only Hosts and Standalone terminals are registered for push notifications. A hosted terminal registers none.

### Enrolment
- **FR-11** `verify-reference` accepts an optional `hosted[]` array. When absent, behaviour is byte-identical to today.
- **FR-12** Enrolment binds pre-provisioned rows. It never creates them.
- **FR-13** Enrolment is all-or-nothing: any entry failing validation rejects the whole request with zero writes.
- **FR-14** Each entry is validated with the existing `PdvId == pdv.ActorId` check plus a new `ParentTerminalId == host.Id` check.
- **FR-15** Re-enrolment is idempotent and additive. An entry disappearing from the array does not unbind it; unbinding is a back-office action.

### Authentication
- **FR-16** One RSA challenge/response per boot, against the Host.
- **FR-17** The session token carries exactly one `terminal_id` — the Host. **No token is ever issued for a hosted terminal.** No merchant list goes in the token.
- **FR-18** Because no token names a hosted terminal, the parent link must be verified **on every request**, never at token-mint time.
- **FR-19** Revoking the host's session terminates access for every merchant on the box.

### Configuration
- **FR-20** `GET /api/merchantconfiguration/terminals/{hostId}/configuration` returns the device block plus one entry per hosted terminal.
- **FR-21** Each entry reuses today's `TpeConfigurationDto` verbatim.
- **FR-22** The existing per-terminal config route is unchanged and continues to serve standalone terminals.
- **FR-23** A configuration change on a hosted terminal invalidates the host's composed cache entry.

### Payment
- **FR-24** The merchant is **derived** server-side for all three modes: `terminalCode → hosted row → PdvId → PDV.ParentActorId → Actor.Code`.
- **FR-25** Client-supplied `OperatorCode` is no longer read. Transitional: validated against the derived value and mismatches logged, then the field is removed.
- **FR-26** Every payment entry point verifies `hosted.ParentTerminalId == token.terminal_id`.
- **FR-27** A payment naming a Host is rejected.
- **FR-28** `payment.TerminalId` stores the hosted row's id.

### Notification
- **FR-29** All four push types are addressed to the Host's Actor topic.
- **FR-30** All four payloads carry `TerminalCode` and `PdvCode` — and **nothing else**. The merchant is derivable from that pair and already present in the device's config; an explicit merchant code would be a field that looks authoritative and must never be trusted on the return paths.
- **FR-31** The two return paths (MethodSelection, CancellationRequest) carry `TerminalCode` back so the server re-verifies the parent link before acting.

### History and catalogue
- **FR-32** ~~Payment history is scoped **per hosted terminal** by default. A box-wide view is separate and explicitly permissioned.~~ **RESOLVED 2026-08-25 — box-wide.** A box belongs to one commercial owner, so the merchants standing on it are not parties whose terms must be hidden from one another. `AccessibleActorScopeResolver` widens a terminal session to its hosted terminals for payment reads *and* for the payment-mode / payment-method list endpoints, and that is accepted rather than made opt-in. Revisit only if a box is ever shared by independent businesses — that would need the separately-permissioned view this FR originally described, not a narrower call site.
- **FR-33** `RetrieveLastBillFatouratiAsync` resolves against a named hosted terminal.
- **FR-34** MerchantConfiguration catalogue reads resolve their bill group from the named hosted terminal.
- **FR-35** Every audit and log write carries the hosted terminal id, or merchant-level forensics collapses to "the box".

## 8. Non-functional requirements

- **NFR-01 — ZERO REGRESSION.** Outranks every other requirement including date. A standalone terminal must behave byte-identically after every phase.
- **NFR-02** The existing suite is **not** an adequate safety net. POSAuthentication has 2 test classes; POSAuthClient has 1; no test anywhere asserts `AquereurID`. A characterization baseline is built before any production code changes.
- **NFR-03** Every phase ships a runnable Postman collection in `tests/postman/` (standing requirement REQ-06).
- **NFR-04** All schema changes are hand-written single-purpose migrations, in **both Postgres and Oracle dialects** — QA runs Oracle, and Postgres partial unique indexes do not port. `dotnet ef migrations add` is never run against MerchantConfiguration.
- **NFR-05** Every phase before enablement is rollback-safe by redeploying the previous image. The one-way step is flag-gated.
- **NFR-06** All work on `feature/multimerchant-tpe`, cut from `dev`. Nothing merges until the baseline is green on both paths.
- **NFR-07** No `[Authorize(permission)]` on any method called in-process.
- **NFR-08** Composing N configurations stays within the current latency budget — each entry is served from its own existing cache entry.

## 9. The no-regression strategy

1. **Characterization baseline first (Epic 0).** Today's behaviour recorded as executable assertions. The control group; it cannot be created after the change.
2. **The `AquereurID` oracle.** The value that selects the MAC secret has never been asserted. Written first, re-run after every phase.
3. **Dual-shape contracts.** `verify-reference` accepts both forms; all payload and proto changes are additive.
4. **Standalone is not a special case.** It is the model with no hosted rows — no second code path for the existing fleet to fall off. Migration writes nothing: every existing row is already Standalone by definition.
5. **Flag-gated one-way door.** Schema and code deploy inactive; enablement starts with one pilot device.

## 10. Risks

| # | Risk | Severity | Mitigation |
|---|---|---|---|
| R0 | **Anonymous public-key overwrite** in `verify-reference` — device impersonation. Live today | Critical | Fixed on a separate branch, **must land before enablement**. Out of scope here, tracked as a dependency |
| R1 | Client-supplied `OperatorCode` selects the MAC key — live today | Critical | Epic 1, ships before any multi-merchant capability exists |
| R2 | One topic with no merchant discriminator in the payload | Critical | FR-30, before a second merchant exists |
| R3 | History returns an empty list with HTTP 200 — silent | High | Epic 8, with a non-empty assertion |
| R4 | Cache invalidation does not fan up | High | FR-23 with a dedicated poisoning test |
| R5 | Back-office lists double-count boxes | Medium | Epic 3, count assertions in the baseline |
| R6 | Proto drift — the POSAuthClient copy already differs from the three service copies | Medium | Reconcile before adding fields |
| R7 | ntfy settings created for a hosted row → N sockets by accident | Medium | FR-10, asserted not assumed |
| R8 | Migration against the shared, drifted database, dual-dialect | High | Hand-written, additive, pre-flight audit, rehearsed rollback |

## 11. Open decisions

| # | Decision | Blocks |
|---|---|---|
| **D0** | **Does app2app return the serial number?** If yes, keep it in `verify-reference` and the imprint stays a recomputed proof. If no, the imprint becomes a bearer credential: hash at rest, unique-index, redact from logs | Epic 4 |
| **D6** | **Does the TPE app regenerate its RSA key pair on reinstall / factory reset / re-image, or persist it (e.g. Android Keystore)?** Asked of the TPE app team 2026-08-25. Does **not** block release — the failure mode is a recoverable support call, not a security hole. If it persists, back-office re-key stays a rare exception. If it regenerates, add a bulk re-key path and a field note. Note the encoding fix in `b35a876` already removed the most likely cause of volume (the same key in a different PEM spelling was being refused as a rebind). | Nothing — informational |
| ~~**D1**~~ | **CLOSED 2026-08-25 — box-wide.** History and catalogue reads resolve across the whole box. Owner's decision: a box has a single commercial owner, so there is no merchant-to-merchant confidentiality boundary to defend. Recorded in `AccessibleActorScopeResolver` and in FR-32 above. | ~~Epic 8~~ |
| D2 | Who selects the merchant at the counter — cashier, or routed by bill/biller | Epic 8 |
| D3 | Does merchant identity appear on screen and on the receipt | Epic 5 |
| D4 | Realistic N at p50/p99 — sets the config payload budget | Epic 5 |
| D5 | Who provisions — CMI staff or the counter operator | Epic 3 |

## 12. Success criteria

1. One host with three hosted terminals completes a payment against each; outbound `AquereurID` asserted as `op1`, `op2`, `op3`.
2. A payment naming a hosted terminal not on the authenticated host returns 4xx.
3. A payment naming a Host returns 4xx.
4. All three modes derive the operator server-side; no path reads a client-supplied operator.
5. All four push types for both merchants land on the single host topic carrying `TerminalCode` + `PdvCode`.
6. Payment history returns the correct rows under the chosen scoping.
7. The full characterization baseline passes unchanged against a standalone terminal.
8. Each phase's Postman collection is committed and green.
