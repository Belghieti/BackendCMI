# One terminal code, many devices — keep the id unique, let the code repeat

**Date:** 2026-09-14 · **Asked for by:** Ibrahim Lamrabet · **Status:** design agreed, implementation in progress

> can we keeep the id unique but the code not man and how will handel the get by code calls man

## The decision

A SoftPOS merchant gets **one CMI terminal code** and **N device rows**, one per phone. Each row keeps
its own primary key; only `ExternalTerminalId` repeats.

```
Terminals.Id = ActorId              unique  (unchanged)   one Actor per phone -> one ntfy topic per phone
Actors.Code                         unique per type        DECOUPLED from the CMI code
ExternalTerminalId                  REPEATS                drop IX_Terminals_ExternalTerminalId_Active
SerialNumber                        unique globally        the device discriminator, and the login key
(ExternalTerminalId, SerialNumber)  unique                 a device's natural identity
```

### Why this shape and not the obvious one

The obvious reading of "unique by actor id, pdv id and serial" turns out to be a tautology.
**`Terminals.Id` and `Terminals.ActorId` are the same GUID** — not a foreign key, the same value,
assigned twice by `TerminalManager.Extended.cs:88-90`:

```csharp
var terminal = new Terminal(
    actorId,          // Id
    actorId,          // ActorId
    finalPdvId ?? Guid.Empty,
```

Verified on all 17 live rows on `.132`, and named as an invariant in **nine** places across Payment
and MerchantConfiguration — for example `PaymentsAppService.Extended.cs:540-544`: *"The two are the
same value under this system's invariant `Terminals.Id == ActorId`."*

So `UNIQUE(ActorId, PdvId, SerialNumber)` is `UNIQUE(Id, …)` — the primary key. It can never fail, and
it would not have stopped the `dev-cmi` duplicate serial. The load-bearing half of the intent is the
other one: **the code repeats, the id does not.**

### What this buys over sharing the Actor

Sharing one Actor across devices — the shape ADR-001 and ADR-002 rejected — fails on five counts. This
design avoids all of them because every phone keeps its own `Id`/`ActorId`:

| | Sharing the Actor | This design |
|---|---|---|
| Second phone's insert | violates `PK_Terminals`; the catch handler then deletes the Actor phone 1 is using | fine — distinct ids |
| ntfy topic (`.../{actorId}`) | one topic for N phones; every payment buzzes every phone | one topic per phone |
| Deleting one phone | actor cleanup strips menu, modes, methods and topic from the survivors | scoped to that phone |
| `AuthRequirementEnforcer:95` session↔body binding | passes trivially — B's body equals A's claim | still discriminates |
| Per-device menu | unrepresentable — `(ActorId, MenuLineId)` is unique | one row per phone, as today |

`vw_terminal_configuration2` is unaffected either way: it keys on `t."Id"` and only *projects*
`ExternalTerminalId`.

### The decoupling that makes it work

`Actor.Code` equals `ExternalTerminalId` today for every real terminal. If the terminal code repeats,
so would the Actor code — and `ActorsAppService.Extended.cs` **refuses** a duplicate
`(Code, ActorTypeId)` on create, so provisioning phone 2 would throw.

**Each device's companion Actor therefore gets its own code.** The CMI code lives on
`ExternalTerminalId` alone. This also means the proposed `UNIQUE(Actors.Code, ActorTypeId)` constraint
survives intact rather than having to be weakened.

## The hard part: get-by-code

`GetTerminalByCode` is **singular by type** — `rpc GetTerminalByCode(GetTerminalByCodeRequest) returns
(GetTerminalByCodeResponse)`, one `string code`, one message back. The proto is copied verbatim into
**five** projects, which all have to move together:

- `services/posauthentication/.../Grpc/OutBound/Protos/posauthentication.proto`
- `services/payment/.../Grpc/InBound/Protos/posauthentication.proto`
- `services/merchantconfiguration/.../Grpc/InBound/Protos/posauthentication.proto`
- `services/posauthclient/POSAuthClient/Protos/posauthentication.proto`
- `apps/auth-server/.../Grpc/InBound/Protos/posauthentication.proto`

The root cause behind almost every downstream break is one line —
`POSAuthenticationGrpcService.cs:35`:

