---
title: Multi-Merchant TPE — Architecture
type: architecture
status: final
created: 2026-08-21
updated: 2026-08-22
branch: feature/multimerchant-tpe
prd: prd-multimerchant-tpe.md
---

# Architecture — Multi-Merchant TPE

## Governing principle

> **One host, several hosted terminals. The host authenticates. The hosted terminals take the money.**

The host proves its hardware identity once. Which merchant a request acts as is resolved **per request** from the tuple it names, and validated against that host. Same anchor-only, resolve-at-check rule already locked in for scoped authorization: the token carries the anchor and nothing else.

## Model

```
Terminals — existing table, ONE new column

  STANDALONE (today's fleet)   HOST (the box)            HOSTED (one merchant)
  ──────────────────────────   ───────────────────────   ──────────────────────────
  SerialNumber   real          real                      ""   (SoftPOS pattern)
  Imprint/PubKey real          real                      null
  PdvId          its merchant  NULL                      its merchant's PDV
  ParentTermId   null          null                      the host
  ActorId        topic+config  topic + device config     config overrides only
  ExternalTermId real          DEV-{serial}              CMI terminal code
  TerminalTypeId TPE|SoftPOS   TPE                       inherits host, read-only
```

**Role is derived, never stored:**

```sql
PdvId NOT NULL & ParentTerminalId NULL      → Standalone
PdvId NULL     & ParentTerminalId NULL      → Host
PdvId NOT NULL & ParentTerminalId NOT NULL  → Hosted

CHECK (  (PdvId IS NOT NULL AND ParentTerminalId IS NULL)
      OR (PdvId IS NULL     AND ParentTerminalId IS NULL)
      OR (PdvId IS NOT NULL AND ParentTerminalId IS NOT NULL) )
```

In C# a non-mapped computed property gives the code an enum to switch on, with nothing to keep in sync.

## Architecture decisions

### ADR-001 — Reuse `Terminals`; no `Device` entity

**Decision.** The box is a Terminal row playing the Host role, not a new aggregate.

**Rationale.** The ntfy topic is `UserNotificationSettings.UserId` joined on `Terminals.ActorId`; the config override scope is `ActorPaymentModes.ActorId` with `ActorType = 3`; the authorization filter keys on the terminal Actor. All three key on an **Actor**, which a terminal row already has. A Device entity would have to be promoted to an Actor — new ActorType, new gRPC create path, new position in the hierarchy walk — to recover what already exists.

**Consequences.** The view, the nearest-wins CTE, `GetCacheKey(terminalId)`, `SessionTokenService` and serial uniqueness are untouched. `Terminals` now holds rows in three roles, so back-office reads must group by host.

**Rejected.** *Device table + N siblings* — N ntfy topics per box; the TPE cannot hold N WebSockets. *Terminal↔PDV many-to-many* — the view stops being one-row-per-terminal, the Redis key collides across merchants, and terminal-level overrides become ambiguous. *Client-side multi-session* — puts the signing-key decision in client code with no server enforcement.

### ADR-002 — One ntfy topic per box

**Decision.** Only Hosts and Standalone terminals register with `CreateNotificationSettingsAsync`. Pushes target the Host's Actor topic.

**Rationale.** The TPE opens one WebSocket per topic and cannot hold one per merchant. This constraint decided ADR-001.

**Consequence.** The topic no longer implies the merchant → ADR-003.

### ADR-003 — Push payloads carry the tuple, and only the tuple

**Context.** All four payload types — `TpePaymentPushPayload`, `TpeMethodSelectPayload`, `TpePaymentStatusPushPayload`, `TpeCancellationPushPayload` — carry no merchant discriminator. Today the merchant is implied entirely by which topic the message arrived on.

**Decision.** A shared abstract base carrying exactly two fields:

```csharp
public abstract class TpePushPayloadBase {
    public string TerminalCode { get; set; }   // the hosted row's ExternalTerminalId
    public string PdvCode      { get; set; }
}
```

