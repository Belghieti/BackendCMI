-- =================================================================================================
--  Terminal.IsSoftPos vs Terminal.TerminalTypeId  -  DRIFT BASELINE          dialect: PostgreSQL
--  Environments: dev / .131 / .132  (Host=...;Database=CMIBills)
--  See README.md in this folder for what a non-empty result means and how to run this.
--
--  Read-only. No DDL, no DML, no temp objects. Safe to run against any environment at any time.
--  All four queries are independent - run them in order and keep the whole output as the baseline.
-- =================================================================================================


-- -------------------------------------------------------------------------------------------------
-- Q0  REFERENCE DATA - what the seeded terminal types actually are in THIS environment.
--     The Guids are generated per environment by MerchantConfigurationDataSeeder, so they differ
--     everywhere. Capture them: the rest of the output is unreadable without this table.
-- -------------------------------------------------------------------------------------------------
SELECT tt."Id"        AS terminal_type_id,
       tt."Name"      AS terminal_type_name,
       tt."Category"  AS category,
       tt."IsActive"  AS is_active
FROM "TerminalTypes" tt
ORDER BY tt."Name";


-- -------------------------------------------------------------------------------------------------
-- Q1  CENSUS - the cross-tab. Every non-deleted terminal bucketed by (terminal type, IsSoftPos).
--     EXPECTED-CLEAN shape is exactly two rows:  ('TPE', false, n)  and  ('SoftPOS', true, m).
--     Any other row is drift or unresolvable reference data. This query is always non-empty when
--     terminals exist - it is the census, not the gate. The gate is Q2.
-- -------------------------------------------------------------------------------------------------
SELECT COALESCE(tt."Name", '<<unresolvable-type-id>>') AS terminal_type_name,
       t."IsSoftPos"                                   AS is_softpos,
       COUNT(*)                                        AS row_count
FROM "Terminals" t
LEFT JOIN "TerminalTypes" tt ON tt."Id" = t."TerminalTypeId"
WHERE t."IsDeleted" = false
GROUP BY COALESCE(tt."Name", '<<unresolvable-type-id>>'), t."IsSoftPos"
ORDER BY 1, 2;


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
           WHEN tt."Id" IS NULL                                              THEN 'unresolvable-type-id'
           WHEN UPPER(tt."Name") = 'SOFTPOS' AND t."IsSoftPos" IS NOT TRUE   THEN 'softpos-type-but-flag-false'
           WHEN UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" IS TRUE      THEN 'non-softpos-type-but-flag-true'
       END                                                                   AS classification,
       COALESCE(tt."Name", '<<unresolvable-type-id>>')                       AS terminal_type_name,
       t."IsSoftPos"                                                         AS is_softpos,
       COUNT(*)                                                              AS row_count,
       MIN(t."CreationTime")                                                 AS oldest_row,
       MAX(t."CreationTime")                                                 AS newest_row
FROM "Terminals" t
LEFT JOIN "TerminalTypes" tt ON tt."Id" = t."TerminalTypeId"
WHERE t."IsDeleted" = false
  AND (
        tt."Id" IS NULL
        OR (UPPER(tt."Name") =  'SOFTPOS' AND t."IsSoftPos" IS NOT TRUE)
        OR (UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" IS TRUE)
      )
GROUP BY 1, 2, 3
ORDER BY 1, 2, 3;


-- -------------------------------------------------------------------------------------------------
-- Q3  DETAIL - the individual drifted terminals, for the baseline record and for any repair plan.
--     CreationTime is the column that settles the "was this us?" argument: compare it against the
--     date the multi-merchant branch was first deployed to the environment.
--     Run this only if Q2 returned rows.
-- -------------------------------------------------------------------------------------------------
SELECT t."Id"                  AS terminal_id,
       t."ExternalTerminalId"  AS external_terminal_id,
       t."SerialNumber"        AS serial_number,
       t."TerminalTypeId"      AS terminal_type_id,
       tt."Name"               AS terminal_type_name,
       t."IsSoftPos"           AS is_softpos,
       (t."Imprint" IS NOT NULL AND t."Imprint" <> '') AS has_hardware_imprint,
       t."PdvId"               AS pdv_id,
       t."ActorId"             AS actor_id,
       t."CreationTime"        AS creation_time
FROM "Terminals" t
LEFT JOIN "TerminalTypes" tt ON tt."Id" = t."TerminalTypeId"
WHERE t."IsDeleted" = false
  AND (
        tt."Id" IS NULL
        OR (UPPER(tt."Name") =  'SOFTPOS' AND t."IsSoftPos" IS NOT TRUE)
        OR (UPPER(tt."Name") <> 'SOFTPOS' AND t."IsSoftPos" IS TRUE)
      )
ORDER BY t."CreationTime";


-- -------------------------------------------------------------------------------------------------
-- Q4  FALLBACK - use ONLY if "TerminalTypes" is not visible from the POSAuthentication connection
--     (today every service shares the one CMIBills database, so Q1-Q3 work; this is insurance for
--     the day that stops being true). Cross-tab on the raw Guid and resolve the names by hand
--     against Q0 run on a MerchantConfiguration connection.
-- -------------------------------------------------------------------------------------------------
SELECT t."TerminalTypeId" AS terminal_type_id,
       t."IsSoftPos"      AS is_softpos,
       COUNT(*)           AS row_count
FROM "Terminals" t
WHERE t."IsDeleted" = false
GROUP BY t."TerminalTypeId", t."IsSoftPos"
ORDER BY 1, 2;
