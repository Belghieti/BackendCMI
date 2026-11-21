-- =================================================================================================
--  S2.1  PRE-FLIGHT AUDIT for migration 20260822090000_AddTerminalParentTerminalId
--                                                                                 dialect: Oracle
--  Environment: QA  -  172.16.13.170 / BDEV19C, schema QACMIBILLS  (Oracle 19c)
--  See README.md in this folder for what a non-empty result means and for the go / no-go rule.
--
--  READ-ONLY. No DDL, no DML, no temp objects. Safe to run against a live environment.
--
--  ORACLE-SPECIFIC NOTES - the differences that actually bite here:
--    * IDENTIFIERS ARE MIXED CASE AND MUST BE QUOTED. EF Core created "Terminals", "PdvId",
--      "IsDeleted". Unquoted names fold to upper case and fail with ORA-00942 / ORA-00904.
--    * THERE IS NO BOOLEAN TYPE on 19c. "IsDeleted" / "IsSoftPos" are NUMBER(1) holding 0 / 1.
--      Q-PRE verifies this before anything downstream is trusted.
--    * GROUP BY BY POSITION IS NOT SUPPORTED on 19c (it arrived in 23ai), so every grouped
--      expression is written out in full.
--    * Guids are RAW(16) written by .NET Guid.ToByteArray(), i.e. MIXED-ENDIAN versus the textual
--      form. RAWTOHEX output will NOT read like the Guid the API shows. Compare ids to each other,
--      never to a hand-typed Guid string. The all-zero Guid is the one exception - it is
--      endian-invariant, which is why Q4 can test it literally.
--    * ORACLE STORES THE EMPTY STRING AS NULL. A SoftPOS row created with SerialNumber = "" comes
--      back NULL here, not ''. Every empty-string test below is written as IS NULL for that reason.
-- =================================================================================================

-- Only needed if you did not connect as QACMIBILLS itself. Harmless no-op if you did.
ALTER SESSION SET CURRENT_SCHEMA = QACMIBILLS;

-- Makes the CreationTime columns legible instead of truncated to a date.
ALTER SESSION SET NLS_TIMESTAMP_FORMAT = 'YYYY-MM-DD HH24:MI:SS';


-- -------------------------------------------------------------------------------------------------
-- Q-PRE  SANITY - the physical shape the migration is about to change.
--        Expect "PdvId" RAW(16) NULLABLE = 'N', and NO "ParentTerminalId" row in the output.
--        If "PdvId" already reads 'Y', the migration has already been applied here.
--        If "IsDeleted" / "IsSoftPos" come back CHAR(1) rather than NUMBER(1,0), this schema was
--        provisioned by hand rather than by EF Core: replace every "= 0" with "= 'N'" below.
-- -------------------------------------------------------------------------------------------------
SELECT column_name, data_type, data_length, data_precision, data_scale, nullable
FROM   all_tab_columns
WHERE  owner = 'QACMIBILLS'
  AND  table_name = 'Terminals'
  AND  column_name IN ('Id', 'PdvId', 'ParentTerminalId', 'ExternalTerminalId',
                       'SerialNumber', 'IsDeleted', 'IsSoftPos')
ORDER  BY column_name;

-- Existing indexes and constraints. Expect the primary key and nothing else.
SELECT i.index_name, i.uniqueness, i.index_type,
       LISTAGG(c.column_name, ', ') WITHIN GROUP (ORDER BY c.column_position) AS cols
FROM   all_indexes i
JOIN   all_ind_columns c ON c.index_owner = i.owner AND c.index_name = i.index_name
WHERE  i.table_owner = 'QACMIBILLS' AND i.table_name = 'Terminals'
GROUP  BY i.index_name, i.uniqueness, i.index_type
ORDER  BY i.index_name;

SELECT constraint_name, constraint_type, search_condition_vc, status
FROM   all_constraints
WHERE  owner = 'QACMIBILLS' AND table_name = 'Terminals'
ORDER  BY constraint_type, constraint_name;


-- -------------------------------------------------------------------------------------------------
-- Q0  CENSUS - the population every later query is a fraction of. Not a finding.
-- -------------------------------------------------------------------------------------------------
SELECT COUNT(*)                                                  AS terminals_total,
       SUM(CASE WHEN "IsDeleted" = 0 THEN 1 ELSE 0 END)          AS terminals_live,
       SUM(CASE WHEN "IsDeleted" = 1 THEN 1 ELSE 0 END)          AS terminals_soft_deleted
