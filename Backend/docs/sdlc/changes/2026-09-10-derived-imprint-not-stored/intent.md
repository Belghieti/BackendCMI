# Intent — The hardware imprint is a derived value; stop storing it as state

| | |
|---|---|
| **Requester** | Ibrahim Lamrabet (B3G — backend lead, CMIBills) |
| **Date** | 2026-09-10 |
| **Change folder** | `docs/sdlc/changes/2026-09-10-derived-imprint-not-stored/` |
| **Status** | **BUILT + CLOSED** (2026-09-15) - imprint recomputed; the stored columns are kept and unused |

## Raw request (unedited)

> the one now we reached is that the imprint stored in the db i dont thisk that good man if we change
> the imprint man test if it update the imprint also sinon we dont stor th imprint we drive it when we
> need to confirm it in general man

## The question, answered

**Does changing the serial update the stored imprint?** Through one path yes, everywhere else no.

`TerminalsAppService.Extended.cs:1480-1482` computes `imprintNeedsRegeneration` when the update carries
a different `SerialNumber` or `MacAddress`, and `:1506-1512` regenerates the imprint before calling
`UpdateFlexibleAsync`. So the back-office update endpoint keeps the two in step.

Nothing else does:

| Path | Recomputes the imprint? |
|---|---|
| `TerminalsAppService` update (back office) | **yes** — the one place the invariant lives |
| `TerminalManager.UpdateFlexibleAsync` called directly | no — `:184` sets `SerialNumber`, `:212` sets `Imprint`, as independent optional fields |
| `POSAuthenticationGrpcService` update (`:116`) | no — it passes whatever `request.Imprint` holds |
| A direct SQL update (`etc/docker/set-terminal-serial.sh`) | no |
| A database copied between environments | no, and worse — see below |

So the invariant is held by **one caller**, not by the model. Every other way of writing the row can
put the column out of step with the fields it is derived from, silently and permanently.

## Problem statement

The imprint is a pure function of four inputs:

```
imprint = Base64( SHA256( "{Version}|{SerialNumber}|{MacAddress}|{Salt}" ) )
```

Three of those live on the terminal row. The fourth, `HardwareImprint:Salt`, is environment
configuration. Storing the result alongside its own inputs is a denormalization that buys nothing and
costs a consistency obligation nobody can enforce.

**1. The authoritative check does not use the stored column.** `verify-reference` — the enrolment
gate — calls `VerifyTerminalImprint`, which regenerates from `terminal.SerialNumber` and
`terminal.MacAddress` and compares that to what the device sent. It never reads `Terminals.Imprint`.
So the column plays no part in the decision it appears to exist for.

**2. Its only reader treats drift as tampering.** The single production read is
`TPEAuthenticationAppService.cs:396`, inside `VerifyHardwareAsync`:

```csharp
if (terminal.Imprint != input.CurrentImprint)
{
    discrepancies.Add("Hardware imprint mismatch");
    recommendedActions.Add("Investigate hardware changes");
}
```

A stale column therefore produces a **false hardware-tampering signal** and sends someone to
investigate a device that was never touched. That endpoint's `[Authorize]` is also commented out
"for testing" (`:382`), which is worth its own look.

**3. An environment copy poisons it invisibly.** The salt is per-environment config. Restore or clone
a database into another environment and every stored imprint was computed with the other
environment's salt. The derived check keeps working, because it recomputes with the local salt. The
stored column is wrong forever, and nothing reports it.

**4. It is searchable, so stale values surface in the back office.**
`EfCoreTerminalRepository.cs:134` includes `Imprint` in the free-text filter and `:161` filters on it
directly, so an operator can search by a value that no longer describes the row.

**5. The column is `NOT NULL`, so it forces a value where there is none.** A hosted multi-merchant row
carries no hardware identity, and `ApplyHostedShapeAsync` blanks its serial —
`GenerateHardwareImprint` throws `ArgumentException` on an empty serial. The code works around this
rather than the model saying "a hosted row has no imprint".

## Why now

- **It just cost a debugging cycle.** Changing a serial by hand on CMI TEST left the column describing
  the previous serial, and the two values had to be reasoned about separately to work out which one
  `verify-reference` actually consults. That is the cost of the same fact living in two places.
- **It is the same defect class as the error-contract work** and the insert-then-reread sweep: a value
  that is authoritative in one place and copied into another, with no mechanism keeping them equal.
  Worth recording as a pattern, not just a ticket.
- Nothing is on fire. The derived path is correct today, so this is hygiene with a real failure mode,
  not an outage.

## Options to weigh in the spec