Route to the Host's Actor; describe the hosted terminal.

**Rationale for stopping at two fields.** `(terminalCode, pdvCode)` uniquely identifies the hosted terminal and is exactly the pair app2app handed the device — the key the TPE already thinks in. The merchant is derivable from it and already present in the device's configuration, keyed by the same terminal code. An explicit merchant code would be redundant outbound and actively harmful inbound: on the MethodSelection and CancellationRequest return paths it would be a field that looks authoritative and must never be trusted.

**Consequence.** Return paths carry `TerminalCode` back; the server re-verifies `ParentTerminalId == token.terminal_id` before acting.

### ADR-004 — `PdvId` becomes nullable; the host has no merchant

**Decision.** `ALTER COLUMN "PdvId" DROP NOT NULL`. A Host leaves it null.

**Rationale.** The view already `LEFT JOIN`s on `t."PdvId"`, so a null yields a row with no merchant and needs no view change. Resolution cannot produce a wrong merchant for the box because there is no merchant to produce.

**Consequence.** Because the join is LEFT and not INNER, host rows *do* appear in the view with a null merchant. Harmless when queried by id — that is the device block — but any list-type read over the view needs a filter.

**Rejected.** *A seeded technical PDV* — safe but puts a fictional row in the data that every reader must learn to ignore. *Reusing one merchant's row as the host* — a leaked host context would resolve a **real** acquirer id, trading a loud failure for a silent wrong settlement, and the device identity would have to migrate the day that merchant leaves.

**Defence in depth:** the payment path rejects any terminal in the Host role, independent of this choice.

### ADR-005 — Additive contracts, no `/api/v2` lane

**Context.** No API versioning exists; the only `ApiVersion` reference is commented out in Creances.

**Decision.** Change contracts additively. One new configuration route, one new hosted-management route, optional request fields elsewhere.

**Rationale.** ABP generates dynamic API routes from app-service names, so a version prefix fights the framework and doubles the surface. Only `verify-reference` changes shape, and it absorbs both forms:

```
hosted?.Any() == true → multi-merchant path
else                  → today's behaviour, byte-identical
```

### ADR-006 — The merchant is always derived, never accepted

**Decision.** All three payment modes resolve the operator as PUSH already does:

```
token.terminal_id ──(is parent of)──► hosted row ──► PdvId ──► PDV.ParentActorId ──► Actor.Code
                                                                                       └─► AquereurID
                                                                                       └─► MAC secret
```

`OperatorCode` on `CreatePaymentRequest`, `DeclarePaymentRequest` and `GetFatouratiImpayesRequest` stops being read: validate-and-warn for one release, then remove.

**Rationale.** Extractive and declarative accept the operator from the client today and put it straight onto the entity. At one merchant per box a lie is inconsistent and hard to reach; with three legitimate contexts on one box it becomes a plausible client bug that signs merchant A's transaction with merchant B's key.

### ADR-007 — The parent link is a column, not a relation table

**Decision.** A nullable self-referencing FK `Terminals.ParentTerminalId`.

**Rationale.** `ActorRelations` exists and would be zero-schema, but it lives in MerchantConfiguration (a gRPC hop on the authentication hot path), cannot prevent a hosted row having two parents, and its `ValidFrom`/`ValidUntil` semantics create a valid-at-login-expired-mid-session hole. A nullable additive column makes two parents unrepresentable.

### ADR-008 — Role is derived; `TerminalTypes` and `IsSoftPos` are untouched

**Context.** An earlier draft proposed adding `PHYSICAL`/`VIRTUAL` rows to `TerminalTypes`, then a dedicated `TerminalRole` column. Verification of every read showed the stored `TerminalTypeId` is **never branched on** — it appears only in DTO plumbing, an optional back-office list filter, AutoMapper, a gRPC field, and migrations. The config view does not join `TerminalTypes` at all. The only type-ish logic reads the **input string** `TerminalTypeCode` at create time, purely to set `IsSoftPos` — which is the real behavioural flag (client type for conditional auth, the SoftPOS login guard, the device-code setter).

