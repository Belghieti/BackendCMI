-- =============================================================================================
--  D13 DATA FIX — align the payment-method floors with the behaviour already in force
--
--  RUN THIS BEFORE deploying the D13 code fix. It is not a schema migration and EF does not
--  manage it; it is a one-off correction to catalogue values, and it is idempotent.
--
--  WHY THIS EXISTS
--  ---------------
--  Until the D13 fix, TerminalConfigurationAppService bound the payment-method limits to nested
--  "limits" / "commission" objects that vw_terminal_configuration2 does not emit. Both always
--  deserialised to null and the mapper substituted constants, so EVERY terminal in the fleet has
--  been enforcing min 0.5 / max 50000 / fee 0 regardless of what this table says. The configured
--  catalogue has never reached a device.
--
--  The code fix makes the catalogue authoritative. That is correct, and it means these rows stop
--  being decoration and start being enforced. The release audit measured what that does against
--  4,079 real payments:
--
--    * CEILINGS  — zero payments have ever exceeded any new ceiling. The largest payment on
--                  record is 11,902.34 and it never completed. Lowering QR Code Fatourati to
--                  10,000 and Especes to 20,000 refuses nothing. LEFT ALONE deliberately: they
--                  read as real business limits and undoing them would discard configuration for
--                  no measured reason.
--
--    * FEES      — every ActorPaymentMethods."FeesOverride" is 0, so the resolved fee is 0
--                  fleet-wide, identical to the old constant. Nothing to fix.
--
--    * FLOORS    — this is the only thing that would change behaviour. 55 card payments (2.6% of
--                  card traffic) fell below the new 5.00 floor and 9 QR payments (1.4%) below the
--                  new 10.00 floor. 64 of 4,079, about 1.6% of all traffic, would have been
--                  refused. THIS SCRIPT FIXES THAT, by restoring the floor that is actually in
--                  force today so the deploy is invisible to merchants.
--
--  0.50 is not an arbitrary choice: it is FallbackMinAmount, the exact value every terminal has
--  been given for as long as this code has existed. After this script the catalogue says what the
--  fleet already does, and any future change to a floor becomes a deliberate business decision
--  made in the back office rather than a side effect of a bug fix.
--
--  SCOPE — only the three methods that actually reach a terminal through the configuration view
--  are touched, matched BY CODE so the script is portable across environments:
--
--      '1'  Carte Bancaire        23 live entries    min 5.00  -> 0.50
--      '2'  QR Code Fatourati     12 live entries    min 10.00 -> 0.50
--      '3'  Especes                3 live entries    min 1.00  -> 0.50
--
--  Rows reaching no terminal are NOT touched: '4' (Cheque), '1111', 'qrCodeFatourati', 'test',
--  and the junk rows coded 'string'. Those are a separate data-hygiene job — see the note at the
--  bottom of this file.
-- =============================================================================================


-- ---------------------------------------------------------------------------------------------
--  POSTGRESQL
-- ---------------------------------------------------------------------------------------------

BEGIN;

-- 1. BEFORE. Keep this output with the change record.
SELECT "Code", "Name", "MinAmount", "MaxAmount", "TransactionFee"
FROM "PaymentMethods"
WHERE "Code" IN ('1', '2', '3')
ORDER BY "Code";

-- 2. THE FIX. Idempotent: re-running it updates zero rows.
UPDATE "PaymentMethods"
SET "MinAmount" = 0.50
WHERE "Code" IN ('1', '2', '3')
  AND "MinAmount" <> 0.50;

-- 3. AFTER. Expect min 0.50 on all three, ceilings untouched.
SELECT "Code", "Name", "MinAmount", "MaxAmount", "TransactionFee"
FROM "PaymentMethods"
WHERE "Code" IN ('1', '2', '3')
ORDER BY "Code";

-- 4. PROOF AT THE CONTRACT. Every live method entry must now show min_amount 0.5. This reads the
--    view the terminals actually consume, so it fails loudly if the join or the codes differ here.
SELECT m ->> 'method_id'   AS method,
       m ->> 'min_amount'  AS min_amount,
       m ->> 'max_amount'  AS max_amount,
       COUNT(*)            AS entries
FROM vw_terminal_configuration2 v,
     LATERAL jsonb_array_elements(v.payment_methods_data::jsonb) AS m
GROUP BY 1, 2, 3
ORDER BY 1;

COMMIT;


-- ---------------------------------------------------------------------------------------------
--  ORACLE — same three rows. Verified against 192.168.88.131/XEPDB1, which carries the same
--  catalogue and emits an identical 11-key payload from its own copy of the view.
-- ---------------------------------------------------------------------------------------------

-- SELECT "Code", "Name", "MinAmount", "MaxAmount", "TransactionFee"
--   FROM "PaymentMethods" WHERE "Code" IN ('1','2','3') ORDER BY "Code";
--
-- UPDATE "PaymentMethods"
--    SET "MinAmount" = 0.50
--  WHERE "Code" IN ('1','2','3')
--    AND "MinAmount" <> 0.50;
--
-- SELECT "Code", "Name", "MinAmount", "MaxAmount", "TransactionFee"
--   FROM "PaymentMethods" WHERE "Code" IN ('1','2','3') ORDER BY "Code";
--
-- COMMIT;


-- ---------------------------------------------------------------------------------------------
--  ROLLBACK — restores the values read from 192.168.88.131 on 2026-08-24, should the floors turn
--  out to be deliberate after all. Ceilings and fees are not listed because this script never
--  changes them.
-- ---------------------------------------------------------------------------------------------

-- UPDATE "PaymentMethods" SET "MinAmount" = 5   WHERE "Code" = '1';   -- Carte Bancaire
-- UPDATE "PaymentMethods" SET "MinAmount" = 10  WHERE "Code" = '2';   -- QR Code Fatourati
-- UPDATE "PaymentMethods" SET "MinAmount" = 1   WHERE "Code" = '3';   -- Especes


-- ---------------------------------------------------------------------------------------------
--  SEPARATE, NOT DONE HERE — catalogue hygiene
--
--  The audit also found rows that should probably not exist: two coded 'string' with min 0 / max 0
--  (affected twice to the QUALITEST actor, reaching no terminal), two coded 'test', one coded
--  '1111', and 'qrCodeFatourati' duplicating method '2'. None of them reaches a terminal today, so
--  none of them is urgent, and deleting catalogue rows that affectations point at is a bigger
--  decision than this script should make on its own. Left for a deliberate cleanup.
--
--  Note in particular that a 0 / 0 row is NOT repaired by the application either. EnsureUsableRange
--  only rejects MaxAmount < MinAmount; an all-zero pair is treated as a configured zero, on purpose,
--  because silently substituting a working number there would hide exactly this kind of data
--  problem. If such a row is ever affected to a live terminal, that terminal will correctly be told
--  it can take nothing — which is the signal, not the bug.
-- ---------------------------------------------------------------------------------------------