**A — Delete the column, derive on demand.** What the requester proposed. Removes the drift entirely.
`VerifyHardwareAsync` regenerates before comparing, which is what it should have done anyway.

**B — Keep it, but rename it to what it actually is.** If there is value in recording *what the device
presented at enrolment* — an audit fact, not a derived one — then it is not the imprint, it is
`EnrolledImprint`, it is never recomputed, and it is never compared to a live value. That is a
different column with a different meaning that happens to hold the same bytes today.

**C — Keep it and enforce the invariant in the entity.** Recompute inside the domain whenever
`SerialNumber` or `MacAddress` is set. Cheapest diff, but the salt is configuration, so the entity
would need it injected — which is why the computation sits in a service today.

My reading is that A is right and B is the question worth asking first: does anyone actually need the
enrolment-time value? If nobody does, A. If someone does, B, and A for the derived use.

## Known constraints

- **This is a schema change on both provider lines.** `Imprint` is `NOT NULL` in both migrations
  (`NVARCHAR2(2000)` on Oracle, `text` on PostgreSQL). Postgres migration on `dev`, hand-authored
  Oracle migration on the release branch, per the branch model.
- **It is on a contract.** The DTO exposes it (`POSAuthenticationApplicationAutoMapperProfile.cs:109`)
  and the gRPC surface carries it in both directions (`POSAuthenticationGrpcService.cs:43, 93, 116,
  126`). Removing the column means deciding what those fields carry, or removing them too — which is
  a consumer-visible change and needs the same care as the error-contract statuses.
- Multi-merchant hosted rows must keep working: they legitimately have no serial and no imprint.
- 0 regression, and a test that fails without the change, as always.

## Out of scope

- The `[Authorize]` commented out on `VerifyHardwareAsync`. Related, found while reading this, and its
  own ticket — it is a security finding, not a modelling one.
- Whether the imprint is the right hardware-identity mechanism at all. This change is about where the
  value lives, not what it is.

## To confirm on the environment before the spec

- Run the back-office terminal update against a test row, changing only the serial, and check the
  stored imprint moves with it. The code says it does (`imprintNeedsRegeneration`); it has not been
  observed.
- Confirm no consumer outside this repo reads the imprint field off the gRPC or REST contract.

## Pattern sweep — "a derived value persisted as independent state"

The imprint is one instance. The shape is: **a column whose value is a pure function of other data,
stored as if it were independent state, with nothing in the model keeping it in step.** Swept across
`services/*/Entities/` for fields whose meaning is derived (hash, imprint, signature, running total,
counter), excluding tests and migrations.

| # | Verdict | Where | What happens |
|---|---|---|---|
| 1 | **CONFIRMED** — this intent | `posauthentication/…/Entities/Terminals/Terminal.cs:70` `Imprint` | `SHA256(Version\|Serial\|Mac\|Salt)`. Recomputed on exactly one path (`TerminalsAppService.Extended.cs:1480`); the manager, the gRPC update and any direct SQL all desync it. Its only reader reports the drift as hardware tampering. |
| 2 | **CONFIRMED — worse** | `posauthentication/…/Entities/Terminals/Terminal.cs:67` `ConfigurationHash` | `NOT NULL` in both providers, threaded through every constructor and the update method — and **never computed and never read** anywhere in production code. A derived column with no producer and no consumer. Whatever it was meant to detect, it does not. |
| 3 | **CONFIRMED** | `merchantconfiguration/…/Entities/PointsOfServices/PointsOfService.cs:32,34` `CurrentDailyVolume`, `CurrentMonthlyVolume` | Derived from payment history by definition. **No payment ever increments them.** They sit beside `MaxDailyLimit` / `MaxMonthlyLimit` (`:28,30`), which are equally unenforced: Payment maps both pairs into `PdvCompleteInfo` over gRPC and never compares them. Four fields that read as a spending-limit control, plumbed end to end, enforcing nothing — while the back office lets an operator search on them (`EfCorePointsOfServiceRepository.cs:124-131`) as though they were live. |
| 4 | **SAFE — the same family done right** | `payment/…/Entities/Reconciliations/` `TotalInternalAmount`, `TotalExternalAmount`, `MatchedCount`, `UnmatchedCount` | Also derived, also stored, but every one is `{ get; protected set; }` and a reconciliation batch is by definition a record of a computation at a point in time. Nothing is expected to keep them equal to a later recomputation, because they are an audit fact, not a cache. This is option B of this intent, already implemented correctly elsewhere in the repo. |

