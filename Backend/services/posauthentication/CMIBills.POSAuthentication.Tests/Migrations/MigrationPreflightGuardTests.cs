// =====================================================================================================
// GUARD CONTRACT (Oracle line) — the two migrations that enforce a NEW invariant on the already-populated
// Terminals table. Both create a UNIQUE index over a column that was never constrained, so on a target
// that already holds a duplicate they abort with a bare ORA-01452 raised deep inside
// OnPreApplicationInitialization — the mute crash-loop that took cmibills_posauthentication down on
// dev-cmi (serial N860W0B6100 on two live physical terminals), whose only clue was a docs URL.
//
// The fix is a PRE-FLIGHT GUARD as the FIRST statement of each Up(): it detects the duplicate and raises
// (ORA-20822 / ORA-20914) a message naming the fault, an example, and the remediation, before any DDL —
// so nothing is half-applied. It is the offline Migrations/PreflightAudit gates made automatic.
//
// This drives the real EF Up() and asserts (1) the first operation is the guard, (2) it precedes the
// unique index it protects, (3) its text is actionable. A failure here means a guard was dropped or
// reordered — restore it, do not delete the assertion. (This branch is the Oracle line: migration classes
// live in Migrations.Oracle and have no provider switch; the PostgreSQL twin of this test lives on dev.)
// =====================================================================================================

using System.Collections.Generic;
using CMIBills.POSAuthentication.Migrations.Oracle;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Migrations
{
    public class MigrationPreflightGuardTests
    {
        private const string Oracle = "Oracle.EntityFrameworkCore";

        private static IReadOnlyList<MigrationOperation> UpFor(Migration migration)
        {
            migration.ActiveProvider = Oracle;
            return migration.UpOperations;
        }

        private static string FirstGuardSql(IReadOnlyList<MigrationOperation> ops)
        {
            ops.Count.ShouldBeGreaterThan(0);
            var first = ops[0] as SqlOperation;
            first.ShouldNotBeNull(
                "the FIRST migration operation must be the pre-flight guard (raw SQL), before any DDL");
            return first!.Sql;
        }

        private static int IndexOfUniqueIndex(IReadOnlyList<MigrationOperation> ops, string indexName)
        {
            for (var i = 0; i < ops.Count; i++)
            {
                if (ops[i] is SqlOperation sql
                    && sql.Sql.Contains("CREATE UNIQUE INDEX")
                    && sql.Sql.Contains(indexName))
                {
                    return i;
                }
            }

            return -1;
        }

        [Fact]
        public void AllowShared_guards_duplicate_serial_before_creating_the_unique_index()
        {
            var ops = UpFor(new AllowSharedTerminalCodePerDevice());

            var guard = FirstGuardSql(ops);
            guard.ShouldContain("RAISE_APPLICATION_ERROR");
            guard.ShouldContain("IX_Terminals_SerialNumber_Active");
            guard.ShouldContain("SerialNumber");
            guard.ShouldContain("dedupe-terminal-serials"); // actionable remediation is named

            IndexOfUniqueIndex(ops, "IX_Terminals_SerialNumber_Active")
                .ShouldBeGreaterThan(0, "the guard must run BEFORE the unique index is created");
        }

        [Fact]
        public void AddParent_guards_duplicate_code_before_creating_the_unique_index()
        {
            var ops = UpFor(new AddTerminalParentTerminalId());

            var guard = FirstGuardSql(ops);
            guard.ShouldContain("RAISE_APPLICATION_ERROR");
            guard.ShouldContain("IX_Terminals_ExternalTerminalId_Active");
            guard.ShouldContain("ExternalTerminalId");
            guard.ShouldContain("PreflightAudit"); // actionable remediation is named

            IndexOfUniqueIndex(ops, "IX_Terminals_ExternalTerminalId_Active")
                .ShouldBeGreaterThan(0, "the guard must run BEFORE the unique index is created");
        }
    }
}
