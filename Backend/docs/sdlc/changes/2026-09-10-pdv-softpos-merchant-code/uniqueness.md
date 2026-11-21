# What is actually unique — Terminals, Actors, PointsOfServices

**Date:** 2026-09-14 · **Asked for by:** Ibrahim Lamrabet, as a blocker on the SoftPOS work

> the uniciti now in terminal is related to the pdvid and teminalcode and sn i guess or what i need to
> know what is the unicitie now related dont forget to check the actor table also man is critical
> cause now in the softpos man the same terminalid and teh same pdvid but only that differ man we need
> to clarify this man that meant that the same terminla and pdv could hav multiple sn instance

Read from the **live `.132` database** (`pg_index` / `pg_constraint`), not from the model, because the
two have drifted before.

> **Companion:** [`live-data.md`](live-data.md) — what the rows actually are, measured the same day.
> It answers the follow-up question ("one per device is fine, how is that supported?") with the
> finding that **PDV `1800000003` already runs four terminals**, and it shows that three of the four
> constraints proposed at the bottom of this page **cannot be applied today** because live data
> already violates them.

## The answer in one line

**A terminal code is globally unique among live rows, so the same terminal code cannot have two
serial numbers.** What has *no* uniqueness at all is the serial number itself.

## Terminals — what exists

| Kind | Name | Definition |
|---|---|---|
| UNIQUE | `IX_Terminals_ExternalTerminalId_Active` | `("ExternalTerminalId") WHERE "IsDeleted" = false` |
| UNIQUE | `IX_Terminals_ParentTerminalId_PdvId_Active` | `("ParentTerminalId","PdvId") WHERE "IsDeleted" = false AND "ParentTerminalId" IS NOT NULL` |
| UNIQUE | `PK_Terminals` | `("Id")` |
| CHECK | `CK_Terminals_ParentTerminalId_PdvId_Role` | the three legal role shapes, below |

The CHECK constraint is what defines a terminal's role, and it allows exactly three shapes:

| Role | `PdvId` | `ParentTerminalId` |
|---|---|---|
| Standalone | set | null |
| Host (the physical box several merchants share) | null | null |
| Hosted (a merchant standing on a box) | set | set |

### What is NOT unique

- **`SerialNumber` — no index, no constraint, nothing.** The column is only `IsRequired()` with a max
  length.
- **`(PdvId, ExternalTerminalId)`** — no such index, and none is needed: `ExternalTerminalId` alone is
  already unique among live rows.
- **`PdvId`** on its own — correctly so. A point of service has many terminals.

## Answering the SoftPOS question directly

**Can the same terminal code and the same PDV carry several serial numbers?** No. One live row per
terminal code, and a row holds exactly one `SerialNumber`. The model has no way to express "one
logical terminal, several devices".

**What IS possible today:**

1. One PDV with many terminals, each its own code and its own serial. Normal and intended.
2. **Two different terminals holding the same serial number.** Nothing stops it. This is not
   theoretical — it is live on `dev-cmi` right now, where two rows hold `a07b21dfac8182a3`.

### Why (2) is the urgent part

`softpos-login` identifies a device by its **serial number alone**:

```csharp
// SoftPosLoginService.cs:171
var terminal = await _terminalRepository.FindAsync(t => t.SerialNumber == input.SerialNumber);
```

ABP's `FindAsync(predicate)` is a `SingleOrDefault`. Two matching rows do not make the login pick one
— **they make it throw**, and the controller turns that into a generic 401 with no code and nothing in
the log. So the single factor that authenticates a SoftPOS device is the one column in this table with
no uniqueness guarantee, and duplicating it breaks login for **both** boxes at once, silently.

Application code does check for a duplicate serial on create (`TerminalsAppService.Extended.cs:962`,
`:985`) and on some update paths (`:1469`, `:1603`). That is a TOCTOU race between two concurrent
creates, and it is bypassed entirely by any out-of-band write — which is how `dev-cmi` got into its
current state.

## Actors — the part you asked me not to forget

**`Actors` has a primary key and nothing else.** No unique index on `Code`, none on
`(Code, ActorTypeId)`.

Yet the application refuses a duplicate `(Code, ActorTypeId)` on both create and update
(`ActorsAppService.Extended.cs:118`, `:139`). Same shape as the serial: a rule enforced in C# with no
database backstop, so it races and it is bypassable.

**`PointsOfServices` has a primary key and nothing else either** — not even on `ActorId`, which every
lookup treats as the PDV's identity.

## What I would change, and what needs your decision

**Add the missing constraints.** A partial unique index on `SerialNumber` where the serial is non-empty
and the row is live, matching the existing `…_Active` pattern. Same for `Actors (Code, ActorTypeId)`
and `PointsOfServices (ActorId)`. Each has to be written per dialect, since PostgreSQL's partial index
and Oracle's function-based equivalent are not translations of each other — the existing migration is
the template.

**This will fail to apply while duplicates exist.** That is the point, and it is also why the
`dev-cmi` duplicate has to be cleaned first. A pre-flight query per environment before the migration
runs.

**The question only you can answer:** does SoftPOS need one logical terminal with several devices? If
yes, this model cannot express it, and the answer is not a looser constraint — it is either one
terminal row per device, or a device table. Note that the multi-merchant work explicitly **rejected** a
device table and chose physical plus virtual terminal rows instead, so reopening that is a real
decision rather than an implementation detail.

If the answer is no, one device per terminal, then the serial is an identity and it should be unique,
and the only reason it is not is that nobody wrote the index.