**Searched and found clean.** `PublicKey` and `SerialNumber` on `Terminal` (inputs, not derived).
`MacAddress`, `IpAddress`, `Latitude`/`Longitude`, `BatteryLevel`, `SignalStrength`, `Temperature`,
`Uptime`, `LastRebootTime` (telemetry reported by the device, not computed from other columns).
`ReprintCount`, `EmployeeCount` (independent counters, no formula). Payment's `TotalAmount` (the
transacted figure, an input to the MAC rather than a copy of anything).

**What the sweep changes about this intent.** Finding 3 is worth more than finding 1. The imprint
drifting produces a false tampering alarm on an endpoint whose `[Authorize]` is commented out; the
volume counters mean a documented per-PDV spending limit does not exist in practice, on a payment
platform. Neither is a reported incident, and both should be sized before either is scheduled, but if
only one gets done it should not be the imprint. Finding 2 is a five-minute deletion once someone
confirms nothing external reads `ConfigurationHash` off the DTO or the gRPC contract.

---

# STEP 1 BUILT — 2026-09-14

**The requester was right, and the problem was bigger than staleness.** `Terminal.Imprint` has four
producers writing three mutually incompatible formats — 44-char Base64 SHA-256 from the back office,
64-char hex from the AuthServer's SoftPOS binding, and a literal `IMPRINT_<random8>` from the Excel
importer — and had exactly one consumer comparing it for equality. It was never one value that went
stale; it is an unconstrained free-text column that only looks derived.

**One line bought the entire behavioural benefit.** `TPEAuthenticationAppService.cs:396` now
recomputes from `SerialNumber + MacAddress` instead of reading the stored column. Every other path
that decides anything — initiate-auth and verify-reference, both legs — already recomputed and ignored
the column, so this simply stops being the exception.

What that fixes: a device re-provisioned through `SetSoftPosDeviceCodeAsync` reported
"Hardware imprint mismatch" forever after, because the serial changed and the stored imprint did not.
A tampering signal that fires on an ordinary admin action trains people to ignore it. The format
incompatibility between the four producers also stops mattering, and an environment DB copy carrying
a foreign salt becomes harmless.

Three tests, **mutation-proven** — restoring the stored-column read fails
`AStoredImprintThatWentStale_DoesNotReportTampering` and only that one. The blank-serial case is
skipped rather than reported, or every SoftPOS row would look tampered with.

## Step 2 — dropping the column — is NOT done, and the verification pass explains why

The analysis claimed the stored column was load-bearing in exactly one place. **Overstated.** The
verifier found other production reads that a drop would break:

| Read | Effect |
|---|---|
| `EfCoreTerminalRepository.cs:161` | SQL filter `e.Imprint.Contains(imprint)` — changes which rows a back-office search returns |
| `EfCoreTerminalRepository.cs:134` | same column inside the free-text filter |
| `POSAuthenticationApplicationAutoMapperProfile.cs:109` | projected into `GetTerminalByCodeResponse` — it is on a **cross-service gRPC contract** |
| `apps/web/.../Index.cshtml.cs:188` | written into the Terminals `.xlsx` export |

The defensible claim is the narrower one: **the only read that feeds a security decision was
`TPEAuthenticationAppService.cs:396`**, and that one is now gone. The rest are search filters and
contract projections, which a drop has to answer for separately — keep the DTO and proto fields and
populate them from a value resolver, never renumber `imprint = 21`.

So step 2 is a contract change to be reviewed on its own merits, not a mechanical cleanup. Left
scheduled, not done.

---

# DECISION — 2026-09-15: keep the column, stop using it

> "dont delete the imprint colums just dont use it"

**Step 2 is cancelled, not deferred.** The column stays. No migration, no drop, no contract change —
and that resolves every objection the verification pass raised against dropping it, because the two
search filters, the gRPC projection and the xlsx export all keep working untouched.

What the decision actually asks for is already done. Step 1 removed the only read that *decided*
anything, so the column is now exactly what it should be: a recorded value, carried on contracts and
searchable, that nothing trusts. The remaining reads are a back-office search filter
(`EfCoreTerminalRepository.cs:134,161`), a gRPC projection
(`POSAuthenticationApplicationAutoMapperProfile.cs:109`) and an export
(`apps/web/.../Index.cshtml.cs:188`) — all display and lookup, none of them a decision.

**The line that must not come back** is a comparison against `terminal.Imprint`.
`AStoredImprintThatWentStale_DoesNotReportTampering` is mutation-proven against exactly that: restore
the stored-column read and it fails, alone. That test is the guard, and it is cheaper than a schema
change.

**Status: CLOSED.**
