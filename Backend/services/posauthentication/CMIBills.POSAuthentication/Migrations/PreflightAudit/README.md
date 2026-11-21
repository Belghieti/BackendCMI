# S2.1 — Pre-flight audit for the multi-merchant migration

> **2026-09-18 — these gates are now ENFORCED AUTOMATICALLY.** Migrations `20260822090000_AddTerminalParentTerminalId`
> (Q1: duplicate terminal code) and `20260914120000_AllowSharedTerminalCodePerDevice` (Q3: duplicate device serial)
> each carry an in-DB pre-flight guard as the FIRST statement of `Up()` — one per dialect. On dirty data the
> migration now aborts with a **named, actionable message** (`RAISE_APPLICATION_ERROR -20822/-20914` on Oracle,
> `RAISE EXCEPTION` on PostgreSQL) instead of a mute `ORA-01452`/`23505` crash-loop inside module init. This file
> stays the **pre-deploy** check and the place to record output — run it BEFORE deploying so a dirty target is
> caught at review time, not at 2 a.m. by a restart loop. Guard contract pinned by
> `CMIBills.POSAuthentication.Tests/Migrations/MigrationPreflightGuardTests.cs`.

**The migration in the folder above — `PostgreSQL/20260822090000_AddTerminalParentTerminalId.cs` —
must not be applied to an environment until these queries come back clean there.**

Two read-only files, one per dialect:

| file | environments |
|---|---|
| `preflight_multimerchant.postgres.sql` | dev / `.131` / `.132` — PostgreSQL, database `CMIBills`, schema `public` |
| `preflight_multimerchant.oracle.sql`   | **QA — `172.16.13.170/BDEV19C`, schema `QACMIBILLS`, Oracle 19c** |

They exist because there is **no database access from the development machine**. The audit could not
be run; it could only be written. That is the whole point of this folder: the queries are reviewed
and committed now, so that whoever *does* have a connection runs the same text that was reviewed,
rather than improvising it at deploy time.

---

## Why an audit is needed at all

The migration does three things to a table that has never carried a constraint beyond its primary
key. Two of them can fail on live data, and one of them can silently change what the data *means*.

1. **Two UNIQUE indexes over existing rows.** `CREATE UNIQUE INDEX` is not additive if the data
   already contains duplicates — it fails (Postgres `23505`, Oracle `ORA-01452`) and takes the whole
   migration down with it. Uniqueness of `ExternalTerminalId` is enforced today in application code
   only, so nothing has ever prevented a duplicate from existing: not a race, not a direct SQL
   insert, not a restore. **Q1** is that gate.

2. **`PdvId` is widened to nullable.** Before: "every terminal has a merchant". After: **`PdvId IS
   NULL` means "this box is a Host and has no merchant"**. That is a change in meaning, not just in
   type. It is safe only if every existing row genuinely has a resolvable merchant — a row carrying
   the all-zero Guid, or a `PdvId` pointing at a deleted Actor, is a third state the model has no
   name for. It passes the new CHECK, so it is classified Standalone, but its merchant does not
   resolve. **Q4** is that gate.

3. **A CHECK constraint.** Adding one to a table that already violates it fails. It cannot fail here
   — see Q5 — but "cannot fail" is a claim about data, and this file is how the claim gets checked
   rather than assumed.

---

## How to read the output

| query | what it is | clean looks like | blocks the migration? |
|---|---|---|---|
| `Q-PRE` / `Q7` | physical column, index and constraint shape | `PdvId` NOT NULL, no `ParentTerminalId`, PK only | — (it tells you whether the migration already ran) |
| `Q0` | census — total / live / soft-deleted terminals | any number; it is the denominator | no |
| `Q1` | **duplicate `ExternalTerminalId`, live rows** | **zero rows** | **YES** |
| `Q2` | null / empty `ExternalTerminalId`, live rows | zero rows | see below |
| `Q3` | duplicate `SerialNumber`, live rows | at most one bucket: the empty serial shared by SoftPOS rows | no |
| `Q4` | **`PdvId` that does not resolve to an Actor** | **zero rows** | **YES** |
| `Q5` | rows violating the intended CHECK | zero — by construction | **YES** if not zero |
| `Q6` | duplicate `(ParentTerminalId, PdvId)` | zero — by construction | **YES** if not zero |

### A non-empty result means

* **Q1 — duplicate `ExternalTerminalId`.** Hard blocker. The migration will abort on
  `CREATE UNIQUE INDEX`. Do **not** relax the index to non-unique to get past it: the index is the
  thing that makes a terminal code a safe routing key for a hosted terminal, and the whole
  multi-merchant push path addresses hosted rows by that code. Resolve the duplicates first, as a
  data decision with the business — one of the two rows is not the terminal anyone thinks it is.
  Note the index ignores soft-deleted rows deliberately, so retiring one of the duplicates is a
  legitimate resolution.

