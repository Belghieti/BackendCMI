# Schema proposal — the missing uniqueness constraints, per dialect

**Date:** 2026-09-14 · **Scope:** physical schema only — constraints, indexes, per-dialect DDL, migration
mechanics, data pre-flight. The domain-model question (does a SoftPOS need one logical terminal with
several devices?) is deliberately **out of scope** here and is answered elsewhere.

This document is the **implementation of the decision recorded in
[`uniqueness.md`](uniqueness.md)**. That file established, from a live `pg_index` / `pg_constraint`
read rather than from the model, that `Terminals.SerialNumber`, `Actors (Code, ActorTypeId)` and
`PointsOfServices (ActorId)` are enforced in C# with no database backstop, and proposed adding the
three missing constraints (`uniqueness.md:94-98`). Nothing here reopens that decision. What follows is
the exact DDL for both dialects, the pre-flight that gates it, the cleanup it depends on, and the order
it goes on in.

Read the two siblings in this folder first:

| file | what it establishes |
|---|---|
| [`uniqueness.md`](uniqueness.md) | what the schema **declares** — the constraints that exist today and the three that do not |
| [`live-data.md`](live-data.md) | what the rows **are** — measured on `.132` (`192.168.88.131/CMIBills`) on 2026-09-14, including which proposed constraints the live data already violates |

Sources are cited as `path:line`. Where a statement is an inference rather than something read, it says
so.

---

## 0. The finding that shapes the answer

**A plain `UNIQUE(SerialNumber)` over live rows is wrong and would break the multi-merchant model.** Two
row classes legitimately share an empty serial:

- **Hosted rows.** `ApplyHostedShapeAsync` writes `serialNumber: string.Empty` unconditionally —
  `services/posauthentication/CMIBills.POSAuthentication/Services/Terminals/TerminalsAppService.Extended.cs:1324`.
  The create path refuses a caller-supplied serial outright (`HostedSerialNumberNotAllowed`, `:1208-1214`).
- **Un-provisioned SoftPOS rows.** `:990-992` — `input.SerialNumber = string.Empty;`.

Confirmed in prose at `:747-748`: *"hosted rows and un-provisioned SoftPOS rows all carry an empty
`SerialNumber`."*

So the rule to enforce is **unique among live rows that actually carry a serial**. That distinction is
also the exact point where the two dialects stop being translations of each other, because PostgreSQL
and Oracle disagree about what an empty string is (§2.4).

A live row confirms the soft-delete half of the predicate is equally non-optional: serial `R5CWC27YRHY`
exists on `.132` **once live and once soft-deleted** (`live-data.md:120`). A unique index that ignored
`IsDeleted` would refuse that population today.

One caveat on the hosting half, from measured data rather than from code: `live-data.md:33-43` reports
**17 Standalone, 0 Host, 0 Hosted** live rows. The hosted machinery — the CHECK constraint, the
`(ParentTerminalId, PdvId)` index, the self-referencing foreign key — is built and carries no rows. The
empty-serial exclusion is therefore today protecting only the un-provisioned-SoftPOS case in practice.
Both classes still need excluding; but any claim that hosting "works" on either dialect is unproven,
which sharpens the Oracle question in §2.4(a) rather than softening it.

---

## 1. Constraint table

`Terminals` is literally `public."Terminals"` — `DbTablePrefix = ""`, `DbSchema = null`
(`services/posauthentication/CMIBills.POSAuthentication/Data/POSAuthenticationDbContext.cs:19-20`, `:74`).
`Actors` and `PointsOfServices` are likewise unprefixed, default schema
(`services/merchantconfiguration/CMIBills.MerchantConfiguration/Data/MerchantConfigurationDbContext.cs:71-72`).

### `Terminals` — owned by POSAuthentication

| # | Tuple / rule | Exists today | C# rule it backstops | Risk if it stays missing |
|---|---|---|---|---|
| T1 | `UNIQUE(ExternalTerminalId)` where live | **yes** | `ResolveEnrollingHostAsync:769`, `ValidateDeclaredMerchantAsync:796`, host code `DEV-{serial}` `:1184` | — |
| T2 | `UNIQUE(ParentTerminalId, PdvId)` where live and parent not null | **yes** | `GuardMerchantIsNotAlreadyOnHostAsync:1256-1276` | — |
| T3 | `CHECK` — the three legal role shapes | **yes** | `Terminal.Role`, `Entities/Terminals/Terminal.Extended.cs:96-116` | — |
| **T4** | **`UNIQUE(SerialNumber)` where live and serial non-empty** | **no** | four guards: create non-SoftPOS `:956-965`, create SoftPOS `:979-988`, update `:1466-1469`, `SetSoftPosDeviceCodeAsync:1598-1605` | the `dev-cmi` incident — three distinct failures, below |
| **T-FK** | **`FOREIGN KEY (PdvId) REFERENCES Actors(Id)`** | **no** | nothing — the column that decides which merchant a payment belongs to is unchecked | 6 of 17 live rows on `.132` point at an Actor that does not exist (`live-data.md:64-77`) |
| T5 | index on `ActorId` | no | `TerminalActorChain`, `RequireTerminalActorAccess` | negligible at 111 rows; listed for completeness only |
| T6 | index on `PdvId` | no | the terminal-config view join | negligible at 111 rows; see §6 |
| T7 | `CHECK` serial-vs-role (Host ⇒ non-empty, Hosted ⇒ empty) | no | `HostSerialNumberRequired:1171-1177`, `HostedSerialNumberNotAllowed:1208-1214` | **do not add yet** — not portable while Oracle's `SerialNumber` is `NOT NULL`; see §2.4(a) |

Live index facts for T1–T3 are from `uniqueness.md:26-31`, read from `pg_index` / `pg_constraint` on
`.132`, not from the model.

**T4's risk is three failures, not one.** This is the part that makes T4 the first thing to ship.

1. **Login bricks.** `Services/Authentication/SoftPosLoginService.cs:171` resolves the device with
   `FindAsync(predicate)`, which in ABP is `SingleOrDefault`. Two matching rows do not make it pick
   one — they make it throw, and the controller turns that into a generic 401 with no code and nothing
   in the log. The single factor that authenticates a SoftPOS device is the one column with no
   uniqueness guarantee.
