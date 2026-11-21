# Intent — An action path must re-check the caller's scope, not only the read path

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-11 |
| **Change folder** | `docs/sdlc/changes/2026-09-11-scope-guard-on-action-paths/` |
| **Status** | **BUILT + DEPLOYED** (2026-09-15) - `dd63ddf9`, live on .132 |
| **Origin** | [entitlement pattern sweep](../2026-09-10-catalogue-entitlement-on-payment/pattern-sweep.md), rows 1-6 |

## Why this is its own change

The requester asked why a payment can name a bill the merchant is not entitled to. The sweep for that
shape found 14 instances, and several are worse than the reported one: reachable authorization
defects on live routes. The requester's decision on 2026-09-11 was to **split those out and fix them
first**, leaving the bill-entitlement work to follow at normal pace.

## The defect

Payment has a horizontal BOLA guard, `EnsurePaymentInCallerScopeAsync` (F-17). It resolves the
caller's accessible actor scope and refuses when the payment's terminal is outside it, answering
`PAYMENT_NOT_FOUND` rather than confirming the payment exists.

**Two methods call it. Seven that take the same identifier do not.**

Every one of them takes a payment reference from the caller, looks the payment up by that reference
alone, and acts on it:

| # | Method | Route | What a caller can do |
|---|---|---|---|
| 1 | `UpdatePaymentStatusAsync` `:1339-1382` | `POST api/payment/confirm` `[POSAuthorize]` | confirm another terminal's payment |
| 2 | `CancelFromBackofficeAsync` `:1906-1929` | `POST api/payment/cancel-from-backoffice` | cancel any payment on the platform; the cancellation is then pushed to the victim's terminal |
| 3 | `GetPaymentStatusAsync` `:1383-1402` | `GET api/payment/{reference}/status` | read any payment's status and failure reason |
| 4 | `GetPaymentQrCodeAsync` `:2401-2444` | `GET api/payment/{reference}/qr-code` | retrieve another merchant's payable QR artifact |
| 5 | `CheckPaymentStatusAsync` `:2751-2839` | `POST api/payment/{reference}/sync-fatourati-status` | drive an upstream Fatourati call and a state transition on someone else's payment |
| 6 | `CancelFromTpeAsync` `:1883-1905` | `POST` TPE cancel | cancel another terminal's payment — see below |
| 7 | `UserActorAssignments` writes | back-office CRUD | **privilege escalation**, see below |

Rows 1 to 6 are in **one file**, so the fix is one line applied six times rather than six separate
investigations.

### Row 6 — a correction to my own sweep

I first recorded `CancelFromTpeAsync` as correctly bound, and it is not.
`EnsureReturnedTerminalCodeMatchesPaymentAsync` (`:877-910`) compares a terminal code **the device
echoes in the request body** against the payment, and skips the comparison entirely when the device
echoes nothing. It is a consistency check on a client-supplied value, not an authorization check on
the session. The requester's decision: include it, with the same guard, keeping the echo check on top.

### Row 7 — the escalation

`UserActorAssignmentsAppService` carries `[RequireActorAccess]` on `GetAsync` and scopes
`GetListAsync`, but `CreateAsync:122`, `UpdateAsync:129`, `DeleteAsync:141`, `DeleteByIdsAsync:151`
and `DeleteAllAsync:163` carry none. `ActorAccessResolver` resolves every caller's anchors from
`IUserActorAssignmentRepository`, so **this table is the scope model**. A user holding the Create
permission writes themselves an assignment to any operator and widens the access tree that every
other check in the platform then honours.

Requester's decision on who may create one: **anyone with the permission, for actors already in their
own scope.** The attribute alone is therefore the fix — no permission change.

## What makes this small

`ActorPaymentModesAppService` already does the right thing on all three writes:
`[RequireActorAccess(ActorIdArgument = "input", ActorIdProperty = "ActorId")]` on create, and
`EntityKind` on update and delete. This change copies that, it does not invent anything.

And the guard is multi-merchant-safe already, which was the one thing that could have made this
risky. `AccessibleActorScopeResolver.ResolveForCurrentCallerAsync` resolves a terminal session to its
own chain **plus the terminals hosted on its box** (E6/S6.4, an accepted and documented widening). So
a multi-merchant box confirming a payment booked against one of its hosted merchants still passes.
Verified by reading the resolver, not assumed.

## Known constraints

- **Every one of these is a live route.** A caller acting outside its scope today starts getting
  `PAYMENT_NOT_FOUND`. That is the point, but it means any legitimate caller relying on the current
  looseness breaks, so the deploy needs watching.
- The guard answers `PAYMENT_NOT_FOUND`, not a 403, deliberately — it must not confirm that a payment
  exists to someone who may not see it. Keeping that convention.
- 0 regression on all three suites, and a test that fails without each guard.
- Postman (REQ-06) asserting that a second terminal cannot act on the first terminal's payment.

## Out of scope

Sweep rows 7 to 14 (the agent-reported ones), which still need independent verification before
anyone acts on them, and the bill-group entitlement work that prompted the sweep.
