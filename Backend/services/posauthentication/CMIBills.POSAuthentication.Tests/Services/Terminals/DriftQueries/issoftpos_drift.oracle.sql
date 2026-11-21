-- =================================================================================================
--  Terminal.IsSoftPos vs Terminal.TerminalTypeId  -  DRIFT BASELINE               dialect: Oracle
--  Environment: QA  -  172.16.13.170 / BDEV19C, schema QACMIBILLS  (Oracle 19c)
--  See README.md in this folder for what a non-empty result means and how to run this.
--
--  Read-only. No DDL, no DML, no temp objects.
--
--  ORACLE-SPECIFIC NOTES - the differences that actually bite here:
--    * IDENTIFIERS ARE MIXED CASE AND MUST BE QUOTED. EF Core created "Terminals", "IsSoftPos",
--      "TerminalTypeId"... Unquoted terminals / issoftpos are folded to upper case and will fail
--      with ORA-00942 / ORA-00904.
--    * THERE IS NO BOOLEAN TYPE in Oracle 19c SQL. The EF Core Oracle provider stores bool as
--      NUMBER(1), so IsSoftPos / IsDeleted are 0 and 1, not false and true. Confirm before trusting
--      the output - see Q-PRE below.
--    * GROUP BY BY POSITION IS NOT SUPPORTED on 19c (it arrived in 23ai). Every grouped expression
--      is therefore written out in full below, unlike the PostgreSQL script.
--    * Guids are RAW(16) written by .NET Guid.ToByteArray(), i.e. MIXED-ENDIAN versus the textual
--      form. RAWTOHEX output will NOT read like the Guid you see in the API - that is expected, and
--      it does not affect the joins here, because both sides were written by .NET the same way.
--      Compare ids to each other, never to a hand-typed Guid string.
-- =================================================================================================

-- Only needed if you did not connect as QACMIBILLS itself. Harmless no-op if you did.
ALTER SESSION SET CURRENT_SCHEMA = QACMIBILLS;

-- Makes the CreationTime columns in Q2/Q3 legible instead of truncated to a date.
ALTER SESSION SET NLS_TIMESTAMP_FORMAT = 'YYYY-MM-DD HH24:MI:SS';


-- -------------------------------------------------------------------------------------------------
-- Q-PRE  SANITY - confirm the physical types before reading anything into the results.
--        Expect IsSoftPos and IsDeleted as NUMBER(1,0). If they come back CHAR(1) instead, this
--        environment was provisioned by hand rather than by EF Core: replace every "= 1" with
--        "= 'Y'" and every "= 0" with "= 'N'" below before running the rest.
-- -------------------------------------------------------------------------------------------------
SELECT column_name, data_type, data_length, data_precision, data_scale, nullable
FROM   all_tab_columns
WHERE  owner = 'QACMIBILLS'
  AND  table_name IN ('Terminals', 'TerminalTypes')
  AND  column_name IN ('Id', 'IsSoftPos', 'IsDeleted', 'TerminalTypeId', 'Name', 'CreationTime')
ORDER  BY table_name, column_name;


-- -------------------------------------------------------------------------------------------------
-- Q0  REFERENCE DATA - what the seeded terminal types actually are in THIS environment.
--     The Guids are generated per environment by MerchantConfigurationDataSeeder, so they differ
--     everywhere. Capture them: the rest of the output is unreadable without this table.
-- -------------------------------------------------------------------------------------------------
SELECT RAWTOHEX(tt."Id") AS terminal_type_id_hex,
       tt."Name"         AS terminal_type_name,
       tt."Category"     AS category,
       tt."IsActive"     AS is_active
FROM   "TerminalTypes" tt
ORDER  BY tt."Name";


-- -------------------------------------------------------------------------------------------------
-- Q1  CENSUS - the cross-tab. Every non-deleted terminal bucketed by (terminal type, IsSoftPos).
--     EXPECTED-CLEAN shape is exactly two rows:  ('TPE', 0, n)  and  ('SoftPOS', 1, m).
--     Any other row is drift or unresolvable reference data. This query is always non-empty when
--     terminals exist - it is the census, not the gate. The gate is Q2.
-- -------------------------------------------------------------------------------------------------
SELECT NVL(tt."Name", '<<unresolvable-type-id>>') AS terminal_type_name,
       t."IsSoftPos"                              AS is_softpos,
       COUNT(*)                                   AS row_count
FROM   "Terminals" t
LEFT   JOIN "TerminalTypes" tt ON tt."Id" = t."TerminalTypeId"
WHERE  t."IsDeleted" = 0
GROUP  BY NVL(tt."Name", '<<unresolvable-type-id>>'), t."IsSoftPos"
ORDER  BY 1, 2;