2. **Silent wrong-terminal.** `ResolveEnrollingHostAsync:757` uses `FirstOrDefaultAsync` with no
   ordering. It does not throw — it hands an **arbitrary** one of the two boxes the enrolment
   configuration. That is worse than the 401, because nothing reports it.
3. **The repair path closes behind you.** All four T4 guards use `FindAsync` (`SingleOrDefault`). Once a
   duplicate exists, every create or update touching that serial throws `InvalidOperationException`
   (500) instead of `POSAuth:Terminal:DuplicateSerialNumber`, so **the fleet cannot be repaired through
   the API**. The codebase already learned this lesson once and applied it only to the hosted-merchant
   guard — `TerminalsAppService.Extended.cs:1253-1254`: *"AnyAsync, not FindAsync: FindAsync is
   SingleOrDefault and would throw InvalidOperationException rather than this code if a duplicate ever
   slipped in (B15)."* The four serial guards were not revisited.

### `Actors` — owned by MerchantConfiguration

| # | Tuple / rule | Exists today | C# rule it backstops | Risk if it stays missing |
|---|---|---|---|---|
| **A1** | **`UNIQUE(Code, ActorTypeId)` where live** | **no** — primary key and nothing else | **two** rules: `Services/Actors/ActorsAppService.Extended.cs:115-121` (create) and `:136-142` (update); plus `Entities/Actors/ActorManager.cs:31-37` (F-34) | TOCTOU race, bypassed entirely by any out-of-band write; 10 groups already violate it on `.132` |
| A2 | index on `Code` | no | code lookups, always joined through `ActorTypes` | negligible at 37 rows |

Neither check takes a lock — no `FOR UPDATE`, no advisory lock, no isolation override — and on the
create path the same query runs twice, once in the app service and once in the manager, before
`InsertAsync` at `ActorManager.cs:44`. Both throw without an error code: `ActorsAppService.Extended.cs:120`
and `:141` construct `BusinessException(message: …)` with `Code` left null, and `ActorManager.cs:36`
throws `UserFriendlyException`. That is a separate defect worth its own ticket; it is not what this
document fixes.

### `PointsOfServices` — owned by MerchantConfiguration

| # | Tuple / rule | Exists today | C# rule it backstops | Risk if it stays missing |
|---|---|---|---|---|
| **P1** | **`UNIQUE(ActorId)` where live** | **no** — primary key and nothing else | nothing in C#; `ActorId` is treated as the PDV's identity purely by convention | authorization and terminal configuration resolve against an arbitrary row; 1 group of 6 already violates it on `.132` (§6) |
| P2 | `FOREIGN KEY (ActorId) REFERENCES Actors(Id)` | no | — | see the cross-service caveat in §2.3 |

---

## 2. The DDL, both dialects

Style follows the template migration,
`services/posauthentication/CMIBills.POSAuthentication/Migrations/PostgreSQL/20260822090000_AddTerminalParentTerminalId.cs`:
shared constant names so that operational SQL, the pre-flight and `Down()` all refer to one set of
identifiers; both dialects in one file selected from `Migration.ActiveProvider`; `AddCheckConstraint` /
`CreateIndex` where EF can express the operation and `migrationBuilder.Sql` where it cannot. The Oracle
twin of that template is reachable on the release worktree at
`Backend-rel-v1.0.4/services/posauthentication/CMIBills.POSAuthentication/Migrations/Oracle/20260822090000_AddTerminalParentTerminalId.cs`,
so the Oracle DDL below is modelled on shipped code, not written from first principles.

### 2.1 T4 — unique serial among live rows

**PostgreSQL**

```sql
CREATE UNIQUE INDEX "IX_Terminals_SerialNumber_Active"
    ON "Terminals" ("SerialNumber")
 WHERE "IsDeleted" = false AND "SerialNumber" <> '';
```

**Oracle**

```sql
CREATE UNIQUE INDEX "IX_Terminals_SerialNumber_Active" ON "Terminals" (
    CASE WHEN "IsDeleted" = 0 THEN "SerialNumber" END);
```

Why the Oracle statement carries no `<> ''` term, and why that is not an oversight: Oracle stores `''`
as `NULL`, and a single-column function-based index whose key evaluates to `NULL` is not stored at all.
Empty-serial rows therefore drop out of the uniqueness check by the same mechanism that drops
soft-deleted rows. PostgreSQL treats `''` as a real, distinct, non-null value, so it needs the predicate
written out. The two statements enforce one rule through two different mechanisms — the same asymmetry
the template already documents at `20260822090000_AddTerminalParentTerminalId.cs:219-225`.

### 2.2 The EF wrapper for T4

