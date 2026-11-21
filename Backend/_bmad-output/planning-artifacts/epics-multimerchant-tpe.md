---
title: Multi-Merchant TPE — Epics and Stories
type: epics
status: final
created: 2026-08-21
updated: 2026-08-22
branch: feature/multimerchant-tpe
prd: prd-multimerchant-tpe.md
architecture: arch-multimerchant-tpe.md
---

# Epics and Stories — Multi-Merchant TPE

**Vocabulary.** *Standalone* = every terminal today. *Host* = the physical box. *Hosted* = one merchant on a box. Role is derived from `PdvId` + `ParentTerminalId`, never stored.

**Standing acceptance criteria — every story, no exceptions:**

- **AC-Z1** The full characterization baseline (Epic 0) passes unchanged against a standalone terminal.
- **AC-Z2** The story ships or extends a Postman collection under `tests/postman/`, including the internal must-keep-working cases.
- **AC-Z3** No `[Authorize(permission)]` on any method called in-process.
- **AC-Z4** Schema changes are hand-written, single-purpose, and carry **both Postgres and Oracle dialects** — QA runs Oracle and partial unique indexes do not port. Never `dotnet ef migrations add` against MerchantConfiguration.
- **AC-Z5** Rollback-safe by redeploying the previous image, or explicitly flagged as the one-way step.

**External dependency.** The anonymous public-key overwrite fix in `verify-reference` is on its own branch. **It must land before Epic 9.**

---

## Epic 0 — Build the safety net

**Ships no production code.** POSAuthentication has 2 test classes, POSAuthClient has 1, and nothing anywhere asserts `AquereurID`.

### S0.1 — `AquereurID` oracle
- **AC** A recording seam captures the outbound Fatourati request without altering production behaviour.
- **AC** PUSH, EXTRACTIVE and DECLARATIVE each assert `AquereurID == <expected operator code>` for a known standalone terminal.
- **AC** The MAC is asserted to have used the secret registered for `(AquereurID, TypeCanal, ModeID)`.
- **AC** The test fails if the acquirer id changes — proving it has teeth.

### S0.2 — Enrolment and authentication characterization
- **AC** `verify-reference` with today's single-tuple body returns the exact recorded response, including every failure: unknown terminal code, unknown PDV, inactive PDV, PDV mismatch, bad imprint.
- **AC** `initiate-auth` → `complete-auth` token claims asserted field by field.
- **AC** A bad signature is rejected with today's exact code.
- **AC** Record today's behaviour when a **different public key** is submitted for an enrolled terminal — this is the baseline the separate security fix will change.

### S0.3 — Terminal CRUD characterization
- **AC** Create-with-actor field mapping recorded exactly.
- **AC** Every existing uniqueness rejection asserted.
- **AC** SoftPOS creation still forces empty serial and imprint.
- **AC** List and count for a known PDV recorded — the control for S3.3.
- **AC** Cross-tab `TerminalTypeId` × `IsSoftPos` across the fleet. **Any disagreement is pre-existing drift and must be resolved before the model changes**, or it will be blamed on this work.

### S0.4 — Configuration golden master
- **AC** Full payload asserted field by field for one terminal of each existing combination.
- **AC** Cache hit and miss identical; invalidate-then-read returns fresh.
- **AC** The current `vw_terminal_configuration2` definition is snapshotted.

### S0.5 — History and terminal-keyed reads
- **AC** History returns the seeded payments — a **non-empty** assertion; the regression to catch is an empty list with HTTP 200.
- **AC** `RetrieveLastBillFatouratiAsync` returns the seeded bill.
- **AC** `GetPaymentByReferenceAsync` returns in-scope, refuses out-of-scope.

### S0.6 — Baseline Postman collection
- **AC** `tests/postman/phase-0-baseline` covers every endpoint in the change surface with **response** assertions, not status codes.
- **AC** Green against the current deployment before a line changes.
- **AC** Documented as the gate every later phase re-runs.

---

## Epic 1 — Close the merchant-derivation hole

Live defect. Ships at N=1 where regression is provable, **before any multi-merchant capability exists**.

### S1.1 — Derive the operator in EXTRACTIVE create
- **AC** `CreatePaymentAsync` resolves from `terminalCode → PdvId → PDV.ParentActorId`.
- **AC** For one release, `input.OperatorCode` is compared with the derived value and mismatches logged with correlation.
- **AC** `payment.OperatorCode` is written from the derived value only. S0.1 still green.

