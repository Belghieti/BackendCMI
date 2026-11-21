using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.POSAuthentication.Migrations.Oracle
{
    /// <summary>
    /// S2.2 — Multi-merchant TPE, additive schema (Oracle chain). Ported from the dual-dialect
    /// dev migration; this is the Oracle branch only, in release's Oracle-folder convention.
    ///
    /// <para>
    /// Adds the self-referencing <c>ParentTerminalId</c>, widens <c>PdvId</c> to nullable, and installs
    /// the CHECK constraint plus the two unique indexes that make the three terminal roles representable
    /// and mutually exclusive (Standalone / Host / Hosted). <b>No backfill</b> — every existing row already
    /// has a non-null <c>PdvId</c> and a null parent, so it is already Standalone.
    /// </para>
    ///
    /// <para>
    /// Oracle has no partial index: the two uniques are FUNCTION-BASED indexes whose key expression yields
    /// NULL for every row the PostgreSQL <c>WHERE</c> would have excluded (Oracle does not store an entry
    /// when all key columns are NULL, reproducing the partial semantics). <c>IsDeleted</c> is NUMBER(1),
    /// so the test is <c>= 0</c>, not <c>= false</c>.
    /// </para>
    ///
    /// <para>
    /// <b>DO NOT APPLY</b> before the pre-flight audit in <c>Migrations/PreflightAudit/</c> comes back clean
    /// on the target: both uniques are created over data never constrained, and a duplicate aborts with
    /// ORA-01452.
    /// </para>
    /// </summary>
    /// <inheritdoc />
    public partial class AddTerminalParentTerminalId : Migration
    {
        private const string TerminalsTable = "Terminals";
        private const string ParentTerminalIdColumn = "ParentTerminalId";
        private const string RoleCheckConstraint = "CK_Terminals_ParentTerminalId_PdvId_Role";
        private const string ParentForeignKey = "FK_Terminals_ParentTerminalId_Terminals_Id";
        private const string ExternalTerminalIdIndex = "IX_Terminals_ExternalTerminalId_Active";
        private const string ParentPdvIndex = "IX_Terminals_ParentTerminalId_PdvId_Active";

        // The three legal role shapes; quoted mixed-case identifiers are valid in Oracle.
        private const string RoleCheckSql =
            "(\"PdvId\" IS NOT NULL AND \"ParentTerminalId\" IS NULL) " +      // Standalone
            "OR (\"PdvId\" IS NULL AND \"ParentTerminalId\" IS NULL) " +       // Host
            "OR (\"PdvId\" IS NOT NULL AND \"ParentTerminalId\" IS NOT NULL)"; // Hosted

        // PRE-FLIGHT GUARD. ExternalTerminalId uniqueness has only ever been enforced in application
        // code, so a duplicate can exist from a race, a direct insert or a restore. The unique index
        // below would then abort with a bare ORA-01452 inside module init - a crash loop with a docs
        // URL. Detect it FIRST and stop with a message that names the duplicate code(s) and the fix.
        // This is the offline PreflightAudit Q1 gate, made automatic; no-op on clean data.
        private const string DuplicateLiveCodeGuard =
            "DECLARE v_dupes NUMBER; v_sample VARCHAR2(300); " +
            "BEGIN " +
            "  SELECT COUNT(*), MAX(txt) INTO v_dupes, v_sample FROM (" +
            "    SELECT \"ExternalTerminalId\" || ' (x' || COUNT(*) || ')' AS txt " +
            "      FROM \"Terminals\" " +
            "     WHERE \"IsDeleted\" = 0 AND \"ExternalTerminalId\" IS NOT NULL " +
            "     GROUP BY \"ExternalTerminalId\" HAVING COUNT(*) > 1); " +
            "  IF v_dupes > 0 THEN " +
            "    RAISE_APPLICATION_ERROR(-20822, " +
            "      'AddTerminalParentTerminalId: cannot create unique index ' || " +
            "      'IX_Terminals_ExternalTerminalId_Active - ' || v_dupes || " +
            "      ' terminal code(s) appear on more than one live terminal (e.g. ' || v_sample || " +
            "      '). Uniqueness of ExternalTerminalId is enforced in application code only, so a ' || " +
            "      'duplicate here is real. FIX: resolve the duplicate code(s) as a data decision ' || " +
            "      '(retire one row) then restart. See Migrations/PreflightAudit/README.md (Q1). ' || " +
            "      'No schema change was applied.'); " +
            "  END IF; " +
            "END;";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fail loud and actionable before touching the schema (see DuplicateLiveCodeGuard).
            migrationBuilder.Sql(DuplicateLiveCodeGuard);

            migrationBuilder.AddColumn<Guid>(
                name: ParentTerminalIdColumn,
                table: TerminalsTable,
                type: "RAW(16)",
                nullable: true);

            // Oracle's canonical widening is MODIFY ... NULL with no datatype (restating RAW(16) risks
            // ORA-01439-class complaints for no benefit).
            migrationBuilder.Sql("ALTER TABLE \"Terminals\" MODIFY (\"PdvId\" NULL)");

            migrationBuilder.AddForeignKey(
                name: ParentForeignKey,
                table: TerminalsTable,
                column: ParentTerminalIdColumn,
                principalTable: TerminalsTable,
                principalColumn: "Id");

            migrationBuilder.AddCheckConstraint(
                name: RoleCheckConstraint,
                table: TerminalsTable,
                sql: RoleCheckSql);

            // Function-based unique index: NULL key for every soft-deleted row, so a code can be reissued
            // after the terminal it belonged to is retired.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"" + ExternalTerminalIdIndex + "\" ON \"Terminals\" " +
                "(CASE WHEN \"IsDeleted\" = 0 THEN \"ExternalTerminalId\" END)");

            // One merchant may appear at most once on a given host. Both key expressions collapse to NULL
            // together, so a row with a NULL parent contributes no partially-NULL key.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"" + ParentPdvIndex + "\" ON \"Terminals\" (" +
                "CASE WHEN \"IsDeleted\" = 0 AND \"ParentTerminalId\" IS NOT NULL " +
                "THEN \"ParentTerminalId\" END, " +
                "CASE WHEN \"IsDeleted\" = 0 AND \"ParentTerminalId\" IS NOT NULL " +
                "THEN \"PdvId\" END)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX \"" + ParentPdvIndex + "\"");
            migrationBuilder.Sql("DROP INDEX \"" + ExternalTerminalIdIndex + "\"");
            migrationBuilder.DropCheckConstraint(name: RoleCheckConstraint, table: TerminalsTable);
            migrationBuilder.DropForeignKey(name: ParentForeignKey, table: TerminalsTable);
            migrationBuilder.DropColumn(name: ParentTerminalIdColumn, table: TerminalsTable);

            // Fails with ORA-02296 if any Host row exists (PdvId IS NULL). Deliberate: once a host has been
            // provisioned this migration is no longer free to reverse, and the failure says so.
            migrationBuilder.Sql("ALTER TABLE \"Terminals\" MODIFY (\"PdvId\" NOT NULL)");
        }
    }
}
