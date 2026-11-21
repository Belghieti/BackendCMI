# Change queue — grouping and sequence

Decided with the requester on 2026-09-11. Grouped by **deploy unit** rather than by topic, because
this platform ships whole image sets and two changes touching the same service cannot land
independently anyway.

## The groups

| Group | Contains | Deploy unit | Blocked by |
|---|---|---|---|
| **A — ship now** | error contract (built), the 4 verified authorization defects | Payment + MerchantConfiguration + POSAuthentication + Notification, one image set | nothing |
| **B — after A is proven in TEST** | conditional-auth "which factor", error-contract steps 8-12 | same image set | A, for a real reason: a new code is inert without A's status map and localization |
| **C — independent** | PDV SoftPOS merchant code | MerchantConfiguration + POSAuthentication, plus a schema and view change | nothing, but it is the only group needing a migration on both provider lines |
| **D — parked** | derived imprint, bill-group entitlement, PDV spending limits | — | decisions recorded, not scheduled |

**A and C can run in parallel.** They overlap only in MerchantConfiguration, and C's work is a new
column and a new validation, in files A does not touch. B cannot start until A is in TEST.

---

## Group A — ship now

### A1. Error contract — **approved 2026-09-11, deploy to `.132`**

Built, 1494 tests green, both-ways proof done, 28 files uncommitted on
`feature/error-contract-audit`. The requester approved both behaviour changes: 37 gRPC refusals stop
being reported as `Internal`, and three new Payment codes answer 400, 503 and 500 instead of the
default 403.

Remaining: commit, deploy the image set, run
`tests/postman/cmibills-error-contract.postman_collection.json`, and re-run the direct gRPC probe.
**That probe is the only thing that has ever proved the trailer survives a real wire** — the defect
was reproduced on `.132`, the fix never was.

→ [2026-09-09-error-contract-audit](./2026-09-09-error-contract-audit/plan.md)

### A2. Authorization defects — **split out as an urgent fix, per 2026-09-11**

Four verified holes, each on a live route:

| | Where | Consequence |
|---|---|---|
| 1 | `UpdatePaymentStatusAsync` (confirm) has no scope guard | a terminal confirms another terminal's payment |
| 2 | `CancelFromBackofficeAsync` has none | a user anchored to one operator cancels any payment, and it is pushed to the victim's terminal |
| 3 | `GetPaymentStatusAsync` has none | reads any payment's status and failure reason |
| 4 | `UserActorAssignments` gates reads, not writes | **privilege escalation** — the access resolver builds its anchors from that table |

`ActorPaymentModesAppService` already does this correctly on all three writes. Most of these are one
attribute. Needs its own change folder, and it shares A1's deploy.

→ [2026-09-10-catalogue-entitlement-on-payment/pattern-sweep.md](./2026-09-10-catalogue-entitlement-on-payment/pattern-sweep.md), rows 1, 2, 3, 6

**Do not ship A2 without confirming the 10 unverified sweep rows are out of scope.** They are
agent-reported and this repo has had a confidently wrong agent security claim before.

---

## Group B — after A

### B1. Conditional auth, which factor

The TPE always prompts for operator login, so it strands the device when the terminal session is what
died. The server already computes `RequiresUser`, `RequiresTerminal`, `UserSatisfied`,
`TerminalSatisfied` and a precise reason, logs all five, and sends one opaque code.

Decisions taken: distinct error codes; disclose only to a caller that presented a terminal identity;
distinguish an expired session from none. One derived decision still needs a yes — the disclosure
gate is *identity presented*, not *session valid*.

**Why it waits for A:** a new code without a status map entry answers 403 instead of 401, and without
a localization entry keyed by the code its message is replaced by the generic string. Both are A1's
findings.

→ [2026-09-11-conditional-auth-which-factor](./2026-09-11-conditional-auth-which-factor/intent.md)

### B2. Error contract, steps 8-12

93 throw sites still need a real code, POSAuthentication has no HTTP status map at all so every one
of its codes answers 403, and 155 of 156 declared codes have no localization entry.

One design decision blocks step 12: these messages interpolate runtime values, and a localization
entry keyed by the error code cannot carry one. The values have to move into `data` and the messages
become fixed text, which rewrites every validator in `PaymentValidation`.

→ [2026-09-09-error-contract-audit/plan.md](./2026-09-09-error-contract-audit/plan.md), steps 8-12

---

## Group C — independent

### C1. PDV SoftPOS merchant code

Unblocked 2026-09-11. The presence of the code on the PDV **is** the marker that the PDV supports
SoftPOS, so it is two pieces of work: the field plumbed to the device via the terminal-configuration
view, and a new rule refusing the creation of a SoftPOS terminal on a PDV without one.

Fourteen ordered touch points, including a migration on both provider lines and the view golden
master, which fails by design when the view changes.

Still open: whether it ever identifies the merchant on an outbound transaction. If it does it stops
being plumbing and becomes an `AquereurID`-class problem — a merchant identity that must be derived
server-side and never trusted from the device.

→ [2026-09-10-pdv-softpos-merchant-code](./2026-09-10-pdv-softpos-merchant-code/intent.md)

---

## Group D — parked, with the reasoning recorded

- **Derived imprint.** Real, not urgent. The stored column drifts and its only reader reports the
  drift as hardware tampering. → [2026-09-10-derived-imprint-not-stored](./2026-09-10-derived-imprint-not-stored/intent.md)
- **Bill-group entitlement on payment.** The requester's original question. Follows A2 at normal pace.
  → [2026-09-10-catalogue-entitlement-on-payment](./2026-09-10-catalogue-entitlement-on-payment/intent.md)
- **PDV spending limits.** `MaxDailyLimit`, `MaxMonthlyLimit` and the two volume counters are
  configured, carried into Payment, and compared nowhere. **Requester decision 2026-09-11: leave them,
  decide later.** Recorded so nobody re-discovers it: the back office keeps offering a filter on a
  number that does nothing.

---

## Operational leftovers, not changes

| | Where | State |
|---|---|---|
| Duplicate serial `a07b21dfac8182a3` on two live rows | dev-cmi | **live, breaks every SoftPOS login** — `FindAsync` is a `SingleOrDefault` and throws |
| PDV `1488000001` `ParentActorId` is Swagger's example GUID | QA | unfixed; after A1 it reports 400 with a code instead of a 500 |
| `proxy_buffering` on for the ntfy vhost | dev-cmi | HTTP/1.1 streaming returns zero bytes; WebSocket and HTTP/2 unaffected |
| Two `NtfyUri` rows on a raw IP | dev-cmi | left alone deliberately; they are on the only path with observed traffic |
| No unique index on `Terminals.SerialNumber` | all | both create paths check in application code; nothing stops an out-of-band write |