### S1.2 — Derive the operator in EXTRACTIVE impayes
- **AC** `GetFatouratiImpaysAsync` derives rather than accepts. This path never persists a payment — the client value goes straight out.

### S1.3 — Derive the operator in DECLARATIVE
- **AC** `DeclarePaymentAsync` derives rather than accepts.
- **AC** `HasActorAccess` is retained; it answers a different question and is not a substitute.

### S1.4 — Enforce and remove
- **AC** After a release with zero logged mismatches, the field is no longer read and is marked deprecated.
- **AC** A conflicting operator is rejected, never silently corrected.

### S1.5 — Hierarchy consistency
- **AC** All three modes verify the named PDV is the child of the derived operator and the parent of the named terminal.
- **AC** An inconsistent triple returns 4xx with a distinct code.

---

## Epic 2 — Data model, additive only

### S2.1 — Pre-flight audit
- **AC** Record: duplicate serials among non-deleted terminals; null/empty serials; terminals whose `PdvId` does not resolve; any row already violating the intended CHECK.
- **AC** Documented before any migration is written. A violation blocks S2.2.

### S2.2 — Migration
- **AC** `Terminals.ParentTerminalId uuid NULL` with a self-referencing FK.
- **AC** `Terminals.PdvId` nullability dropped.
- **AC** CHECK constraint encoding the three valid role combinations.
- **AC** Unique index on `ExternalTerminalId` where not deleted; unique index on `(ParentTerminalId, PdvId)` where not deleted and parent is not null.
- **AC** **Both Postgres and Oracle dialects in the same migration** — Oracle needs function-based indexes, not `WHERE` clauses.
- **AC** **No backfill statement exists.** Every existing row is already Standalone by definition; if the migration contains an UPDATE, the design has been misread.
- **AC** Nothing reads the new column after this story. Rollback rehearsed.

### S2.3 — Role as a derived property
- **AC** A non-mapped C# computed property exposes Standalone / Host / Hosted from `PdvId` + `ParentTerminalId`.
- **AC** `TerminalTypes` is **not** modified — no new seeded rows.
- **AC** `IsSoftPos` is **not** touched.
- **AC** A unit test asserts every row in the fleet resolves to Standalone before any host exists.

### S2.4 — Reconcile and extend the protos
- **AC** All four copies of `posauthentication.proto` byte-identical before any field is added — the POSAuthClient copy currently differs.
- **AC** `parent_terminal_id = 26` added to all four; no existing field number reused.
- **AC** An old client ignoring the new field still functions.

### S2.5 — Package release
- **AC** `B3G.CMIBills.POSAuthClient` 1.3.3 → 1.4.0, packed and pushed to Nexus.
- **AC** Reference bumped in MerchantConfiguration and Payment; both build offline.
- **AC** No behavioural change — S0.1–S0.5 still green.

---

## Epic 3 — Terminal CRUD and back-office

### S3.1 — Create accepts a host
- **AC** `CreateTerminalWithActorDto` accepts `ParentTerminalId`.
- **AC** A create with a PDV and no parent behaves exactly as today and yields a Standalone row.
- **AC** No PDV and no parent ⇒ Host; serial required, `ExternalTerminalId` defaults to `DEV-{serial}`.
- **AC** Parent set ⇒ PDV required, serial must be empty, parent must itself be a Host.
- **AC** Duplicate `(ParentTerminalId, PdvId)` rejected with a distinct code.
- **AC** A hosted row inherits its host's `TerminalTypeId`, read-only.

### S3.2 — Immutability on update
- **AC** Changing `PdvId`, `ExternalTerminalId` or `ParentTerminalId` is rejected.
- **AC** Bill group, mode toggles, brand, model, status remain updatable.
- **AC** The SoftPOS device-code setter is unaffected.

### S3.3 — Role-aware reads
- **AC** Back-office list, count and search group hosted rows under their host and do not double-count a box.
- **AC** S0.3's recorded counts for existing PDVs are unchanged.
- **AC** Any list-type read over `vw_terminal_configuration2` filters out host rows — the PDV join is LEFT, so they appear with a null merchant.