New file, timestamp after `20260822090000`:
`services/posauthentication/CMIBills.POSAuthentication/Migrations/PostgreSQL/20260914090000_AddTerminalSerialNumberUniqueIndex.cs`,
with a hand-authored Oracle-folder twin on `release/v1.0.5` — never cherry-picked, per AGENTS.md §4.

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.POSAuthentication.Migrations
{
    /// <summary>
    /// The serial number becomes an identity. ONE STORY, ONE MIGRATION, NO BACKFILL.
    ///
    /// <para>
    /// <c>SerialNumber</c> is the sole factor that authenticates a SoftPOS device
    /// (<c>SoftPosLoginService.cs:171</c>) and it is the one column on this table with no uniqueness
    /// guarantee. Uniqueness is enforced in application code only — four guards, all of them
    /// <c>FindAsync</c>, i.e. <c>SingleOrDefault</c> — so a duplicate does not merely slip past the
    /// rule, it makes the rule itself throw.
    /// </para>
    ///
    /// <para>
    /// <b>TWO exclusions, not one.</b> <c>IsDeleted</c>, so a retired terminal does not reserve its
    /// serial forever; and the empty serial, because hosted rows
    /// (<c>TerminalsAppService.Extended.cs:1324</c>) and un-provisioned SoftPOS rows (<c>:992</c>)
    /// carry <c>''</c> BY DESIGN. A plain UNIQUE would permit exactly ONE such row fleet-wide and
    /// break hosting.
    /// </para>
    ///
    /// <para>
    /// <b>DO NOT APPLY</b> before the pre-flight in <c>Migrations/PreflightAudit/</c> comes back clean
    /// for the target environment. The index is created over data that has never been constrained and
    /// will abort the migration on a duplicate (PostgreSQL 23505 / Oracle ORA-01452).
    /// </para>
    /// </summary>
    public partial class AddTerminalSerialNumberUniqueIndex : Migration
    {
        internal const string TerminalsTable = "Terminals";
        internal const string SerialNumberIndex = "IX_Terminals_SerialNumber_Active";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (IsNpgsql(migrationBuilder))
            {
                UpPostgres(migrationBuilder);
            }
            else if (IsOracle(migrationBuilder))
            {
                UpOracle(migrationBuilder);
            }
            else
            {
                throw UnsupportedProvider(migrationBuilder);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (IsNpgsql(migrationBuilder))
            {
                DownPostgres(migrationBuilder);
            }
            else if (IsOracle(migrationBuilder))
            {
                DownOracle(migrationBuilder);
            }
            else
            {
                throw UnsupportedProvider(migrationBuilder);
            }
        }

        // ============================================================================== PostgreSQL

        private static void UpPostgres(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: SerialNumberIndex,
                table: TerminalsTable,
                column: "SerialNumber",
                unique: true,
                filter: "\"IsDeleted\" = false AND \"SerialNumber\" <> ''");
        }

        private static void DownPostgres(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: SerialNumberIndex, table: TerminalsTable);
        }

        // ================================================================================== Oracle

        private static void UpOracle(MigrationBuilder migrationBuilder)
        {
            // ORACLE HAS NO PARTIAL INDEX. The equivalent is a FUNCTION-BASED index whose key
            // expression evaluates to NULL for every row the PostgreSQL WHERE clause would have
            // excluded: Oracle stores no index entry when ALL key columns are NULL.
            //
            //   NOTE THE ASYMMETRY: there is deliberately NO "<> ''" term here. Oracle stores '' AS
            //   NULL, so the empty-serial rows the PostgreSQL predicate excludes by hand are excluded
            //   here by the same all-NULL-key rule that excludes the soft-deleted ones. An explicit
            //   IS NOT NULL term would be redundant.
            //
            //   "IsDeleted" is NUMBER(1) - there is no BOOLEAN type in Oracle 19c - so the test is
            //   = 0, not = false.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"" + SerialNumberIndex + "\" ON \"Terminals\" " +
                "(CASE WHEN \"IsDeleted\" = 0 THEN \"SerialNumber\" END)");
        }

        private static void DownOracle(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX \"" + SerialNumberIndex + "\"");
        }

        // ================================================================================= helpers

        private static bool IsNpgsql(MigrationBuilder migrationBuilder)
            => migrationBuilder.ActiveProvider?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

        private static bool IsOracle(MigrationBuilder migrationBuilder)
            => migrationBuilder.ActiveProvider?.Contains("Oracle", StringComparison.OrdinalIgnoreCase) == true;

        private static InvalidOperationException UnsupportedProvider(MigrationBuilder migrationBuilder)
            => new InvalidOperationException(
                $"Migration {nameof(AddTerminalSerialNumberUniqueIndex)} carries a PostgreSQL and an " +
                $"Oracle dialect only, and the active provider is " +
                $"'{migrationBuilder.ActiveProvider ?? "<null>"}'. Partial unique indexes have to be " +
                "written per dialect, so silently emitting nothing would leave the serial " +
                "unconstrained. Add the dialect here rather than relaxing the constraint.");
    }
}
```

**Test obligation.** `CMIBills.POSAuthentication.Tests/Services/Terminals/TerminalParentTerminalIdMigrationTests.cs`
already pins the template's operations per provider — `:139` Postgres-uses-`WHERE`, `:174`
Oracle-uses-function-based-and-no-`WHERE`, `:217` Down-removes-everything-Up-creates, `:247`
unknown-provider-throws. A sibling test file for T4 is expected, not optional.

**The model shape is unaffected.** `POSAuthenticationDbContext.cs:72-126` declares **no `HasIndex` at
all** — every index on `Terminals` lives only in migrations, by deliberate choice documented at
`Entities/Terminals/Terminal.Extended.cs:63-69`. T4 therefore does not disturb
`TerminalPersistenceModelCharacterizationTests`.

### 2.3 A1, P1 and T-FK

Identifiers verified against the migration chain, and they are **not** what the initial migrations
created. Both tables were created snake_case — `code`, `actor_type_id`, `actor_id`
(`services/merchantconfiguration/CMIBills.MerchantConfiguration/Migrations/PostgreSQL/20250724165543_Added_Actor.cs:29-33`
and `20250724181815_Added_PointsOfService.cs:29`) — and renamed to PascalCase later
(`20250725084253_Updated_Actor_25072509424238.cs:23-35`;
`20250725085854_Updated_PointsOfService_25072509584494.cs:79-81`). The current names are `"Code"`,
`"ActorTypeId"`, `"ActorId"`.

Physical types, from the Oracle initial migration on the release worktree
(`Backend-rel-v1.0.4/services/merchantconfiguration/CMIBills.MerchantConfiguration/Migrations/Oracle/20251215105156_Initial.cs:74-82,406-410`):
`Code NVARCHAR2(100)`, `ActorTypeId RAW(16)`, `ActorId RAW(16)`, `IsDeleted NUMBER(1)`. On PostgreSQL,
`Code` is `character varying(100)` and the two ids are `uuid`. All are trivially indexable in both
dialects.

```sql
-- A1  PostgreSQL
CREATE UNIQUE INDEX "IX_Actors_Code_ActorTypeId_Active"
    ON "Actors" ("Code", "ActorTypeId")
 WHERE "IsDeleted" = false;

-- A1  Oracle. Both key expressions must collapse to NULL together, otherwise a soft-deleted row would
--     still contribute a partially-NULL key and be indexed.
CREATE UNIQUE INDEX "IX_Actors_Code_ActorTypeId_Active" ON "Actors" (
    CASE WHEN "IsDeleted" = 0 THEN "Code"        END,
    CASE WHEN "IsDeleted" = 0 THEN "ActorTypeId" END);