```csharp
var terminal = await _terminalRepository.FirstOrDefaultAsync(t => t.ExternalTerminalId == request.Code);
```

`FirstOrDefaultAsync` with no ordering. Today the unique index guarantees one row. Drop it and this
returns an arbitrary sibling, and **which one can change between calls**.

### The rule adopted

**A lookup by code alone is only legal when it cannot be device-specific.** Everywhere a device is
acting, the serial travels with the code and the pair resolves the row.

`GetTerminalByCodeRequest` gains an optional `serial_number`. The resolver then:

| Request | Rows matching | Result |
|---|---|---|
| code + serial | 1 | that row |
| code + serial | 0 | `NotFound` with a code |
| code only | 1 | that row — unchanged behaviour |
| code only | >1 | **`FailedPrecondition` with `POSAuth:Terminal:AmbiguousCode`** — never an arbitrary pick |

Refusing loudly is the point. The failure this replaces is silent, and it lands on money paths.

## What breaks, by severity

Measured by a repo-wide sweep (418 occurrences across 113 files triaged).

### Throws, or blocks the feature outright

| Site | What happens |
|---|---|
| `TerminalsAppService.Extended.cs:913` | `FindAsync` duplicate-code guard **refuses to create phone 2**. The feature is unreachable through the only back-office create route. Must be re-scoped to `(code, serial)`. |
| `PaymentsAppService.Extended.cs:1064` | `InitiatePaymentAsync` (TPE_PUSH) compares the resolved row's serial to the device's. Arbitrary row ⇒ **`TERMINAL_SERIAL_NUMBER_MISMATCH` for every phone but one.** |
| `AuthRequirementEnforcer.cs:95` | Session↔body binding compares the code-resolved actor id to the session claim ⇒ hard deny on extractive and declarative. |
| `PaymentsAppService.Extended.cs:495` | `RetrieveLastBillFatourati` requires `named.Id == sessionTerminalId` ⇒ `PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER`. |
| `etc/docker/set-terminal-serial.sh:89` | Refuses unless exactly one row. The provisioning tool stops working on exactly the rows this is for. |

### Silently wrong — the dangerous half

| Site | What happens |
|---|---|
| `OwningOperatorResolver.cs:52` | code → PDV → **operator `ActorCode` = AquereurID**, which selects the Fatourati MAC signing key. If two devices on one code ever sit under different PDVs, **payments are signed as and settled to the wrong merchant.** Worst outcome in the inventory. |
| `TerminalsAppService.Extended.cs:263` | `VerifyTerminalAsync`, the anonymous enrolment endpoint. Can bind **phone B's public key onto phone A's row**. `TerminalVerificationRequestDto.SerialNumber` already exists and is already sent — it is simply not read on this branch. |
| `EfCorePaymentRepository.Extended.cs:53,75,116,268,299` | Five queries partition payments by `TerminalRef`, the **code**. Phones cross-read and **cross-cancel each other's payments**. |
| `PaymentsAppService.Extended.cs:903` | `EnsureReturnedTerminalCodeMatchesPayment` — the guard that stops one terminal acting on another's payment — **silently becomes a no-op between siblings**, because both echo the same code. |
| `SoftPosLoginAppService.cs:202` (auth-server) | `terminalCodes.First()` then an arbitrary row, then a **device-binding write**. |
| `etc/docker/clear-terminal-keys.sh:96` | No `rowcount` guard — clears the public key on **every sibling at once**. |

### The payment fix is simpler than it looks

The five leaking queries key on `TerminalRef` (the code). `Payment.TerminalId` holds the row GUID and
is **already populated on every one of the 4 105 payments on `.132`** — zero code-only rows. So they
re-key onto the GUID with **no backfill and no new discriminator**. `ApplyTerminalScope` and
`FindNextPendingByTerminalAsync` already work this way.

### Format constraint that rules out the easy escape

`PaymentsAppService.Extended.cs:2234` does `long.TryParse(ExternalTerminalId, …)` and the aggregator
client refuses `<= 0`. **Any suffix scheme — `18000003-A`, `18000003#2` — is refused on the aggregator
path.** The code stays numeric; the serial is the discriminator. This is also why `DEV-{serial}` host
codes can never take that path, which the code already acknowledges.

### Clean — verified, no change needed

