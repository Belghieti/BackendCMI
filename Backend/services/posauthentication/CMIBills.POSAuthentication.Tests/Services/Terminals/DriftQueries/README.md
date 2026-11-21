# IsSoftPos / TerminalTypeId drift — live-data baseline

Two files in this folder, one per dialect, both read-only:

| file | environments |
|---|---|
| `issoftpos_drift.postgres.sql` | dev / `.131` / `.132` — PostgreSQL, database `CMIBills` |
| `issoftpos_drift.oracle.sql`   | **QA — `172.16.13.170/BDEV19C`, schema `QACMIBILLS`, Oracle 19c** |

They answer one question: **do live terminals already disagree with themselves about being a SoftPOS?**

---

## Why this exists

A terminal carries two independent answers to "is this a SoftPOS?".

* `Terminals."TerminalTypeId"` — an FK into `TerminalTypes`, whose seeded rows are named `TPE` and `SoftPOS`.
* `Terminals."IsSoftPos"` — a boolean derived **once, at creation**, in
  `TerminalsAppService.CreateWithActorAsync`:

  ```csharp
  bool isSoftPos = string.Equals(input.TerminalTypeCode, "SoftPOS", StringComparison.OrdinalIgnoreCase);
  ```

`TerminalTypeId` is not an input to that expression, and nothing reconciles the pair afterwards. Two
mechanisms therefore push rows apart, and both are already characterized in code:

1. **Creation.** The back-office CreateModal sends `TerminalTypeId` and no `TerminalTypeCode`, so a
   terminal whose type *is* SoftPOS is stored with `IsSoftPos = false`. No error, HTTP 2xx.
   (`TerminalIsSoftPosDriftGateTests`, `TerminalCreateWithActorCharacterizationTests` B12/B13.)
2. **Migration.** `20260723120000_AddTerminalIsSoftPos` is a bare `AddColumn` with
   `defaultValue: false` and **no backfill**, so every terminal that predates it is `false` whatever
   its type. (`TerminalPersistenceModelCharacterizationTests` B40.)

And drift is **permanent**: no update path can change `IsSoftPos`, not even one that changes
`TerminalTypeId` (B32), the DTO does not expose the flag so the UI cannot show it (B21), and
`SetSoftPosDeviceCodeAsync` gates on the flag, so a drifted SoftPOS can never be activated (B33).

> The decoupling itself is deliberate — `Terminal.IsSoftPos`'s own XML doc says the TerminalType Guid
> is seeded randomly per environment and so "cannot be relied on for this decision". What is missing
> is not the flag; it is anything that keeps the flag and the FK **consistent** once both are stored.

**Code proves drift is reachable. Only data proves whether it has already happened.** Run these
queries **before** the multi-merchant model changes land in an environment — otherwise any drift
found later gets attributed to that work.

---

## The code half of this gate

`../TerminalIsSoftPosDriftGateTests.cs` — runs entirely in memory, always, with no database and no
opt-in flag. It drives the real `CreateWithActorAsync` over the full
`TerminalTypeCode × TerminalTypeId` cross product and pins that the answer depends on the code
alone. The day someone makes the derivation consider `TerminalTypeId`, that test goes red in CI.

The two halves are not interchangeable. Don't let a green CI stand in for a baseline that was never
captured.

---

## How to read the output

Each script has the same four numbered queries plus, on Oracle, a `Q-PRE` type check.

| query | what it is | clean looks like |
|---|---|---|
| `Q0` | the seeded `TerminalTypes` rows and their per-environment Guids | two rows: `TPE`, `SoftPOS` |
| `Q1` | **census** — the cross-tab, every non-deleted terminal by (type, `IsSoftPos`) | exactly two buckets: `('TPE', false, n)` and `('SoftPOS', true, m)` |
| `Q2` | **the gate** | **zero rows** |
| `Q3` | detail — the individual drifted terminals | not run (`Q2` was empty) |
| `Q4` | fallback cross-tab on the raw Guid, for the day the services stop sharing one database | — |

`Q2` returning rows is the finding. Its `classification` column says which way each row is broken:

* **`softpos-type-but-flag-false`** — by far the most likely. The terminal *is* a SoftPOS in the
  reference data, but the flag says no. Operationally it cannot log in through the SoftPOS flow, it
  cannot be device-bound via `SetSoftPosDeviceCodeAsync`, and it was issued a hardware imprint and
  forced to carry a SerialNumber at creation.
* **`non-softpos-type-but-flag-true`** — the inverse. A hardware terminal that authenticates as
  SoftPOS and gets `clientType=SoftPos` baked into its session token.
* **`unresolvable-type-id`** — `TerminalTypeId` matches no `TerminalTypes` row, usually the all-zero
  Guid that `TerminalManager.CreateFlexibleAsync` substitutes when the request omits the field. Not
  drift in itself, but the pair cannot be checked for those rows — count them and say so.

`Q3` exists for one argument in particular: **`CreationTime`**. Compare it against the date the
multi-merchant branch was first deployed to that environment. Rows older than the deploy are the
pre-existing baseline, full stop.

---

## Running it

Credentials are **not** in this repo and must not be added to it. Take them from the environment's
own configuration or from ops, and pass them in at the shell.

### Dev / `.131` / `.132` — PostgreSQL

```bash
psql "host=<HOST> port=5432 dbname=CMIBills user=<USER> password=<PASSWORD>" \
     -f issoftpos_drift.postgres.sql
```

No `psql` on the box? The same file runs unchanged through `psycopg2`, splitting on `;`.

### QA — Oracle 19c

QA does **not** run the baked PostgreSQL connection strings: it runs Oracle via
`Database__Provider=Oracle` and the `Or_*` connection strings. There is no Oracle client installed on
the dev machines and none is needed — `python-oracledb` in **thin** mode speaks the protocol
directly:

```bash
pip install oracledb
```

`oracledb` executes **one statement per `execute()`** and rejects a trailing semicolon, so paste the
query you want rather than feeding it the whole file. SQL\*Plus / SQLcl / DBeaver take the file as-is.

```python
import oracledb   # thin mode: no Oracle Instant Client required

GATE = """
SELECT ...            -- paste Q2 from issoftpos_drift.oracle.sql, without the trailing ';'
"""

with oracledb.connect(user="<USER>", password="<PASSWORD>",
                      dsn="172.16.13.170:1521/BDEV19C") as con, con.cursor() as cur:
    cur.execute("ALTER SESSION SET CURRENT_SCHEMA = QACMIBILLS")
    cur.execute("ALTER SESSION SET NLS_TIMESTAMP_FORMAT = 'YYYY-MM-DD HH24:MI:SS'")
    cur.execute(GATE)
    rows = cur.fetchall()

print(f"{len(rows)} drift bucket(s)")   # 0 == clean
for row in rows:
    print(row)
```

Three Oracle differences are already handled inside the `.oracle.sql` file, and are the reason a
copy of the PostgreSQL text will not run there:

* identifiers are mixed case and **must stay quoted** (`"Terminals"`, `"IsSoftPos"`) — unquoted names
  fold to upper case and fail with `ORA-00942` / `ORA-00904`;
* there is **no boolean type** on 19c, so `IsSoftPos` / `IsDeleted` are `NUMBER(1)` holding `0`/`1`
  — `Q-PRE` verifies this before you trust anything downstream;
* **`GROUP BY` by position does not exist on 19c** (it arrived in 23ai), so every grouped expression
  is written out in full.

One more, for reading `Q3`: Guids are `RAW(16)` written by .NET `Guid.ToByteArray()`, which is
**mixed-endian** relative to the textual form. `RAWTOHEX` output will not match a Guid string you
copied out of the API. Compare ids to each other; never to a hand-typed Guid.

---

## After you run it

1. Paste the full `Q0`–`Q2` output — and `Q3` if `Q2` was non-empty — into the S0.3 baseline record,
   with the environment name and the date.
2. If `Q2` is non-empty, that is **pre-existing drift**. Record it; do not attribute it to the
   multi-merchant work, and do not quietly repair it.
3. Repair needs its own decision, because there is no API path that can do it (B32) — it would be a
   data fix, and getting it backwards flips a live terminal onto the wrong authentication flow. Not
   part of this baseline.
