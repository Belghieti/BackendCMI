# What the data actually looks like — measured on `.132`, 2026-09-14

Companion to [`uniqueness.md`](uniqueness.md). That file says what the schema *declares*. This one says
what the rows *are*. Read from the live PostgreSQL database (`192.168.88.131/CMIBills`), read-only,
scripts in the session scratchpad (`terminal_population.py`, `dup_detail.py`, `dup_detail2.py`).

Written before the architecture and schema proposals, so those are argued against real rows rather
than against the model.

## The headline: one-row-per-device is already running

**PDV `1800000003` has four live terminals right now**, each with its own terminal code and its own
serial number:

| Terminal code | Serial | What it is |
|---|---|---|
| `18000002` | `N860W0B4946` | physical TPE |
| `18000003` | `06e2ab6a934d214f` | SoftPOS |
| `18000004` | `R5CWC27YRHY` | SoftPOS |
| `18000023` | `a07b21dfac8182a3` | SoftPOS |

This is the shape the question was asking about, and nothing in the schema resisted it. "One terminal
row per device" is not a model that has to be built — it is the model that is already in use.

Across the whole population:

| Terminals on the PDV | Number of PDVs |
|---|---|
| 1 | 9 |
| 2 | 2 |
| 4 | 1 |

## Role shapes in use

| Role | Live rows |
|---|---|
| Standalone (`PdvId` set, no parent) | **17** |
| Host (neither set) | 0 |
| Hosted (both set) | 0 |

Every live terminal is Standalone. The Host/Hosted machinery from the multi-merchant work — the
CHECK constraint, the `(ParentTerminalId, PdvId)` unique index, the self-referencing foreign key —
is built and carries **no rows**. Any proposal that leans on it is leaning on an untested path.

## What holds this data together: almost nothing

Every constraint that exists on the three tables, from `pg_constraint`:

| Table | Foreign keys | Unique constraints | Checks |
|---|---|---|---|
| `Terminals` | 1 — `ParentTerminalId → Terminals.Id` | — | `CK_Terminals_ParentTerminalId_PdvId_Role` |
| `PointsOfServices` | **none** | **none** | **none** |
| `Actors` | **none** | **none** | **none** |

(The two partial unique *indexes* on `Terminals` are in `pg_index`, not `pg_constraint` — PostgreSQL
can only express a partial uniqueness rule as an index. They are real and they are listed in
`uniqueness.md`.)

**`Terminals.PdvId` has no foreign key.** It is the column that decides which merchant a payment
belongs to, and the database does not check that it points at anything.

## Three faults this has already let in

### 1. Six of seventeen terminals point at a PDV that does not exist

| Terminal code | Serial | `PdvId` | Actor row exists? |
|---|---|---|---|
| `123456` | `A123456` | `3fa85f64-5717-4562-b3fc-2c963f66afa6` | no |
| `4444` | `2222` | `3a209ea4-…` | no |
| `6262626` | `726262` | `3a20604e-…` | no |
| `77209` | `SN7209` | `3a23a277-…` | no |
| `pdv test` | `pdv test` | `3a1ca892-…` | no |
| `pdvtest` | `pdvtest` | `3a1ca892-…` | no |

These are test rows, and `3fa85f64-5717-4562-b3fc-2c963f66afa6` is Swagger's default GUID — somebody
pressed Execute. That is exactly the point: **a foreign key would have refused all six**, and none of
them needed a bug to get in.

### 2. Two live terminals resolve to six different points of service

`91009108` and `91009109` both carry `PdvId = 3a1c03c2-dd6b-eb90-48a9-4b67ef4926c9`. Six live
`PointsOfServices` rows answer to that `ActorId` (actor code `9900100919`).

`PointsOfServices.ActorId` is the join key every lookup uses — `Terminals.PdvId` joins to
`PointsOfServices.ActorId`, not to `.Id`. With six matching rows, **which point of service those two
terminals belong to depends on which row the query happens to return.** Limits, print mode, bill
group, token TTLs — all of it is read off whichever row wins.

Any lookup written as `FindAsync(p => p.ActorId == pdvId)` throws here, the same `SingleOrDefault`
shape that breaks SoftPOS login on `dev-cmi`.

### 3. Ten actor codes are duplicated, and one of them is not test junk

`Actors` has ten live `(Code, ActorTypeId)` groups with more than one row, despite
`ActorsAppService.Extended.cs:118` and `:139` refusing exactly that pair. Most are obvious junk —
`pdvtest`, `PDVTest`, `test Pdv`, `string`, five rows deep, all created inside the same minute in
October 2025, which is the signature of a form submitted repeatedly.

One group is not junk:

| `Id` | Code | Name | Created | PDVs | Terminals |
|---|---|---|---|---|---|
| `3a1c5e98-…` | `987` | Fatourati | 2025-09-15 | 0 | 0 |
| `3a1ca762-…` | `987` | APP | 2025-09-29 | 0 | 0 |
| `3a1cd6ab-…` | `987` | Test | 2025-10-08 | 0 | 0 |
| `3a209e9f-…` | `987` | FMA | 2026-04-14 | 0 | 0 |

Four live operators sharing code `987`, four different names, spread over seven months. Nothing
points at any of them today, so nothing is broken — but `987` is the Fatourati operator code that
appears in the payment-key work, and a code that is supposed to identify an operator currently
identifies four.

## The consequence, measured: terminal configuration is already wrong for three terminals

`vw_terminal_configuration2` is supposed to return **exactly one row per terminal** — it is the
effective configuration of that terminal. Counting what it actually returns:

| Terminal code | Live PDV rows matching its `PdvId` | Rows the view returns |
|---|---|---|
| `91009108` | 6 | **6** |
| `91009109` | 6 | **6** |
| `11000002` | 1 | **5** |
| every other live terminal | 1 or 0 | 1 |

The grain is broken for three of seventeen live terminals. The view's CTEs join

```sql
FROM "Terminals" t_1
  LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId"          = pos_1."ActorId"
  LEFT JOIN "Operators"        op_1  ON pos_1."ParentActorId" = op_1."ActorId"
```

and neither join key is unique, so either one multiplies rows. There are **three distinct failure
modes**, not one:

1. **Duplicate `PointsOfServices.ActorId`** — `91009108` / `91009109`. Six PDV rows, six config rows.
   25 live PDV rows carry only 20 distinct `ActorId`s.
2. **Duplicate `Operators.ActorId`** — 16 live operator rows, 15 distinct `ActorId`s.
3. **The empty GUID used as a join value** — this is `11000002`, and it is the interesting one.
   Its PDV has `ParentActorId = 00000000-0000-0000-0000-000000000000`, because `Guid` is a
   non-nullable value type in .NET, so "no parent operator" is stored as the zero GUID rather than
   `NULL`. Five `Operators` rows also carry the zero GUID as their `ActorId`. SQL equates them
   happily, and the terminal inherits from all five at once.

Mode 3 is not fixed by any unique index. `NULL` would not have joined; `00000000-…` does. Any PDV
with no parent operator and any operator with no actor will find each other, and the more of them
there are the worse it gets. It needs either a `NULLIF(…, '00000000-0000-0000-0000-000000000000')`
in the join, or the columns made nullable, or both.

`11000002` is the declarative SoftPOS terminal on the `987` chain — not a throwaway row.

### The view also returns every soft-deleted terminal

127 rows for 17 live terminals: **96 of them belong to soft-deleted terminals.** The view has no
`IsDeleted` filter on `Terminals`. A retired phone keeps a live configuration row, which is the
opposite of what retiring it is for.

## What this means for the constraints

`uniqueness.md` proposed adding uniqueness on `SerialNumber`, on `Actors (Code, ActorTypeId)` and on
`PointsOfServices (ActorId)`. Measured against the real rows:

| Proposed constraint | Would it apply to `.132` today? |
|---|---|
| `SerialNumber` unique among live rows | **yes** — no live duplicates. Duplicates exist only among soft-deleted rows (`R5CWC27YRHY` is live once and deleted once), which is the proof the `IsDeleted = false` predicate is not optional |
| `Actors (Code, ActorTypeId)` unique among live rows | **no** — 10 groups violate it |
| `PointsOfServices (ActorId)` unique among live rows | **no** — 1 group of 6 violates it |
| `Operators (ActorId)` unique among live rows | **no** — 16 live rows, 15 distinct `ActorId`s |
| `Terminals.PdvId` foreign key | **no** — 6 rows violate it |

And one fault that **no constraint fixes**: the zero-GUID join (failure mode 3 above). That is a
change to the view's SQL, not to the schema, and it has to ride the same work or `11000002` stays
broken after every index is in place.

So three of the four cannot be applied without a data cleanup first, and the cleanup is the larger
half of the work. `dev-cmi` needs its own pre-flight — its duplicate serial `a07b21dfac8182a3` is a
*fourth* failure, on a constraint that `.132` would accept cleanly.

Serial `a07b21dfac8182a3` is on `18000023` here, and on two rows there. Same serial, different
environments, different problems.

## Table sizes, for cost

| Table | Approx. rows |
|---|---|
| `Payments` | 4 078 |
| `Terminals` | 111 (17 live) |
| `Actors` | 37 |
| `PointsOfServices` | 22 |

Nothing here is large. Every index proposed is instant to build and free to maintain; the cost of
this change is entirely in the data cleanup and in what newly gets refused, not in the DDL.