`services/notification` · `gateways/*` · `services/shared` · `services/shared-authorization`
(carries `Actors.Code`, a different column) · `services/posauthclient` runtime (works from the
`terminal_id` GUID claim) · `creances`, `reconciliation`, `tpe-configuration`, `integration` ·
`vw_terminal_configuration2` (keys on `t."Id"`) · the terminal-config cache (GUID-keyed) · every
`ToDictionary`/`GroupBy` in the repo (not one is keyed on the code) · acquirer identity, Fatourati MAC
key, payment references, receipts, refunds, reconciliation.

## Multi-merchant is excluded from code sharing

**The Host/Hosted axis does not move.** Sharing exists for one case — N SoftPOS phones of one
merchant, which are **Standalone** rows. Host and Hosted are the other axis, one box carrying N
merchants, and both of their resolution paths look a terminal up **by code and expect one row**:

- `ValidateDeclaredMerchantAsync:806` resolves a declared merchant by code, then checks
  `hosted.ParentTerminalId != host.Id`. An arbitrary sibling here refuses a correct declaration with
  `HOSTED_TERMINAL_ON_ANOTHER_HOST`.
- `ResolveEnrollingHostAsync:781` falls back to the code when app2app sends no serial, and hands back
  **the box** — everything after it trusts that row.

So the rule is by role, not by merchant:

| Role | Code rule | Error code on a clash |
|---|---|---|
| **Host** | globally unique (and `DEV-{serial}`, unique by construction anyway) | `POSAuth:Terminal:DuplicateExternalId` — unchanged |
| **Hosted** | globally unique | `POSAuth:Terminal:DuplicateExternalId` — unchanged |
| **Standalone** | may repeat, but only across Standalone rows of the **same PDV** | `SharedCodeBelongsToAnotherMerchant` |

A Standalone may not squat a code a Hosted row holds either — that is the `ParentTerminalId != null`
clause in the guard, and it is what keeps `ValidateDeclaredMerchantAsync` unambiguous.

`ResolveEnrollingHostAsync` additionally refuses an ambiguous code rather than choosing a box. Belt
and braces: with only Standalone rows able to share, that fallback should already resolve one row.

## Payment and MerchantConfiguration impact review

Asked before deploying: would the Payment and MC flows be affected? **Yes — three ways, all found
before shipping and all now fixed.** None of them was caught by the existing suites.

### 1. Payment cancel and last-bill would have broken on a multi-merchant box

The first cut narrowed those queries by `CurrentSessionTerminalId()`. That is wrong: a payment row is
banked against the **merchant's** terminal while the session belongs to the **box** that took it. The
code says so itself — `LogMerchantAttribution` takes `merchantTerminalId` and `sessionTerminalId` as
separate arguments and logs `IsHostedOnAnotherTerminal`. A host would have been unable to cancel or
read back a payment it took for one of its own merchants.

**Fixed** by narrowing to the caller's **box** via the existing
`IAccessibleActorScopeResolver.ResolveBoxTerminalIdsAsync`, which returns `{ terminalId }` for a
Standalone or Hosted row — every SoftPOS phone, so the cross-device fix is untouched — and
`{ host + its hosted merchants }` for a Host. The repository's existing `ApplyTerminalScope` takes the
set, so the predicate is reused rather than rewritten.

### 2. MerchantConfiguration would have been refused outright

`OwningOperatorResolver:52`, `PointsOfServiceManager:201` and the Bills/Billers catalogue all call
`GetTerminalByCodeAsync(code)` and **cannot pass a serial** — their request DTOs do not carry one. The
first resolver refused any shared code with `AmbiguousCode`, which would have broken the extractive
catalogue and the operator resolution for exactly the merchants this feature is for.

**Fixed** by making the refusal narrower, and the reason is the create guard: a shared code is
guaranteed to sit on **one** point of service, so every sibling resolves to the same merchant, the
same operator and the same `AquereurID`. Merchant-level questions are therefore answerable from any
of them. The resolver now refuses only when the siblings disagree about the **merchant** — which the
create path prevents, but direct SQL and the gRPC update path do not, and which is precisely the case
where picking one would sign with the wrong Fatourati key. Otherwise it answers from the oldest row,
ordered so the answer is stable between calls, which the previous unordered `FirstOrDefaultAsync`
never was.

### 3. Extractive and declarative would have denied phone 2