**Decision.** Store no role at all. Derive it from `PdvId` + `ParentTerminalId`, guarded by a CHECK constraint.

**Rationale.** `TerminalTypes` carries hardware attributes — `SupportedOperations`, `SecurityFeatures`, `PowerRequirements`, `EnvironmentalRequirements`, `ComplianceStandards`. A role row would have to invent a power requirement and a PCI level, and you would lose "a hosted terminal *on an Ingenico*" without a combinatorial explosion of types. A separate `TerminalRole` column would be a second source of truth for something the data already states, free to drift.

**Consequence — the strongest no-regression property in the design.** Every existing terminal already has a non-null `PdvId` and a null parent, so it is **already Standalone by definition**. Migration writes nothing: no backfill, no default.

### ADR-009 — Composition in the application layer

**Decision.** The host configuration route runs the **existing** view once per row and composes in C#. The view is not modified; the composed payload is not cached.

**Consequence.** Invalidation must fan **up** — a change on a hosted row evicts the host's entry. The one genuinely new failure mode in the design.

## Authorization model

| Surface | Rule |
|---|---|
| Host configuration route | `RequireActorAccess` — token terminal equals the route host |
| Legacy per-terminal config | `SelfOnly`, unchanged |
| Payment, all modes | `hosted.ParentTerminalId == token.terminal_id` |
| Payment, all modes | the named row must not be a Host |
| Payment, all modes | `hosted.PdvId == resolve(pdvCode).ActorId` — existing check, kept |
| Data-by-actor endpoints | new `TerminalCallerRule` value: target may be the caller's child |

**Because no token names a hosted terminal, the parent link is enforced per request, never at mint time.** Revoking a hosted terminal invalidates no token; only the per-request check stops it.

## Endpoints

| Purpose | Route |
|---|---|
| Composed configuration | `GET /api/merchantconfiguration/terminals/{hostId}/configuration` |
| Legacy single config | `GET /api/merchantconfiguration/{terminalId}/tpe-configuration` — unchanged |
| List hosted terminals | `GET /api/posauthentication/terminals/{hostId}/hosted` |
| Attach / detach | `POST` / `DELETE /api/posauthentication/terminals/{hostId}/hosted/{hostedId}` |

## Change surface

| Layer | Change |
|---|---|
| Database | 1 new column, 1 nullability widening, 1 CHECK, 2 unique indexes — **Postgres and Oracle dialects in the same migration** |
| gRPC | `GetTerminalByCodeResponse` + `parent_terminal_id = 26` — additive; four proto copies to sync, one already drifted |
| Packages | `B3G.CMIBills.POSAuthClient` 1.3.3 → 1.4.0, forcing a rebuild of MerchantConfiguration and Payment |
| Endpoints | 4 new, 17 changed |
| Untouched | the view, the nearest-wins CTE, the Redis key, `SessionTokenService`, `TerminalTypes`, `IsSoftPos`, serial uniqueness, SoftPOS login, `TpeConfigurationDto`, and the entire standalone fleet |

## Deployment order

1. Reconcile the four `posauthentication.proto` copies at current content.
2. Add the additive proto field to all four.
3. Pack and push `POSAuthClient 1.4.0`; bump the reference in MerchantConfiguration and Payment.
4. **POSAuthentication** — migration, CRUD, `verify-reference`. Only writer of the new column.
5. **MerchantConfiguration** — host configuration route, cache fan-up.
6. **Payment** — derivation, parent check, push target.
7. **Notification** — payload base class, if the types live there.

Rolling back after step 4 costs nothing, because nothing reads the column yet.

## External dependency

The anonymous **public-key overwrite** defect in `verify-reference` (unauthenticated endpoint, unconditional `terminal.PublicKey = input.PublicKey`) is being fixed on a separate branch. **It must land before enablement.** This design makes the hole easier to reach; it does not create it.