-- P1  PostgreSQL
CREATE UNIQUE INDEX "IX_PointsOfServices_ActorId_Active"
    ON "PointsOfServices" ("ActorId")
 WHERE "IsDeleted" = false;

-- P1  Oracle
CREATE UNIQUE INDEX "IX_PointsOfServices_ActorId_Active" ON "PointsOfServices" (
    CASE WHEN "IsDeleted" = 0 THEN "ActorId" END);
```

The EF wrappers are the same shape as §2.2 — `CreateIndex(..., unique: true, filter: …)` on the
PostgreSQL branch, `migrationBuilder.Sql("CREATE UNIQUE INDEX …")` on the Oracle branch, `DropIndex` and
`Sql("DROP INDEX …")` in `Down`, and the same three provider helpers. They belong in
MerchantConfiguration, in their own single-purpose migrations, not in the POSAuthentication file.

**T-FK — and the cross-service caveat.**

```sql
-- PostgreSQL and Oracle (identical; EF can express this one directly)
ALTER TABLE "Terminals"
  ADD CONSTRAINT "FK_Terminals_PdvId_Actors_Id"
      FOREIGN KEY ("PdvId") REFERENCES "Actors" ("Id");
```

```csharp
// Both dialects, no per-dialect branch needed:
migrationBuilder.AddForeignKey(
    name: "FK_Terminals_PdvId_Actors_Id",
    table: "Terminals",
    column: "PdvId",
    principalTable: "Actors",
    principalColumn: "Id");
```

Two reasons not to apply this as written without an architectural ruling. First, it crosses a service
boundary: `Terminals` belongs to POSAuthentication and `Actors` to MerchantConfiguration, and they share
one physical database only as an implementation accident. A constraint that couples the two services'
migration chains is a design decision, not a schema fix — the same reason P2 is listed and not proposed.
Second, **a foreign key cannot express "live only"**. It refuses the Swagger-default-GUID class of row
(`PdvId` pointing at nothing at all, which is six of the seven-teen live rows on `.132`), but it will
happily accept a `PdvId` pointing at a *soft-deleted* Actor, which is the same broken state one step
later. So even with T-FK applied, the Q-A2 pre-flight below stays as a recurring gate rather than being
retired. If the ruling goes against the FK, Q-A2 alone is the mitigation.

### 2.4 Two dialect landmines that are not about index syntax

**(a) Oracle may not be able to hold an empty serial at all.** `SerialNumber` is `NVARCHAR2(100) NOT NULL`
(`Backend-rel-v1.0.4/services/posauthentication/CMIBills.POSAuthentication/Migrations/Oracle/20251215140700_Initial.cs:101`)
and **no migration in either chain ever alters it** — a grep of both chains finds only the `CreateTable`
line. Oracle coerces `''` to `NULL`. Therefore, **by inference — this could not be run against a
database** — `ApplyHostedShapeAsync` (`:1324`) and the un-provisioned-SoftPOS path (`:992`) should fail
with **ORA-01400** on every Oracle environment. Yet `Migrations/PreflightAudit/preflight_multimerchant.oracle.sql`
asserts in its Q3 commentary that SoftPOS rows do carry empty serials there and land in the `<<null>>`
bucket. **Those two statements cannot both be true.** Q-T5 in §3 resolves it. The answer decides whether
hosting works on Oracle at all, and it is the precondition for T7 — which is why T7 is parked rather
than proposed.

**(b) An Oracle function-based index is a constraint only, never a lookup path.** Oracle uses such an
index only when the query predicate matches the indexed expression exactly. `WHERE "SerialNumber" = :p
AND "IsDeleted" = 0` will **not** use `CASE WHEN "IsDeleted" = 0 THEN "SerialNumber" END`. This is not
new with T4: the already-shipped `IX_Terminals_ExternalTerminalId_Active` has the same property, so every
`ExternalTerminalId` lookup on Oracle (`:769`, `:796`) is a full scan today. At the measured table sizes
(§6) this costs nothing, and no second index is warranted; it is recorded because the conclusion would
invert on a table two orders of magnitude larger.

PostgreSQL does not have this problem — T4's key is the bare column, so `WHERE "SerialNumber" = $1 AND
"IsDeleted" = false` can use it, under a **custom** plan where the planner can see that `$1 <> ''`. Under
a generic plan it cannot prove the predicate and will skip the index. Npgsql's default (no auto-prepare)
yields custom plans, so this is a latent fragility to note, not a present bug.

---

## 3. The pre-flight

Follow the convention already established in
`services/posauthentication/CMIBills.POSAuthentication/Migrations/PreflightAudit/` — two read-only files,
one per dialect, committed and reviewed before anyone with a connection runs them, with the output
recorded per environment (`PreflightAudit/README.md:142-152`). The queries below are the **gate**
versions; `Q3` in the existing file is the informational serial query and is not a gate.

Everything here is read-only and safe to run against any environment.

**Q-T4 — duplicate non-empty serial among live rows. GATE for T4.**

```sql
-- PostgreSQL
SELECT "SerialNumber",
       count(*)                                       AS live_rows,
       string_agg("ExternalTerminalId", ', ')          AS terminal_codes,
       string_agg("Id"::text, ', ')                    AS terminal_ids,
       bool_or("IsSoftPos")                            AS any_softpos
  FROM "Terminals"
 WHERE NOT "IsDeleted" AND "SerialNumber" <> ''
 GROUP BY "SerialNumber"
HAVING count(*) > 1
 ORDER BY count(*) DESC;
```

```sql
-- Oracle. No "<> ''" term needed: Oracle stores '' as NULL, so IS NOT NULL covers both exclusions.
SELECT "SerialNumber",
       COUNT(*)                                                                        AS live_rows,
       LISTAGG("ExternalTerminalId", ', ') WITHIN GROUP (ORDER BY "ExternalTerminalId") AS terminal_codes,
       LISTAGG(RAWTOHEX("Id"),       ', ') WITHIN GROUP (ORDER BY "Id")                 AS terminal_ids,
       MAX("IsSoftPos")                                                                 AS any_softpos
  FROM "Terminals"
 WHERE "IsDeleted" = 0 AND "SerialNumber" IS NOT NULL
 GROUP BY "SerialNumber"