`AuthRequirementEnforcer:95` refuses a request whose body-resolved terminal actor differs from the
session claim. With a shared code and no serial the resolver returns a sibling, so phone 2 naming its
own code would have been denied.

**Fixed** with `ResolveNamedTerminalAsync`: resolve by code as before, and re-resolve from the session
only when the row that came back is a *standalone* row that is not the caller — the shared-code case.
A hosted row that differs from the session is the legitimate box-names-its-merchant shape and is left
alone. `InitiatePayment` sidesteps all of it by passing `input.SerialNumber`, which its DTO already
carries, so the push path names the exact device.

**The common path takes no extra call.** One device on a code, or no terminal session, and the first
lookup is already the right row — which is every terminal in the fleet today. That was not a
judgement call: `MultiMerchantPaymentBindingTests.StandaloneTerminal_UnderASessionForItself_IsUnaffectedByEveryCheckInThisFile`
asserts the standalone path makes **no** `GetTerminalByIdAsync` call, and it failed on the first
version of this fix. It passes now.

### Verified clean

Fatourati MAC signing, `AquereurID` derivation, payment references, receipts, refunds and
reconciliation carry no terminal component and are unaffected. The terminal-configuration view keys
on `t."Id"` and only projects the code. The menu and bill group inherit from the PDV.

## Build status — 2026-09-14

**Full test gate, every project in `etc/git-hooks/test-gate.projects`: 1 611 passed, 2 failed.**

| Project | Result | Passed |
|---|---|---|
| `CMIBills.POSAuthentication.Tests` | PASS | 515 |
| `CMIBills.Payment.Tests` | PASS | 674 |
| `CMIBills.MerchantConfiguration.MenuTests` | PASS | 328 |
| `CMIBills.Shared.Tests` | PASS | 49 |
| `POSAuthClient.Tests` | PASS | 37 |
| `CMIBills.IdentityService.Tests` | PASS | 5 |
| `CMIBills.AdministrationService.Tests` | **FAIL 2** | 3 |
| 11 others | EMPTY — declare no `[Fact]`/`[Theory]` | — |

**The two failures are pre-existing and were proven so, not assumed.** `DemoController_Tests.HelloWorld`
and `PermissionAppService_Tests.Should_Get_Permissions` fail identically on pristine code with this
work stashed (`git stash push -u`, re-run, same two, same counts). Neither test nor the
AdministrationService project references anything this change touches.

**The three multi-merchant exclusion tests were mutation-proven**, because a guard that is never
exercised passes just as greenly as one that works. Disabling the role branch failed
`HostedRowWithADuplicateCode` and `HostedRowSharingACodeOnTheSameMerchant`; dropping the
`ParentTerminalId` clause failed `StandaloneSharingAHostedRowsCode`. Both mutations reverted.

Pre-flight gates Q1b and Q1c both return zero rows on `.132`.

| # | Item | State |
|---|---|---|
| 1 | Migration `20260914120000_AllowSharedTerminalCodePerDevice`, both dialects | **done** |
| 2 | `serial_number` on `GetTerminalByCodeRequest`, all five protos | **done** |
| 3 | `GetTerminalByCode` resolver — pair, single, or refuse | **done** |
| 3 | `AmbiguousCode` + `SharedCodeBelongsToAnotherMerchant` error codes | **done** |
| 4 | Create guard: Standalone may share within one merchant; Host/Hosted unchanged | **done** |
| 4 | Both serial guards `FindAsync` → `AnyAsync` | **done** |
| 4 | `ResolveEnrollingHostAsync` refuses an ambiguous code | **done** |
| 4 | `VerifyTerminalAsync` resolves by (code, serial), refuses ambiguity | **done** |
| 5 | Five payment queries narrowed to the calling device | **done** |
| 6 | `clear-terminal-keys.sh` refuses a multi-device code without `ALL_DEVICES=1` | **done** |
| 7 | Pre-flight: Q1 inverted to informational, Q1b and Q1c added as the new gates | **done (PostgreSQL)** |
| 8 | Oracle twin of the pre-flight (Q1b/Q1c) | **pending** |
| 9 | Oracle twin of the migration on `release/v1.0.5` | **pending** |
| 10 | Migration test, sibling of `TerminalParentTerminalIdMigrationTests` | **pending** |
| 11 | Device discriminator on `TpePushPayloadBase` | **pending — needs the TPE team** |
| 12 | Actor code decoupled from the terminal code on create | **pending** |
| 13 | Postman collection (REQ-06) | **pending** |