-- -------------------------------------------------------------------------------------------------
-- Q2  THE GATE - returns ZERO ROWS when the environment is clean.
--     ANY row returned here is PRE-EXISTING drift. Record it as the S0.3 baseline; it predates the
--     multi-merchant work and must not be attributed to it.
--
--     classification:
--       softpos-type-but-flag-false      the row IS a SoftPOS by reference data, but the persisted
--                                        flag says otherwise. It cannot use the SoftPOS login flow,
--                                        cannot be activated via SetSoftPosDeviceCodeAsync, and was
--                                        issued a hardware imprint at creation. Most likely cause:
--                                        created from the back office, which sends TerminalTypeId
--                                        but no TerminalTypeCode.
--       non-softpos-type-but-flag-true   the row is hardware by reference data but authenticates as
--                                        SoftPOS and gets clientType=SoftPos in its session token.
--       unresolvable-type-id             TerminalTypeId matches no TerminalTypes row (typically the
--                                        all-zero Guid written when the create request omitted the
--                                        field). Not drift by itself, but the pair cannot be checked.
-- -------------------------------------------------------------------------------------------------
SELECT CASE
           WHEN tt."Id" IS NULL                                             THEN 'unresolvable-type-id'
           WHEN UPPER(tt."Name") =  'SOFTPOS' AND t."IsSoftPos" = 0         THEN 'softpos-type-but-flag-false'
           WHEN UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" = 1         THEN 'non-softpos-type-but-flag-true'
       END                                                                  AS classification,
       NVL(tt."Name", '<<unresolvable-type-id>>')                           AS terminal_type_name,
       t."IsSoftPos"                                                        AS is_softpos,
       COUNT(*)                                                             AS row_count,
       MIN(t."CreationTime")                                                AS oldest_row,
       MAX(t."CreationTime")                                                AS newest_row
FROM   "Terminals" t
LEFT   JOIN "TerminalTypes" tt ON tt."Id" = t."TerminalTypeId"
WHERE  t."IsDeleted" = 0
  AND  (
         tt."Id" IS NULL
         OR (UPPER(tt."Name") =  'SOFTPOS' AND t."IsSoftPos" = 0)
         OR (UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" = 1)
       )
GROUP  BY CASE
              WHEN tt."Id" IS NULL                                          THEN 'unresolvable-type-id'
              WHEN UPPER(tt."Name") =  'SOFTPOS' AND t."IsSoftPos" = 0      THEN 'softpos-type-but-flag-false'
              WHEN UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" = 1      THEN 'non-softpos-type-but-flag-true'
          END,
          NVL(tt."Name", '<<unresolvable-type-id>>'),
          t."IsSoftPos"
ORDER  BY 1, 2, 3;


-- -------------------------------------------------------------------------------------------------
-- Q3  DETAIL - the individual drifted terminals, for the baseline record and for any repair plan.
--     CreationTime is the column that settles the "was this us?" argument: compare it against the
--     date the multi-merchant branch was first deployed to the environment.
--     Run this only if Q2 returned rows.
-- -------------------------------------------------------------------------------------------------
SELECT RAWTOHEX(t."Id")             AS terminal_id_hex,
       t."ExternalTerminalId"       AS external_terminal_id,
       t."SerialNumber"             AS serial_number,
       RAWTOHEX(t."TerminalTypeId") AS terminal_type_id_hex,
       tt."Name"                    AS terminal_type_name,
       t."IsSoftPos"                AS is_softpos,
       CASE WHEN t."Imprint" IS NOT NULL AND t."Imprint" <> ' ' THEN 1 ELSE 0 END AS has_hardware_imprint,
       RAWTOHEX(t."PdvId")          AS pdv_id_hex,
       RAWTOHEX(t."ActorId")        AS actor_id_hex,
       t."CreationTime"             AS creation_time
FROM   "Terminals" t
LEFT   JOIN "TerminalTypes" tt ON tt."Id" = t."TerminalTypeId"
WHERE  t."IsDeleted" = 0
  AND  (
         tt."Id" IS NULL
         OR (UPPER(tt."Name") =  'SOFTPOS' AND t."IsSoftPos" = 0)
         OR (UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" = 1)
       )
ORDER  BY t."CreationTime";
-- NOTE on has_hardware_imprint: Oracle stores the empty string AS NULL, so a SoftPOS row created
-- with Imprint = "" comes back NULL here, not ''. The IS NOT NULL test above is what does the work;
-- the <> ' ' guard only catches a hand-inserted single space.


-- -------------------------------------------------------------------------------------------------
-- Q4  FALLBACK - use ONLY if "TerminalTypes" is not visible from the POSAuthentication connection
--     (today every service shares the one QACMIBILLS schema, so Q1-Q3 work; this is insurance for
--     the day that stops being true). Cross-tab on the raw Guid and resolve the names by hand
--     against Q0 run on a MerchantConfiguration connection.
-- -------------------------------------------------------------------------------------------------
SELECT RAWTOHEX(t."TerminalTypeId") AS terminal_type_id_hex,
       t."IsSoftPos"                AS is_softpos,
       COUNT(*)                     AS row_count
FROM   "Terminals" t
WHERE  t."IsDeleted" = 0
GROUP  BY RAWTOHEX(t."TerminalTypeId"), t."IsSoftPos"
ORDER  BY 1, 2;