HAVING COUNT(*) > 1
 ORDER BY COUNT(*) DESC;
```

Clean is zero rows. `.132` is clean today (`live-data.md:120`). **`dev-cmi` returns one row** — serial
`a07b21dfac8182a3`, two live terminals (`uniqueness.md:58-59`).

**Q-T5 — does Oracle hold any empty or NULL serial? Resolves §2.4(a); blocks T7, not T4.**

```sql
-- Oracle: the data, then the schema truth independent of the migration ledger
SELECT COUNT(*) AS null_serial_live
  FROM "Terminals" WHERE "IsDeleted" = 0 AND "SerialNumber" IS NULL;

SELECT nullable, data_type, data_length
  FROM user_tab_columns
 WHERE table_name = 'Terminals' AND column_name = 'SerialNumber';
```

```sql
-- PostgreSQL
SELECT count(*) FILTER (WHERE "SerialNumber" = '')    AS empty_serial_live,
       count(*) FILTER (WHERE "SerialNumber" IS NULL) AS null_serial_live
  FROM "Terminals" WHERE NOT "IsDeleted";
```

A non-zero `null_serial_live` on Oracle against a `NOT NULL` column means the schema was provisioned out
of band and differs from the migration — the drift class that caused the `EventData` BLOB outage.

**Q-A1 — duplicate `(Code, ActorTypeId)` among live actors. GATE for A1.**

```sql
-- PostgreSQL
SELECT "Code", "ActorTypeId",
       count(*)                          AS live_rows,
       string_agg("Id"::text, ', ')      AS actor_ids,
       string_agg("Name", ' | ')         AS names,
       min("CreationTime")               AS first_created,
       max("CreationTime")               AS last_created
  FROM "Actors"
 WHERE NOT "IsDeleted"
 GROUP BY "Code", "ActorTypeId"
HAVING count(*) > 1
 ORDER BY count(*) DESC;
```

```sql
-- Oracle
SELECT "Code",
       RAWTOHEX("ActorTypeId")                                            AS actor_type_id,
       COUNT(*)                                                           AS live_rows,
       LISTAGG(RAWTOHEX("Id"), ', ') WITHIN GROUP (ORDER BY "Id")          AS actor_ids,
       LISTAGG("Name",         ' | ') WITHIN GROUP (ORDER BY "Name")       AS names
  FROM "Actors"
 WHERE "IsDeleted" = 0
 GROUP BY "Code", "ActorTypeId"
HAVING COUNT(*) > 1
 ORDER BY COUNT(*) DESC;
```

`.132` returns **10 groups** (`live-data.md:92-111`). The `Name` and `CreationTime` columns are in the
projection deliberately — they are what separates form-resubmission junk from the one group that is not
junk.

**Q-P1 — duplicate `ActorId` among live PDVs. GATE for P1.**

```sql
-- PostgreSQL
SELECT pos."ActorId",
       count(*)                                                AS live_pdv_rows,
       string_agg(pos."Id"::text, ', ')                        AS pdv_ids,
       (SELECT count(*) FROM "Terminals" t
         WHERE t."PdvId" = pos."ActorId" AND NOT t."IsDeleted") AS live_terminals_affected
  FROM "PointsOfServices" pos
 WHERE NOT pos."IsDeleted"
 GROUP BY pos."ActorId"
HAVING count(*) > 1
 ORDER BY live_terminals_affected DESC;
```

```sql
-- Oracle
SELECT RAWTOHEX(pos."ActorId")                                          AS actor_id,
       COUNT(*)                                                         AS live_pdv_rows,
       LISTAGG(RAWTOHEX(pos."Id"), ', ') WITHIN GROUP (ORDER BY pos."Id") AS pdv_ids
  FROM "PointsOfServices" pos
 WHERE pos."IsDeleted" = 0
 GROUP BY pos."ActorId"
HAVING COUNT(*) > 1;
```

`.132` returns **one group of six** (`live-data.md:79-90`). `live_terminals_affected` is the column that
turns this from a curiosity into a priority.

**Q-P1b — the view's exposure, which P1 does not close.** The same query with the `IsDeleted` filter
**removed**. That is the population `vw_terminal_configuration2` actually joins; see §6.

**Q-A2 — unresolvable `PdvId`. GATE for T-FK, and a recurring gate even if T-FK is never applied.**

```sql
-- PostgreSQL
SELECT t."Id", t."ExternalTerminalId", t."SerialNumber", t."PdvId"
  FROM "Terminals" t
 WHERE NOT t."IsDeleted"
   AND t."PdvId" IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM "Actors" a
                    WHERE a."Id" = t."PdvId" AND NOT a."IsDeleted");
```

```sql
-- Oracle
SELECT t."Id", t."ExternalTerminalId", t."SerialNumber", RAWTOHEX(t."PdvId") AS pdv_id
  FROM "Terminals" t
 WHERE t."IsDeleted" = 0
   AND t."PdvId" IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM "Actors" a
                    WHERE a."Id" = t."PdvId" AND a."IsDeleted" = 0);
```

`.132` returns **six of seventeen live rows** (`live-data.md:64-77`).

**Q-DRIFT — the truth table, before anything else.** Never trust `__EFMigrationsHistory`; read the
catalogue. MerchantConfiguration's history table has one row because its schema was provisioned out of
band, and environment schemas have drifted from the ledger before.

```sql
-- PostgreSQL
SELECT i.indexrelid::regclass                    AS index_name,
       i.indisunique,
       pg_get_expr(i.indpred, i.indrelid)        AS filter,
       pg_get_indexdef(i.indexrelid)             AS ddl
  FROM pg_index i
 WHERE i.indrelid IN ('"Terminals"'::regclass,
                      '"Actors"'::regclass,
                      '"PointsOfServices"'::regclass);

SELECT conname, pg_get_constraintdef(oid)
  FROM pg_constraint
 WHERE conrelid IN ('"Terminals"'::regclass,
                    '"Actors"'::regclass,
                    '"PointsOfServices"'::regclass);
