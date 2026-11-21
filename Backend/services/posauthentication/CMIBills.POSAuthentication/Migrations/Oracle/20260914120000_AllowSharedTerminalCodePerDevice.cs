using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.POSAuthentication.Migrations.Oracle
{
    /// <summary>
    /// One CMI code, one row per phone: the code may repeat, the device may not (Oracle chain).
    /// Oracle branch of the dual-dialect dev migration of the same id, in release's Oracle-folder
    /// convention.
    ///
    /// <para>
    /// A SoftPOS merchant is issued ONE CMI terminal code and installs the app on several phones.
    /// The old unique index on <c>ExternalTerminalId</c> made that impossible - the second phone
    /// could not be enrolled. This drops it and replaces it with two uniques that say what is
    /// actually required: a device (serial) belongs to exactly one row, and a (code, serial) pair is
    /// unique. The <b>row id stays unique; only the CODE repeats.</b>
    /// </para>
    ///
    /// <para>
    /// ORACLE HAS NO PARTIAL INDEX. The equivalent is a FUNCTION-BASED index whose key expression
    /// evaluates to NULL for every row the PostgreSQL <c>WHERE</c> clause would have excluded: Oracle
    /// stores no index entry when ALL key columns are NULL, so those rows drop out of the uniqueness
    /// check exactly as they do under a partial index.
    /// </para>
    ///
    /// <para>
    /// NOTE THE ASYMMETRY against the PostgreSQL twin: there is deliberately no
    /// <c>"SerialNumber" &lt;&gt; ''</c> term on the first index. Oracle stores <c>''</c> AS NULL, so
    /// the un-enrolled rows that PostgreSQL has to exclude by hand are excluded here by the same
    /// all-NULL-key rule that excludes the soft-deleted ones. On the composite index the serial test
    /// IS written out, because without it a row with a NULL serial would still index its code.
    /// <c>IsDeleted</c> is NUMBER(1) - Oracle 19c has no BOOLEAN - so the test is <c>= 0</c>.
    /// </para>
    ///
    /// <para>
    /// <b>No lookup index is lost.</b> The composite
    /// <c>(ExternalTerminalId, SerialNumber)</c> is leftmost-prefixed on the code, so every existing
    /// by-code query still has an index to use.
    /// </para>
    ///
    /// <para>
    /// <b>DO NOT APPLY</b> before checking the target for two live rows sharing a serial number.
    /// Both uniques are created over data that was never constrained this way, and a duplicate aborts
    /// the migration with ORA-01452. That refusal is intended: two rows claiming one physical device
    /// is a provisioning fault, and silently keeping both is worse than stopping.
    /// </para>
    /// </summary>
    public partial class AllowSharedTerminalCodePerDevice : Migration
    {
        internal const string ExternalTerminalIdIndex = "IX_Terminals_ExternalTerminalId_Active";
        internal const string SerialNumberIndex = "IX_Terminals_SerialNumber_Active";
        internal const string CodeSerialIndex = "IX_Terminals_ExternalTerminalId_SerialNumber_Active";

        // PRE-FLIGHT GUARD. The serial index below is UNIQUE over a column that was never constrained,
        // so a target holding two live rows for one device aborts it with a bare ORA-01452 - raised
        // deep inside OnPreApplicationInitialization, which the runtime migrator turns into a crash
        // loop whose only clue is a docs URL. That is exactly what bit dev-cmi (serial a07b21dfac8182a3
        // on two live rows). Detect the duplicate FIRST and stop with a message that names the fault,
        // the count, an example serial and the fix. Runs before any DDL, so nothing is half-applied,
        // and is a no-op on clean data. This is the offline PreflightAudit Q3 gate, made automatic.
        private const string DuplicateLiveSerialGuard =
            "DECLARE v_dupes NUMBER; v_sample VARCHAR2(300); " +
            "BEGIN " +
            "  SELECT COUNT(*), MAX(txt) INTO v_dupes, v_sample FROM (" +
            "    SELECT \"SerialNumber\" || ' (x' || COUNT(*) || ')' AS txt " +
            "      FROM \"Terminals\" " +
            "     WHERE \"IsDeleted\" = 0 AND \"SerialNumber\" IS NOT NULL " +
            "     GROUP BY \"SerialNumber\" HAVING COUNT(*) > 1); " +
            "  IF v_dupes > 0 THEN " +
            "    RAISE_APPLICATION_ERROR(-20914, " +
            "      'AllowSharedTerminalCodePerDevice: cannot create unique index ' || " +
            "      'IX_Terminals_SerialNumber_Active - ' || v_dupes || " +
            "      ' device serial(s) are shared by more than one live terminal (e.g. ' || v_sample || " +
            "      '). Two live rows for one physical device is a provisioning fault; SoftPOS login ' || " +
            "      'resolves a device by SerialNumber alone and would throw for it forever. FIX: ' || " +
            "      'soft-delete the wrong duplicate (keep the row that carries payment/auth history), ' || " +
            "      'then restart. See Migrations/PreflightAudit/README.md and ' || " +
            "      'etc/docker/dedupe-terminal-serials-oracle.py. No schema change was applied.'); " +
            "  END IF; " +
            "END;";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fail loud and actionable before touching the schema (see DuplicateLiveSerialGuard).
            migrationBuilder.Sql(DuplicateLiveSerialGuard);

            // One physical device belongs to exactly one live, enrolled row.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"" + SerialNumberIndex + "\" ON \"Terminals\" " +
                "(CASE WHEN \"IsDeleted\" = 0 THEN \"SerialNumber\" END)");

            // Both key expressions must collapse to NULL together, otherwise an un-enrolled row would
            // contribute a partially-NULL key and still be indexed.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"" + CodeSerialIndex + "\" ON \"Terminals\" (" +
                "CASE WHEN \"IsDeleted\" = 0 AND \"SerialNumber\" IS NOT NULL " +
                "THEN \"ExternalTerminalId\" END, " +
                "CASE WHEN \"IsDeleted\" = 0 AND \"SerialNumber\" IS NOT NULL " +
                "THEN \"SerialNumber\" END)");

            // Dropped LAST, so the table is never left without a uniqueness guarantee on the code
            // while the new ones are being built.
            migrationBuilder.Sql("DROP INDEX \"" + ExternalTerminalIdIndex + "\"");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Fails with ORA-01452 if two live rows share a terminal code by now - which is the whole
            // point of the change, so reverting after real multi-device enrolment needs a data
            // decision first, not a retry.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"" + ExternalTerminalIdIndex + "\" ON \"Terminals\" " +
                "(CASE WHEN \"IsDeleted\" = 0 THEN \"ExternalTerminalId\" END)");

            migrationBuilder.Sql("DROP INDEX \"" + CodeSerialIndex + "\"");
            migrationBuilder.Sql("DROP INDEX \"" + SerialNumberIndex + "\"");
        }
    }
}