### Item 11 is the one that still bites

`TpePushPayloadBase` carries `(TerminalCode, PdvCode)` and its own comment says that pair *"already
identifies the hosted terminal uniquely"*. That premise is now false. The ntfy topic is per device, so
the push still reaches the right phone — what is missing is a field letting the phone confirm the
message is for it. It is a wire-contract change and needs the TPE app to move with it, so it is not
something to slip in unilaterally.

### Two things found on the way, not fixed here

`clear-terminal-keys.sh` defaults `APPLY=1`, so it writes unless told otherwise — the opposite of the
house rule that every data script previews by default. Left alone deliberately: changing a script's
default write behaviour is its own change with its own review, not a side effect of this one.

The `dev` model snapshot for POSAuthentication is stamped **Oracle** (namespace, provider annotation,
`SerialNumber` typed `NVARCHAR2(100)`) while the active chain beside it is Npgsql. Both migrations in
this story were written by hand for that reason. Reconciling the snapshot is its own task.

## Order of work

1. **Schema** — drop the code's unique index; add `SerialNumber` unique (live, non-empty); add
   `(ExternalTerminalId, SerialNumber)` unique. Per dialect, hand-written, one story per migration.
2. **gRPC contract** — optional `serial_number` on the request, all five protos, and the resolver rule
   above. This is the root cause; most of §2 follows from it.
3. **POSAuth guards** — re-scope the create guard; read the serial in `VerifyTerminalAsync` and the two
   host-resolution fallbacks.
4. **Payment money paths** — re-key the five repository predicates onto `TerminalId`; add a device
   discriminator to `TpePushPayloadBase`; restore `EnsureReturnedTerminalCodeMatchesPayment`.
5. **Actor decoupling** — stop deriving the Actor code from the terminal code on create.
6. **Ops and pre-flight** — `rowcount` guard in `clear-terminal-keys.sh`; invert the pre-flight Q1
   gate, which currently asserts zero duplicate codes and would read NO-GO forever.

## A correction, and what it cost

**I reported a migration-ledger drift that does not exist.** I read `__EFMigrationsHistory` (1 row)
and concluded POSAuthentication's ledger had drifted from its schema, so `migrate.ps1` must never be
run and the DDL had to be applied by hand.

That table is not this service's history. Each service has its own: `__POSAuthentication_Migrations`
(10 rows) and `__MerchantConfiguration_Migrations` (58 rows), and **both are healthy** —
`20260822090000_AddTerminalParentTerminalId` is recorded exactly as it should be.

The cost was not theoretical. Both services run ABP's runtime migrator at startup, so applying the
DDL by hand left EF with a migration whose objects already existed. **POSAuthentication crashed on
deploy** — `42P07: relation IX_Terminals_SerialNumber_Active already exists` — and stayed down
until the manual DDL was reverted and EF was allowed to apply the migration through the normal path,
which it then did cleanly and recorded at `9.0.4`.

Two things follow, and they are the actual lesson:

- **Read the service's own history table.** `__EFMigrationsHistory` exists in this database but
  belongs to something else, and it looks exactly like a drifted ledger if you assume it is yours.
- **Do not hand-apply what the application applies itself.** `etc/docker/apply-shared-terminal-code.sh`
  was written on the wrong premise and has been deleted rather than left to mislead.

MerchantConfiguration differs in one way worth knowing: it calls
`CheckAndApplyDatabaseMigrationsAsync`, which skipped the pending pair rather than applying them, so
its two rows were recorded explicitly after confirming the effects were present and byte-identical.

## Pre-flight, before any of it

`SerialNumber` has no index today and `dev-cmi` already holds `a07b21dfac8182a3` on two live rows, so
step 1 fails there until that is resolved. `.132` is clean on serials.

## Tests

Per REQ-06 this ships with a Postman collection asserting: one merchant with three phones each
transacting independently; a push reaching only its target device; a phone unable to cancel a
sibling's payment; enrolment binding a key to the right row; and a code-only lookup on a shared code
refusing with `AmbiguousCode` rather than picking.