### S3.4 — Delete semantics
- **AC** Deleting a hosted row removes one merchant; siblings and the host unaffected.
- **AC** Deleting a host with live children is refused with a clear message.
- **AC** Deletes are soft and do not block re-provisioning the same code.

### S3.5 — Conditional ntfy provisioning
- **AC** Creating a Host or Standalone row registers exactly one topic.
- **AC** Creating a hosted row registers **none** — asserted, not assumed.
- **AC** Existing terminals keep their topic unchanged.

### S3.6 — Hosted-terminal endpoints
- **AC** `GET /terminals/{hostId}/hosted` lists them.
- **AC** `POST` / `DELETE …/hosted/{hostedId}` attach and detach without re-provisioning the box.
- **AC** All back-office authenticated and actor-scoped.

### S3.7 — Back-office UI
- **AC** One new optional "Hosted on" field, a terminal picker filtered to hosts.
- **AC** The confirm step shows the merchant's **full legal name**, not a code; no PDV is pre-selected.
- **AC** A warning when two hosted rows on one host resolve to the same operator.
- **AC** A host's detail view lists its hosted terminals; a hosted terminal shows its host.

---

## Epic 4 — Enrolment *(D0 blocks S4.1)*

### S4.1 — Dual-shape `verify-reference`
- **AC** With no `hosted[]` array, the response is byte-identical to S0.2.
- **AC** With the array, each entry is validated and the response returns the host plus the hosted list.
- **AC** Host identification follows D0: by serial if app2app supplies it, otherwise by imprint — and if by imprint, the imprint is stored hashed, unique-indexed and redacted from logs.

### S4.2 — All-or-nothing binding
- **AC** One failing entry rejects the whole request with zero writes, verified by a database assertion.
- **AC** Distinct error codes: terminal not found, terminal belongs to another host, PDV mismatch, inactive PDV.
- **AC** Re-enrolment with the same array is idempotent; an entry absent from a later array does **not** unbind it.

### S4.3 — Authentication unchanged
- **AC** `initiate-auth` and `complete-auth` byte-identical to S0.2 for a standalone terminal.
- **AC** For a host, one challenge/response yields one token whose `terminal_id` is the host.
- **AC** **No token is issued for any hosted terminal** — asserted.
- **AC** Revoking that session denies access for every merchant on the box.

---

## Epic 5 — Configuration

### S5.1 — Composed host configuration
- **AC** `GET /terminals/{hostId}/configuration` returns the device block plus one entry per hosted terminal.
- **AC** Each entry is today's `TpeConfigurationDto`, unmodified.
- **AC** The device block carries exactly one ntfy topic, asserted non-null.
- **AC** Per-merchant modes, methods, bill group and mode toggles correct per entry, through the unchanged nearest-wins CTE.

### S5.2 — Cache invalidation fans up
- **AC** A change on a hosted row evicts the host's composed entry.
- **AC** Poisoning test: resolve merchant A, then B, then A — each returns its own operator; then all three concurrently, 50 iterations, zero cross-contamination.
- **AC** Invalidating A does not corrupt B.

### S5.3 — Legacy route untouched
- **AC** `GET /{terminalId}/tpe-configuration` byte-identical to S0.4. Same route, DTO and cache key.

---

## Epic 6 — Payment binding

### S6.1 — Parent check at every entry point
- **AC** PUSH, EXTRACTIVE create, EXTRACTIVE impayes and DECLARATIVE each verify `hosted.ParentTerminalId == token.terminal_id`.
- **AC** A session for host X naming a hosted terminal of host Y returns 4xx — **written red first** against current code.
- **AC** For a standalone terminal the check is a no-op; S0.1 stays green.

### S6.2 — Hosts cannot transact
- **AC** A payment naming a Host returns 4xx with a distinct code.
- **AC** Asserted independently of the `PdvId` nullability.

### S6.3 — Serial comparison reads the host
- **AC** PUSH's serial check resolves from the host row, since hosted rows carry an empty serial.
- **AC** Standalone behaviour unchanged.

### S6.4 — Scope resolver accepts children
- **AC** `GetPaymentByReferenceAsync` returns payments belonging to any hosted terminal of the caller's host, under the D1 scoping.
- **AC** Out-of-scope references still return the existing not-found response — no new disclosure.
- **AC** A new `TerminalCallerRule` value covers caller-is-parent; `SelfOnly` and `WithinChain` unchanged.