```

```sql
-- Oracle
SELECT index_name, table_name, uniqueness, index_type
  FROM user_indexes
 WHERE table_name IN ('Terminals','Actors','PointsOfServices');

SELECT index_name, column_position, column_expression
  FROM user_ind_expressions
 WHERE table_name IN ('Terminals','Actors','PointsOfServices')
 ORDER BY index_name, column_position;

SELECT constraint_name, constraint_type, search_condition
  FROM user_constraints
 WHERE table_name IN ('Terminals','Actors','PointsOfServices');
```

Oracle callers: `python-oracledb` in thin mode, one statement per `execute()`, no trailing semicolon.
The recipe is already written down at `PreflightAudit/README.md:107-136`.

---

## 4. Remediating the `dev-cmi` duplicate serial `a07b21dfac8182a3`

Do not guess, and do not reach for "keep the newest". `CreationTime` tells you which row was inserted
last, not which box is in a merchant's hand. Decide from usage evidence, in this order, and record the
answer before touching anything.

**Step 1 — get the two rows and look for a structural tell.**

```sql
SELECT "Id","ExternalTerminalId","ActorId","PdvId","ParentTerminalId","IsSoftPos","TerminalStatusId",
       "MacAddress","Imprint", LENGTH("PublicKey") AS pubkey_len,
       "CreationTime","LastModificationTime","LastActivity","IsDeleted"
  FROM "Terminals"
 WHERE "SerialNumber" = 'a07b21dfac8182a3'
 ORDER BY "CreationTime";
```

Two tells resolve this without further queries when they are present. A row whose `PublicKey` or
`Imprint` is empty has never completed hardware enrolment. A row with `ParentTerminalId IS NOT NULL`
should not carry a serial at all (`:1208-1214`) and is a normalisation bug rather than a twin — though
note that `dev-cmi`, like `.132`, is expected to have no hosted rows at all.

**Step 2 — which row actually authenticated.** `AuthChallenges.TerminalId` exists
(`Migrations/PostgreSQL/20250725104110_Added_AuthChallenge.cs:27`).

```sql
SELECT "TerminalId", count(*) AS challenges, max("CreationTime") AS last_challenge
  FROM "AuthChallenges"
 WHERE "TerminalId" IN (<id_a>, <id_b>)
 GROUP BY "TerminalId";
```

**Step 3 — which row took money.** `Payments.TerminalId` exists
(`services/payment/CMIBills.Payment/Entities/Payments/Payment.cs:48`).

```sql
SELECT "TerminalId", count(*) AS payments, max("CreationTime") AS last_payment
  FROM "Payments"
 WHERE "TerminalId" IN (<id_a>, <id_b>)
 GROUP BY "TerminalId";
```

**Step 4 — which row owns the push socket.** The terminal-config view joins
`UserNotificationSettings."UserId"` to `Terminals."ActorId"` cast to text
(`services/merchantconfiguration/CMIBills.MerchantConfiguration/Migrations/PostgreSQL/20260813120000_FixTerminalConfigViewPaymentMethodIsActive.cs:150`).

```sql
SELECT "UserId","NtfyUri"
  FROM "UserNotificationSettings"
 WHERE "UserId" IN (<actor_a>::text, <actor_b>::text);
```

**The decision rule.** The real row is the one with payments; failing that, the one with auth
challenges; failing that, the one with a bound `PublicKey` and an ntfy topic. **If both rows have
payments, this is not a data cleanup — it is a merged-identity incident**, both merchants' histories are
already entangled, and it escalates rather than gets fixed with an `UPDATE`.

**The correction.** Soft-delete the loser. That is a legitimate resolution precisely because T4, like
T1, ignores soft-deleted rows, so the serial is freed without destroying history.

```sql
-- APPLY only after the business decision is recorded. Preview first, per AGENTS.md §8.9.
UPDATE "Terminals"
   SET "IsDeleted" = true, "DeletionTime" = <now>, "DeleterId" = <operator>
 WHERE "Id" = <loser_id> AND "IsDeleted" = false;   -- must affect exactly 1 row