FROM   "Terminals";


-- -------------------------------------------------------------------------------------------------
-- Q1  GATE - duplicate "ExternalTerminalId" among NON-DELETED terminals.
--     ZERO ROWS REQUIRED. The migration creates the function-based unique index
--         UNIQUE INDEX "IX_Terminals_ExternalTerminalId_Active"
--             ON "Terminals" (CASE WHEN "IsDeleted" = 0 THEN "ExternalTerminalId" END)
--     Any row here makes CREATE UNIQUE INDEX fail with ORA-01452 and rolls the migration back.
--
--     Soft-deleted duplicates are DELIBERATELY excluded: the CASE yields NULL for them and Oracle
--     does not index all-NULL keys, so retired codes can be reissued. That is the same semantics
--     the PostgreSQL partial index gives, reached a different way.
-- -------------------------------------------------------------------------------------------------
SELECT "ExternalTerminalId"                                      AS external_terminal_id,
       COUNT(*)                                                  AS live_row_count,
       MIN("CreationTime")                                       AS oldest_row,
       MAX("CreationTime")                                       AS newest_row,
       LISTAGG(RAWTOHEX("Id"), ', ') WITHIN GROUP (ORDER BY "CreationTime") AS terminal_ids_hex
FROM   "Terminals"
WHERE  "IsDeleted" = 0
GROUP  BY "ExternalTerminalId"
HAVING COUNT(*) > 1
ORDER  BY COUNT(*) DESC, "ExternalTerminalId";


-- -------------------------------------------------------------------------------------------------
-- Q2  GATE - null / empty / whitespace-only "ExternalTerminalId" among non-deleted terminals.
--     Oracle does not index an all-NULL key either, so N null rows do not break the index. They
--     are still reported: a hosted terminal is addressed by its terminal code, and a null one is
--     unaddressable. Data-quality finding, not necessarily a migration blocker - see README.
-- -------------------------------------------------------------------------------------------------
SELECT RAWTOHEX("Id")                                            AS terminal_id_hex,
       "ExternalTerminalId"                                      AS external_terminal_id,
       "SerialNumber"                                            AS serial_number,
       RAWTOHEX("PdvId")                                         AS pdv_id_hex,
       "CreationTime"                                            AS creation_time
FROM   "Terminals"
WHERE  "IsDeleted" = 0
  AND  ("ExternalTerminalId" IS NULL OR TRIM("ExternalTerminalId") IS NULL)
ORDER  BY "CreationTime";


-- -------------------------------------------------------------------------------------------------
-- Q3  INFORMATIONAL - duplicate "SerialNumber" among non-deleted terminals.
--     NOT a migration blocker: no index on SerialNumber is created. Recorded because serial
--     uniqueness is application-level only, and because SoftPOS rows legitimately carry an empty
--     serial - which Oracle stores as NULL, so they land in the '<<null>>' bucket. Expected shape:
--     at most that one bucket. A duplicated NON-empty serial means two boxes claim one identity.
-- -------------------------------------------------------------------------------------------------
SELECT NVL("SerialNumber", '<<null>>')                           AS serial_number,
       COUNT(*)                                                  AS live_row_count,
       MAX("IsSoftPos")                                          AS any_softpos_in_bucket,
       LISTAGG("ExternalTerminalId", ', ') WITHIN GROUP (ORDER BY "ExternalTerminalId") AS external_terminal_ids
FROM   "Terminals"
WHERE  "IsDeleted" = 0
GROUP  BY NVL("SerialNumber", '<<null>>')
HAVING COUNT(*) > 1
ORDER  BY COUNT(*) DESC;