* **Q2 — null or empty `ExternalTerminalId`.** Not a mechanical blocker: both dialects skip
  all-NULL index keys, so these rows do not collide. It is still a finding, because a terminal with
  no code cannot be named by a push payload or by `verify-reference`. Record the count; treat more
  than a handful as a reason to stop and ask why.

* **Q3 — duplicate `SerialNumber`.** Not a blocker and not new — no index on the serial is created.
  Expect exactly one bucket, the empty serial that every SoftPOS row carries (Oracle reports it as
  `<<null>>`, because Oracle stores `''` as NULL). A duplicated **non-empty** serial means two rows
  claim the same physical hardware, which is a pre-existing defect worth its own ticket.

* **Q4 — unresolvable `PdvId`.** Hard blocker, and the one most likely to actually fire, because
  `TerminalManager.CreateFlexibleAsync` substitutes `Guid.Empty` when a create request omits the
  PDV (`var finalPdvId = pdvId ?? Guid.Empty;`) and nothing rejects it afterwards. Such a row is
  already broken today — it just fails quietly. After the widening it becomes actively misleading,
  because `PdvId IS NULL` will be the recognised way to say "no merchant" and the all-zero Guid will
  be an unrecognised second way to say the same thing. Fix the data, or delete the rows, before
  applying. **Do not** convert them to NULL as part of this migration: that would be a backfill, and
  it would turn a broken Standalone row into a Host, which is a different terminal.

* **Q5 / Q6.** Both are zero by construction before the migration — `ParentTerminalId` does not
  exist, and `PdvId` is still `NOT NULL`. A non-zero result means the migration has already been
  applied to this environment, or the schema was provisioned out-of-band and does not match the
  code. Either way, stop and reconcile before doing anything else.

---

## Running it

Credentials are **not** in this repo and must not be added to it. Take them from the environment's
own configuration or from ops, and pass them in at the shell.

### Dev / `.131` / `.132` — PostgreSQL

```bash
psql "host=<HOST> port=5432 dbname=CMIBills user=<USER> password=<PASSWORD>" \
     -f preflight_multimerchant.postgres.sql
```

No `psql` on the box? The same file runs unchanged through `psycopg2`, splitting on `;`.

### QA — Oracle 19c

QA does **not** run the baked PostgreSQL connection strings: it runs Oracle via
`Database__Provider=Oracle` and the `Or_*` connection strings. No Oracle client is installed on the
dev machines and none is needed — `python-oracledb` in **thin** mode speaks the protocol directly:

```bash
pip install oracledb
```

`oracledb` executes **one statement per `execute()`** and rejects a trailing semicolon, so paste the
query you want rather than feeding it the whole file. SQL\*Plus / SQLcl / DBeaver take the file
as-is.

```python
import oracledb   # thin mode: no Oracle Instant Client required

GATE_Q1 = """
SELECT ...          -- paste Q1 from preflight_multimerchant.oracle.sql, without the trailing ';'
"""

with oracledb.connect(user="<USER>", password="<PASSWORD>",
                      dsn="172.16.13.170:1521/BDEV19C") as con, con.cursor() as cur:
    cur.execute("ALTER SESSION SET CURRENT_SCHEMA = QACMIBILLS")
    cur.execute("ALTER SESSION SET NLS_TIMESTAMP_FORMAT = 'YYYY-MM-DD HH24:MI:SS'")
    cur.execute(GATE_Q1)
    rows = cur.fetchall()

print(f"{len(rows)} duplicate external terminal id(s)")   # 0 == clean
```

---

## After you run it

1. Paste the full `Q0`–`Q5` output into the S2.1 audit record, with the environment name and the
   date. An audit with no recorded output is an audit that did not happen.
2. **All gates clean → the migration may be applied to that environment.** Clean in dev says nothing
   about QA; each environment is audited on its own.
3. **Any gate non-empty → the migration is blocked there.** Fix the data first. Do not adjust the
   migration to accommodate bad rows: the constraints are the deliverable, and weakening them to fit
   the data defeats the story.
4. Re-run `Q-PRE`/`Q7`, `Q5` and `Q6` **after** applying, with the commented-out post-migration forms
   uncommented. They are the rollback evidence: `Q7` should now show `PdvId` nullable, a
   `ParentTerminalId` column, two unique indexes and one CHECK — and `Q5`/`Q6` should still be empty.

---

## What this audit deliberately does not do

It does not look at `IsSoftPos` / `TerminalTypeId` drift. That is a separate, already-committed
baseline: `CMIBills.POSAuthentication.Tests/Services/Terminals/DriftQueries/`. Both should be run
before the multi-merchant work lands in an environment, but they answer different questions and
neither substitutes for the other.