```

The alternative — re-provisioning the loser's serial through `SetSoftPosDeviceCodeAsync` — **will not
work today**. That endpoint's own guard is `FindAsync` (`:1598`) and throws `InvalidOperationException`
on the duplicate before it ever reaches the update. Fix by data first, then verify through the API. That
is the same ordering the conditional-auth work used.

Afterwards: re-run Q-T4 (must be zero), apply T4, re-run Q-DRIFT to confirm the index exists. Then
delete the targeted Redis keys for both actors so the cached terminal configuration is not serving the
old shape — **never `FLUSHALL`**, the DataProtection key ring lives there (AGENTS.md §8.6).

---

## 5. Ordering, failure, rollback

### The order

**T4 now. A1, P1 and T-FK behind a data cleanup.** This is not a sequencing preference — it is what the
measured data allows. `live-data.md:118-127` is effectively the pre-flight already run against `.132`:

| Constraint | `.132` today | `dev-cmi` |
|---|---|---|
| **T4** — unique serial among live rows | **clean** — no live duplicates | **dirty** — `a07b21dfac8182a3` on two rows |
| **A1** — `Actors (Code, ActorTypeId)` | **dirty** — 10 violating groups | not measured |
| **P1** — `PointsOfServices (ActorId)` | **dirty** — 1 group of 6 | not measured |
| **T-FK** — `Terminals.PdvId → Actors.Id` | **dirty** — 6 of 17 live rows | not measured |

So T4 ships to `.132` immediately and to `dev-cmi` only after the §4 remediation. The other three are
cleanup projects with a one-line migration attached, and the cleanup is the larger half of the work.

Each is independently gated: a blocked gate stops only its own constraint. Run Q-DRIFT first on any
target environment — the migration ledger is not evidence. Then:

1. **T4** on `Terminals` — highest value, smallest blast radius, and the only gate that is currently
   clean anywhere.
2. **P1** on `PointsOfServices` — next, because its violation is already causing arbitrary resolution in
   authorization paths (§6). Needs the six-row group resolved first, which is a business decision about
   which point of service actor `9900100919` really is.
3. **A1** on `Actors` — needs the ten groups resolved. Most are form-resubmission junk, but one is not:
   four live operators share code `987` (`live-data.md:99-111`), which is the Fatourati operator code.
   That group is a business decision, not a delete.
4. **T-FK** — last, and only after the architectural ruling in §2.3. Needs the six orphan rows cleared.

These are three separate single-purpose migrations across two services. **Do not bundle them.**
`Terminals` is POSAuthentication's; `Actors` and `PointsOfServices` are MerchantConfiguration's. One
migration per story, per AGENTS.md §8.3.

### Failure mid-way — and here the dialects genuinely differ

On **PostgreSQL**, DDL is transactional and EF wraps the migration. A failed `CREATE UNIQUE INDEX`
(SQLSTATE `23505`) rolls the whole migration back, including the `__EFMigrationsHistory` insert. The
state is clean, the migration is re-runnable, and there is nothing to undo by hand.

On **Oracle**, DDL auto-commits — there is an implicit `COMMIT` before and after each statement. A
migration that creates object A and then fails on object B leaves **A committed and no history row**.
Re-running replays from the top and fails on A with **ORA-00955, "name is already used by an existing
object"**, which reads like a different bug entirely. The mitigation is to keep each Oracle migration to
a single DDL statement — all four proposed here are — and, if one ever carries two, to hand-drop the
partial object before retrying. This is the operational hazard that most deserves a line in the QA
runbook.

### Reversibility

All four are **fully reversible**: `DROP INDEX` or `DROP CONSTRAINT` on both dialects, no data change, no
column change, no backfill. That is materially safer than the template migration, whose `Down` can
legitimately fail once a Host row exists
(`20260822090000_AddTerminalParentTerminalId.cs:180-190`, `:248-250`). Rolling back T4, A1, P1 or T-FK
restores the prior state exactly. Rolling back the container image without rolling back the index is
also safe, because nothing in the EF model references any of them.

### Locking

`CREATE UNIQUE INDEX` takes `ACCESS EXCLUSIVE` on PostgreSQL for the duration. `CONCURRENTLY` is **not
available inside an EF migration** — it cannot run in a transaction block, so it would need
`migrationBuilder.Sql(..., suppressTransaction: true)` and a non-transactional migration. The
recommendation is not to bother. At 111, 37 and 22 rows (§6) every index here builds instantly, and the
template already creates two unique indexes non-concurrently on this same table, which is the house
precedent. If a CMI environment ever grows enough to matter, the escape hatch is `suppressTransaction:
true` on PostgreSQL and `... ONLINE` on Oracle — the latter **Enterprise Edition only**, and the edition
of `BDEV19C` is not knowable from the repo.

### A live trap in the dev migration tooling

`migrate.ps1` swaps only the provider **subfolders** — `Migrations/<Provider>` against
`.migrations_backup/<Provider>`
(`services/posauthentication/CMIBills.POSAuthentication/migrate.ps1:93-135`) — and runs
`dotnet ef migrations add --output-dir Migrations/$activeProvider` (`:207`). It never touches the
**single shared model snapshot at the Migrations root**, which `dotnet ef` rewrites in place on every
`add`.

On `dev` today that snapshot is stamped **Oracle**:

- `services/posauthentication/CMIBills.POSAuthentication/Migrations/POSAuthenticationDbContextModelSnapshot.cs:12`
  — `namespace CMIBills.POSAuthentication.Migrations.Oracle`
- `:21` — `.HasAnnotation("_Abp_DatabaseProvider", EfCoreDatabaseProvider.Oracle)`
- `:239-243` — `SerialNumber … HasColumnType("NVARCHAR2(100)")`

while the active chain beside it is Npgsql
(`Migrations/PostgreSQL/20260822090000_AddTerminalParentTerminalId.Designer.cs:8,33`). It is committed,
at `dc327da`, and `.migrations_backup/{PostgreSQL,Oracle}` hold no snapshot to restore from.

The consequence is that the next `migrate.ps1 -Action add` on `dev` will diff the PostgreSQL model
against an Oracle-typed snapshot and scaffold a whole-table `AlterColumn` storm — `NVARCHAR2(100)` to
`character varying(100)`, `RAW(16)` to `uuid`, and so on. **Write these migration files by hand**, which
AGENTS.md §8.3 already mandates, and keep the scaffolder away from this service until the snapshot is
reconciled. Reconciling it is its own task.

The same hazard exists in MerchantConfiguration, in a milder form: its snapshot omits
`AccessTokenTtlMinutes` and `RefreshTokenTtlMinutes` even though `MerchantConfigurationDbContext.cs:366-369`
maps them. Hand-write the A1 and P1 migrations too.

### Process finding: a hard gate was declared and not honoured

`Migrations/PreflightAudit/README.md:53` declares an unresolvable `PdvId` — a terminal whose `PdvId` does
not resolve to an Actor row — a **hard gate** on the multi-merchant migration, and `:77-84` spells out
why: after `PdvId` is widened to nullable, `PdvId IS NULL` becomes the recognised way to say "no
merchant", and an all-zero or dangling Guid becomes an unrecognised second way to say the same thing.
The instruction is explicit: *"Fix the data, or delete the rows, before applying."*

On `.132` today, both partial unique indexes from that migration exist (`uniqueness.md:26-31`, read from
`pg_index`) **and** six of seventeen live rows have a `PdvId` that resolves to nothing
(`live-data.md:64-77`). The migration was applied over a dirty gate.

This is recorded here because it changes how much weight the pre-flight in §3 can carry on its own. A
gate is only a gate if applying over it is refused rather than merely discouraged; a README cannot
enforce itself. Two practical consequences: whoever applies T4 should paste the Q-T4 output into the
change record rather than asserting it was clean, and Q-A2 should be run on every environment before
T-FK is even discussed, because the `.132` result suggests the earlier gate result was never collected
anywhere.

---

## 6. `PointsOfServices.ActorId` — an unindexed, non-unique join key

`Terminals.PdvId` holds a **PDV actor id** and joins to `PointsOfServices.ActorId`, not to
`PointsOfServices.Id`. That is confirmed both in code —
`services/posauthentication/CMIBills.POSAuthentication/Entities/Terminals/TerminalHierarchyRef.cs:13`:
*"PdvId => the PDV actor id (== PointsOfServices.ActorId), NULL on a Host"* — and in the view SQL below.

### This is a correctness problem, not a performance problem

The tables are small. Measured on `.132` on 2026-09-14 (`live-data.md:132-142`):

| Table | Approximate rows |
|---|---|
| `Payments` | 4 078 |
| `Terminals` | 111 (17 live) |
| `Actors` | 37 |
| `PointsOfServices` | 22 |

At 22 rows the join costs nothing measurable however it is executed, and every index proposed in this
document is instant to build and free to maintain. The cost of this change is entirely in the data
cleanup and in what newly gets refused, not in the DDL. Any argument for P1 built on query latency
should be dropped.

The argument that survives is that **the join has no 1:1 guarantee, and the code assumes one.** Here is
the measured violation, from `live-data.md:79-90`:

> Terminals `91009108` and `91009109` both carry `PdvId = 3a1c03c2-dd6b-eb90-48a9-4b67ef4926c9`. **Six
> live `PointsOfServices` rows answer to that `ActorId`** (actor code `9900100919`).

Which point of service those two terminals belong to therefore depends on which row the query happens to
return. Limits, print mode, bill group and token TTLs are all read off whichever row wins.

Three consumers make that concrete:

- **The repository is `FirstOrDefaultAsync`, so it does not even fail loudly.**
  `services/merchantconfiguration/CMIBills.MerchantConfiguration/Data/PointsOfServices/EfCorePointsOfServiceRepository.Extended.cs:38-45`
  — `GetByActorIdAsync` returns an arbitrary row. Its three callers are all **authorization**:
  `Services/Authorization/OwningOperatorResolver.cs:85`, `Services/Authorization/ActorAccessResolver.cs:114`,
  `Services/UserActorAssignments/UserAccessTreeCalculator.cs:136`. A duplicate `ActorId` means the owning
  operator, and therefore the access scope, resolves arbitrarily.
- **Payment keeps its own keyless projection over the same physical table**
  (`services/payment/CMIBills.Payment/Data/PaymentDbContext.cs:338-344`), queried the same way at
  `services/payment/CMIBills.Payment/Data/Authorization/ActorHierarchyReadRepository.cs:69-73`. The same
  ambiguity reaches Payment's authorization independently.
- **Anything written as `FindAsync(p => p.ActorId == pdvId)` throws here** — the same `SingleOrDefault`
  shape that breaks SoftPOS login on `dev-cmi`.

### P1 does not close the view's hole, and should not be described as if it does

`vw_terminal_configuration2` — the view every terminal's configuration is read through — joins
`PointsOfServices` on `ActorId` three times per evaluation, in
`services/merchantconfiguration/CMIBills.MerchantConfiguration/Migrations/PostgreSQL/20260813120000_FixTerminalConfigViewPaymentMethodIsActive.cs`:

```sql
     LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId" = pos_1."ActorId"   -- :46,  modes CTE
     LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId" = pos_1."ActorId"   -- :89,  methods CTE
     LEFT JOIN "PointsOfServices" pos   ON t."PdvId"   = pos."ActorId"     -- :151, main select
     LEFT JOIN "Operators"        op    ON pos."ParentActorId" = op."ActorId"  -- :153