---

## Epic 7 — Notification

### S7.1 — Shared payload base
- **AC** `TpePushPayloadBase { TerminalCode, PdvCode }` — **exactly two fields, no merchant code.**
- **AC** Inherited by all four payload types. Additive only; an old consumer ignoring them still parses.
- **AC** A test asserts no merchant/operator code is present on the wire.

### S7.2 — Push targets the host
- **AC** All four `NotificationApiClient` methods address the host's Actor topic instead of `payment.TerminalId`.
- **AC** The physical id is **passed in by the caller** — no hidden database lookup inside the notification client.
- **AC** A standalone terminal, where host and hosted are the same row, sees no change.

### S7.3 — One socket, both merchants
- **AC** A test subscriber, subscribing exactly as the device does, receives all four types for both merchants on the single host topic.
- **AC** Each carries the correct `TerminalCode` + `PdvCode`; zero cross-attribution under interleaving.
- **AC** No notification settings row exists for any hosted terminal.

### S7.4 — Return paths re-verified
- **AC** MethodSelection and CancellationRequest carry `TerminalCode` back.
- **AC** The server re-derives the merchant and re-checks the parent link before acting; the returned value is never trusted.

---

## Epic 8 — History and catalogue

### S8.1 — History scoping *(blocked on D1)*
- **AC** Returns the correct non-empty result set under the chosen scoping.
- **AC** If per-merchant: a request names its hosted terminal and cannot see a sibling's payments.
- **AC** If box-wide: explicitly permissioned and documented as cross-merchant visibility on shared hardware.
- **AC** For a standalone terminal the result is identical to S0.5.

### S8.2 — Last-bill resolution
- **AC** `RetrieveLastBillFatouratiAsync` resolves against a named hosted terminal, not the host.

### S8.3 — Catalogue endpoints
- **AC** MerchantConfiguration's extractive billers, bills and forms resolve their bill group from the named hosted terminal.
- **AC** Declarative billers-with-bills receives a hosted row's actor, never a host's.
- **AC** Standalone behaviour unchanged.

### S8.4 — Audit attribution
- **AC** Every audit and log write on a payment path carries the hosted terminal id alongside the token's host id.
- **AC** A trace for a multi-merchant box can be filtered to one merchant.

---

## Epic 9 — Enablement

**Gate: the external public-key fix must be deployed first.**

### S9.1 — Feature flag
- **AC** Multi-tuple enrolment off by default; schema and code deploy inactive.
- **AC** With the flag off the system is indistinguishable from before the change.
- **AC** Environment-configurable, no redeploy to flip.

### S9.2 — Pilot
One host, two hosted terminals, two operators, in QA:
- **AC (a)** `verify-reference` with a foreign public key on an enrolled host → rejected, no state change.
- **AC (b)** Authenticate once; pay on H1, H2, H1 → `AquereurID` = `op1, op2, op1`.
- **AC (c)** A payment naming an unlinked hosted terminal → 403. A payment naming the host → 403.
- **AC (d)** All four push types for both merchants → the test subscriber receives all eight on the single topic with correct codes and zero cross-attribution.
- **AC** All four hold under 50 concurrent interleaved iterations.

### S9.3 — Production monitor
- **AC** A standing query proves every payment's operator equals the operator of its terminal's PDV's parent.
- **AC** Runs against production data, not only in tests. A non-zero result raises an alert.

---

## Sequencing

```
Epic 0  ══════════════════════════════►  no production code · gate for everything
Epic 1  ──►  live defect · ships at N=1 · provable against the baseline
Epic 2  ──►  additive schema + package · nothing reads it
Epic 3  ──►  CRUD + back-office
Epic 4  ──►  enrolment        ┐   (S4.1 blocked on D0)
Epic 5  ──►  configuration    ├─ parallel once 2 and 3 land
Epic 6  ──►  payment binding  │
Epic 7  ──►  notification     ┘
Epic 8  ──►  history + catalogue        (S8.1 blocked on D1)
Epic 9  ──►  the one-way door           (gated on the external security fix)
```

Epics 0 and 1 ship whether or not multi-merchant launches. Epic 1 closes a defect that exists in production today; Epic 0 is the coverage that should have existed before it.
