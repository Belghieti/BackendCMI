using CMIBills.MerchantConfiguration.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <summary>
    /// ORACLE twin of the performance-index migration of the same id (2026-09-17 DB audit).
    ///
    /// <para><b>Idempotent.</b> Oracle has no CREATE INDEX IF NOT EXISTS before 23c, so each index is
    /// created inside a PL/SQL block that swallows ORA-00955 ("name is already used by an existing
    /// object"). Safe on a fresh DB, on a re-run, and on the out-of-band-provisioned CMI schemas. Oracle
    /// DDL auto-commits, so no transaction handling is needed. Applied at app start by the runtime
    /// migrator under the ABP distributed lock, before traffic.</para>
    ///
    /// <para>Same columns as the PostgreSQL line. Plain b-tree (Oracle has no partial index; the code
    /// always appends IsDeleted = false so a plain index is enough). On a large table a DBA may build
    /// these ONLINE in a maintenance window before deploy; the ORA-00955 guard then makes this a no-op.</para>
    ///
    /// <para>Indexes:
    ///   IX_PointsOfServices_ActorId on PointsOfServices (ActorId)
    ///   IX_Operators_ActorId on Operators (ActorId)
    ///   IX_BillGroups_Code on BillGroups (Code)
    ///   IX_BillGroups_BillId on BillGroups (BillId)
    ///   IX_ActorPaymentMethods_ActorId on ActorPaymentMethods (ActorId)
    /// </para>
    /// </summary>
    [DbContext(typeof(MerchantConfigurationDbContext))]
    [Migration("20260917100000_AddPerformanceIndexes")]
    public partial class AddPerformanceIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'CREATE INDEX \"IX_PointsOfServices_ActorId\" ON \"PointsOfServices\" (\"ActorId\")'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -955 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'CREATE INDEX \"IX_Operators_ActorId\" ON \"Operators\" (\"ActorId\")'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -955 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'CREATE INDEX \"IX_BillGroups_Code\" ON \"BillGroups\" (\"Code\")'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -955 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'CREATE INDEX \"IX_BillGroups_BillId\" ON \"BillGroups\" (\"BillId\")'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -955 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'CREATE INDEX \"IX_ActorPaymentMethods_ActorId\" ON \"ActorPaymentMethods\" (\"ActorId\")'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -955 THEN RAISE; END IF; END;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'DROP INDEX \"IX_PointsOfServices_ActorId\"'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -1418 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'DROP INDEX \"IX_Operators_ActorId\"'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -1418 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'DROP INDEX \"IX_BillGroups_Code\"'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -1418 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'DROP INDEX \"IX_BillGroups_BillId\"'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -1418 THEN RAISE; END IF; END;");
            migrationBuilder.Sql("BEGIN EXECUTE IMMEDIATE 'DROP INDEX \"IX_ActorPaymentMethods_ActorId\"'; EXCEPTION WHEN OTHERS THEN IF SQLCODE != -1418 THEN RAISE; END IF; END;");
        }
    }
}