```

The view contains **no `IsDeleted` predicate anywhere** — a grep for `IsDeleted` across that migration
returns nothing but a header comment. It therefore joins soft-deleted `PointsOfServices` rows too. So:

- A live-rows-only unique index (P1) leaves the view exposed. Soft-delete a PDV and re-create it for the
  same actor — a sequence P1 permits by design — and the view returns two rows per terminal.
- Making the index unique over *all* rows would close that hole but forbid soft-delete-and-recreate,
  which contradicts ABP's soft-delete model and the deliberate live-only semantics of T1, T2 and T4.

The honest resolution is two changes, not one: ship **P1** as live-only, consistent with T1/T2/T4, **and**
add `AND pos."IsDeleted" = false` to the view's three joins. The second is a view change, and in this
codebase the terminal-config view re-provisions on MerchantConfiguration startup, so it rides an app
deploy and is a separate, coordinated change owned by whoever owns the view.

That view change has a test dependency worth stating up front: a golden master copy lives at
`services/merchantconfiguration/CMIBills.MerchantConfiguration.MenuTests/GoldenMaster/vw_terminal_configuration2.golden.sql`
and is asserted line by line at
`CMIBills.MerchantConfiguration.MenuTests/TpeConfiguration/TerminalConfigurationViewGoldenMasterTests.cs:157`
and `:225`. It must be regenerated in the same change.

---

## Summary of what to ship

| Deliverable | Where |
|---|---|
| T4 migration, both dialects | new `services/posauthentication/CMIBills.POSAuthentication/Migrations/PostgreSQL/20260914090000_AddTerminalSerialNumberUniqueIndex.cs`, plus a hand-authored Oracle-folder twin on `release/v1.0.5` |
| T4 migration test | sibling of `CMIBills.POSAuthentication.Tests/Services/Terminals/TerminalParentTerminalIdMigrationTests.cs` |
| A1, P1 migrations | MerchantConfiguration, separate single-purpose files, hand-written, **after** their cleanups |
| T-FK | blocked on the cross-service ruling in §2.3 **and** on clearing the six orphan rows |
| Q-T4 / Q-T5 / Q-A1 / Q-P1 / Q-P1b / Q-A2 / Q-DRIFT | appended to `Migrations/PreflightAudit/preflight_multimerchant.{postgres,oracle}.sql`, one README row each |
| `dev-cmi` remediation | §4 steps 1-4, business decision recorded, then soft-delete the loser, then targeted Redis key deletion |

Flagged to other owners, not fixed here: the Oracle `SerialNumber NOT NULL` versus empty-serial hosting
contradiction (§2.4a); `vw_terminal_configuration2` missing every `IsDeleted` filter (§6); the `dev`
model snapshot stamped Oracle (§5); the four serial guards using `FindAsync` where `AnyAsync` is wanted
(§1); the uncoded `BusinessException` and `UserFriendlyException` on the actor duplicate checks (§1); and
the pre-flight gate that was declared and not honoured (§5).