-- -------------------------------------------------------------------------------------------------
-- Q4  GATE - terminals whose "PdvId" does not resolve to an Actor row.
--     ZERO ROWS REQUIRED before the migration is applied.
--
--     After the widening, "PdvId IS NULL" MEANS "this box is a Host and has no merchant". A row
--     whose PdvId is the all-zero Guid, or points at an Actor that no longer exists, is a THIRD
--     state the model has no name for: it passes the CHECK (PdvId is not null) so it is classified
--     Standalone, but resolving its merchant yields nothing. It surfaces later as a payment that
--     cannot derive an AquereurID.
--
--     Requires "Actors" to be visible from this connection. On QA every service shares the one
--     QACMIBILLS schema, so it is. If that stops being true, run Q4-FALLBACK and resolve by hand.
-- -------------------------------------------------------------------------------------------------
SELECT CASE
           WHEN t."PdvId" = HEXTORAW('00000000000000000000000000000000')
               THEN 'pdvid-all-zero-guid'
           ELSE     'pdvid-no-matching-actor'
       END                                                       AS classification,
       RAWTOHEX(t."Id")                                          AS terminal_id_hex,
       t."ExternalTerminalId"                                    AS external_terminal_id,
       t."SerialNumber"                                          AS serial_number,
       RAWTOHEX(t."PdvId")                                       AS pdv_id_hex,
       RAWTOHEX(t."ActorId")                                     AS actor_id_hex,
       t."IsSoftPos"                                             AS is_softpos,
       t."CreationTime"                                          AS creation_time
FROM   "Terminals" t
LEFT   JOIN "Actors" a ON a."Id" = t."PdvId" AND a."IsDeleted" = 0
WHERE  t."IsDeleted" = 0
  AND  a."Id" IS NULL
ORDER  BY 1, t."CreationTime";


-- -------------------------------------------------------------------------------------------------
-- Q4-FALLBACK  Use ONLY if "Actors" is not visible from the POSAuthentication connection.
--              Catches the all-zero Guid half of Q4 and nothing else.
-- -------------------------------------------------------------------------------------------------
SELECT RAWTOHEX("Id")                                            AS terminal_id_hex,
       "ExternalTerminalId"                                      AS external_terminal_id,
       RAWTOHEX("PdvId")                                         AS pdv_id_hex,
       "CreationTime"                                            AS creation_time
FROM   "Terminals"
WHERE  "IsDeleted" = 0
  AND  "PdvId" = HEXTORAW('00000000000000000000000000000000')
ORDER  BY "CreationTime";


-- -------------------------------------------------------------------------------------------------
-- Q5  GATE - rows that would already violate the CHECK constraint the migration installs.
--
--         CHECK (  ("PdvId" IS NOT NULL AND "ParentTerminalId" IS NULL)      -- Standalone
--               OR ("PdvId" IS NULL     AND "ParentTerminalId" IS NULL)      -- Host
--               OR ("PdvId" IS NOT NULL AND "ParentTerminalId" IS NOT NULL)) -- Hosted
--
--     The only combination rejected is (PdvId IS NULL AND ParentTerminalId IS NOT NULL).
--     "ParentTerminalId" does not exist yet and "PdvId" is still NOT NULL, so this returns ZERO
--     BY CONSTRUCTION. It is written out anyway so the audit record proves it was checked, and so
--     re-running this file after the migration - where it becomes a real test - needs no edit.
-- -------------------------------------------------------------------------------------------------
-- BEFORE the migration ("ParentTerminalId" does not exist):
SELECT COUNT(*) AS rows_violating_intended_check_before_migration
FROM   "Terminals"
WHERE  "PdvId" IS NULL;

-- AFTER the migration (uncomment; ORA-00904 if run too early, which is the intended signal):
-- SELECT RAWTOHEX("Id"), "ExternalTerminalId", RAWTOHEX("PdvId"), RAWTOHEX("ParentTerminalId")
-- FROM   "Terminals"
-- WHERE  "PdvId" IS NULL AND "ParentTerminalId" IS NOT NULL;


-- -------------------------------------------------------------------------------------------------
-- Q6  GATE - duplicate ("ParentTerminalId", "PdvId") among non-deleted rows with a parent.
--     ZERO ROWS REQUIRED, and zero BY CONSTRUCTION before the migration: no row can have a parent
--     yet. Kept because this file is re-run after every later epic that writes hosted rows.
-- -------------------------------------------------------------------------------------------------
-- AFTER the migration (uncomment):
-- SELECT RAWTOHEX("ParentTerminalId") AS parent_terminal_id_hex,
--        RAWTOHEX("PdvId")            AS pdv_id_hex,
--        COUNT(*)                     AS live_row_count,
--        LISTAGG("ExternalTerminalId", ', ') WITHIN GROUP (ORDER BY "ExternalTerminalId") AS codes
-- FROM   "Terminals"
-- WHERE  "IsDeleted" = 0 AND "ParentTerminalId" IS NOT NULL
-- GROUP  BY RAWTOHEX("ParentTerminalId"), RAWTOHEX("PdvId")
-- HAVING COUNT(*) > 1;
