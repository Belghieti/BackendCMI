// ---------------------------------------------------------------------------------------------
//  S2.2 - 20260822090000_AddTerminalParentTerminalId
//
//  There is NO database in this environment and the migration must never be run from here, so what
//  can be tested is the migration's OPERATIONS: the statements it would emit, per dialect. That is
//  enough to catch the three mistakes that actually matter and that a review reads past:
//
//    1. A BACKFILL. Every existing row is already Standalone by definition, so an UPDATE here would
//       mean the model was misread. Asserted for both dialects, over structured operations AND over
//       raw SQL, because a backfill can hide in either.
//    2. A DIALECT THAT SILENTLY DOES LESS. QA runs Oracle, and PostgreSQL's partial unique indexes
//       do not port. The two branches must install the SAME FOUR guarantees by different means, and
//       neither may quietly emit a WHERE clause Oracle cannot parse or drop the uniqueness.
//    3. AN IRREVERSIBLE Up. Down must undo every object Up creates, by the same names.
//
//  Operations are read through Migration.ActiveProvider, which is a settable property - that is how
//  a single migration file gets exercised for both dialects without a connection to either.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
// This branch is the ORACLE line: its migration classes live in Migrations.Oracle, not in the
// un-suffixed namespace dev uses. Without this the test project does not compile here at all.
using CMIBills.POSAuthentication.Migrations.Oracle;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalParentTerminalIdMigrationTests
    {
        private const string Npgsql = "Npgsql.EntityFrameworkCore.PostgreSQL";
        private const string Oracle = "Oracle.EntityFrameworkCore";

        private const string ExternalTerminalIdIndex = "IX_Terminals_ExternalTerminalId_Active";
        private const string ParentPdvIndex = "IX_Terminals_ParentTerminalId_PdvId_Active";
        private const string RoleCheck = "CK_Terminals_ParentTerminalId_PdvId_Role";
        private const string ParentFk = "FK_Terminals_ParentTerminalId_Terminals_Id";

        /// <summary>Anything that could rewrite a row. A migration that touches data is not additive.</summary>
        private static readonly Regex DataModifyingSql =
            new(@"\b(UPDATE|INSERT|DELETE|MERGE)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // ================================================================== 1. there is no backfill

        /// <summary>
        /// THE ONE THAT MATTERS. Neither dialect rewrites a single row - no UpdateData, no DeleteData,
        /// no InsertData, and no raw SQL that could stand in for one. Every existing terminal has a
        /// non-null PdvId and a null parent and is therefore ALREADY Standalone, so there is nothing
        /// to repair; an UPDATE would mean somebody decided otherwise without saying so.
        /// </summary>
        [Theory]
        [InlineData(Npgsql)]
        [InlineData(Oracle)]
        public void Migration_ContainsNoBackfill_InEitherDialect(string provider)
        {
            var operations = Up(provider);

            operations.OfType<UpdateDataOperation>().ShouldBeEmpty();
            operations.OfType<InsertDataOperation>().ShouldBeEmpty();
            operations.OfType<DeleteDataOperation>().ShouldBeEmpty();

            foreach (var sql in operations.OfType<SqlOperation>().Select(o => o.Sql))
            {
                DataModifyingSql.IsMatch(sql).ShouldBeFalse(
                    $"raw SQL in the {provider} branch modifies data: {sql}");
            }
        }

        /// <summary>
        /// Nor does the new column carry a default. A default value would be a backfill by another
        /// name: it would write something into every existing row.
        /// </summary>
        [Theory]
        [InlineData(Npgsql)]
        [InlineData(Oracle)]
        public void Migration_AddsParentTerminalIdAsNullableWithNoDefault(string provider)
        {
            var addColumn = Up(provider).OfType<AddColumnOperation>().ShouldHaveSingleItem();

            addColumn.Name.ShouldBe("ParentTerminalId");
            addColumn.Table.ShouldBe("Terminals");
            addColumn.ClrType.ShouldBe(typeof(Guid));
            addColumn.IsNullable.ShouldBeTrue();
            addColumn.DefaultValue.ShouldBeNull();
            addColumn.DefaultValueSql.ShouldBeNull();
        }

        // ============================================================= 2. both dialects, same effect

        /// <summary>
        /// The four guarantees, stated once and checked against both branches: the parent column, a
        /// nullable PdvId, the role CHECK, and two unique indexes that ignore soft-deleted rows.
        /// The MEANS differ per dialect and are pinned in the two tests below; the ENDS must not.
        /// </summary>
        [Theory]
        [InlineData(Npgsql)]
        [InlineData(Oracle)]
        public void Migration_InstallsTheSameFourGuarantees_InEitherDialect(string provider)
        {
            var operations = Up(provider);

            // the parent column
            operations.OfType<AddColumnOperation>().ShouldHaveSingleItem().Name.ShouldBe("ParentTerminalId");

            // the self-referencing FK, with no cascade - detaching a hosted terminal is an
            // application operation, and NoAction is also the only action both dialects render alike
            var fk = operations.OfType<AddForeignKeyOperation>().ShouldHaveSingleItem();
            fk.Name.ShouldBe(ParentFk);
            fk.Table.ShouldBe("Terminals");
            fk.PrincipalTable.ShouldBe("Terminals");
            fk.Columns.ShouldBe(new[] { "ParentTerminalId" });
            fk.PrincipalColumns.ShouldBe(new[] { "Id" });
            fk.OnDelete.ShouldBe(ReferentialAction.NoAction);

            // the role CHECK - identical text in both dialects, quoted identifiers and all
            var check = operations.OfType<AddCheckConstraintOperation>().ShouldHaveSingleItem();
            check.Name.ShouldBe(RoleCheck);
            check.Table.ShouldBe("Terminals");
            Normalize(check.Sql).ShouldBe(Normalize(
                "(\"PdvId\" IS NOT NULL AND \"ParentTerminalId\" IS NULL) " +
                "OR (\"PdvId\" IS NULL AND \"ParentTerminalId\" IS NULL) " +
                "OR (\"PdvId\" IS NOT NULL AND \"ParentTerminalId\" IS NOT NULL)"));

            // and both unique indexes, by name, however they are spelled
            var text = AllSql(operations);
            text.ShouldContain(ExternalTerminalIdIndex);
            text.ShouldContain(ParentPdvIndex);
        }

        /// <summary>
        /// Oracle: no partial index exists, so the same semantics are reached with FUNCTION-BASED
        /// unique indexes whose key expressions collapse to NULL for every excluded row - Oracle does
        /// not index an all-NULL key. Two things are asserted that a translation typically gets
        /// wrong: no WHERE clause survives, and the composite index nulls BOTH key expressions
        /// together, because a partially-NULL key is still indexed.
        /// </summary>
        [Fact]
        public void Migration_Oracle_UsesFunctionBasedUniqueIndexesAndNoWhereClause()
        {
            var operations = Up(Oracle);

            // AlterColumn is not used: MODIFY ... NULL is Oracle's canonical widening.
            operations.OfType<AlterColumnOperation>().ShouldBeEmpty();
            operations.OfType<CreateIndexOperation>().ShouldBeEmpty();

            var statements = operations.OfType<SqlOperation>().Select(o => o.Sql).ToList();
            statements.Count.ShouldBe(4); // pre-flight guard + MODIFY PdvId + 2 function-based indexes

            // The pre-flight guard runs FIRST and names the duplicate-code fault (added 2026-09-18:
            // turns a mute ORA-01452 crash-loop into a named, actionable error). It is not DDL, so the
            // schema assertions below are made over 'ddl' (the statements that are not the guard).
            statements[0].ShouldContain("RAISE_APPLICATION_ERROR");
            statements[0].ShouldContain("cannot create unique index");
            var ddl = statements.Where(s => !s.Contains("RAISE_APPLICATION_ERROR", StringComparison.Ordinal)).ToList();
            ddl.Count.ShouldBe(3);

            ddl.ShouldContain(s => s.Contains("MODIFY (\"PdvId\" NULL)", StringComparison.Ordinal));

            var byCode = ddl.Single(s => s.Contains(ExternalTerminalIdIndex, StringComparison.Ordinal));
            byCode.ShouldStartWith("CREATE UNIQUE INDEX ");
            byCode.ShouldContain("CASE WHEN \"IsDeleted\" = 0 THEN \"ExternalTerminalId\" END");

            var byParent = ddl.Single(s => s.Contains(ParentPdvIndex, StringComparison.Ordinal));
            byParent.ShouldStartWith("CREATE UNIQUE INDEX ");
            Occurrences(byParent, "CASE WHEN \"IsDeleted\" = 0 AND \"ParentTerminalId\" IS NOT NULL")
                .ShouldBe(2, "both key expressions must go NULL together, or the row is still indexed");
            byParent.ShouldContain("THEN \"ParentTerminalId\" END");
            byParent.ShouldContain("THEN \"PdvId\" END");

            // A WHERE clause is the single most likely thing to survive a copy from the PostgreSQL
            // branch into the DDL, and Oracle answers it with ORA-00933 at deploy time rather than at
            // review time. The guard legitimately uses WHERE in a SELECT, so this checks 'ddl' only.
            foreach (var statement in ddl)
            {
                statement.ShouldNotContain(" WHERE ", Case.Insensitive);
                statement.ShouldNotContain("false", Case.Insensitive);
            }
        }

        // ==================================================================== 3. Up is reversible

        /// <summary>
        /// Down removes every object Up creates, by the same names, and narrows PdvId back. It is
        /// allowed to fail at run time once a Host exists - that is the point, a Host row has no
        /// merchant to restore - but it must not simply forget one of the objects.
        /// </summary>
        [Theory]
        [InlineData(Npgsql)]
        [InlineData(Oracle)]
        public void Migration_Down_RemovesEveryObjectUpCreates(string provider)
        {
            var down = Down(provider);
            var text = AllSql(down);

            down.OfType<DropColumnOperation>().ShouldHaveSingleItem().Name.ShouldBe("ParentTerminalId");
            down.OfType<DropForeignKeyOperation>().ShouldHaveSingleItem().Name.ShouldBe(ParentFk);
            down.OfType<DropCheckConstraintOperation>().ShouldHaveSingleItem().Name.ShouldBe(RoleCheck);

            text.ShouldContain(ExternalTerminalIdIndex);
            text.ShouldContain(ParentPdvIndex);

            // and PdvId goes back to NOT NULL, however the dialect spells it
            (down.OfType<AlterColumnOperation>().Any(o => o.Name == "PdvId" && !o.IsNullable)
             || text.Contains("NOT NULL", StringComparison.Ordinal)).ShouldBeTrue();

            down.OfType<UpdateDataOperation>().ShouldBeEmpty();
        }

        // --------------------------------------------------------------------------------- helpers

        private static IReadOnlyList<MigrationOperation> Up(string provider)
            => new AddTerminalParentTerminalId { ActiveProvider = provider }.UpOperations;

        private static IReadOnlyList<MigrationOperation> Down(string provider)
            => new AddTerminalParentTerminalId { ActiveProvider = provider }.DownOperations;

        private static string AllSql(IEnumerable<MigrationOperation> operations)
            => string.Join("\n", operations.Select(DescribeOperation));

        private static string DescribeOperation(MigrationOperation operation)
            => operation switch
            {
                SqlOperation sql => sql.Sql,
                CreateIndexOperation index => $"CREATE INDEX {index.Name}",
                DropIndexOperation index => $"DROP INDEX {index.Name}",
                _ => operation.GetType().Name
            };

        private static string Normalize(string sql)
            => Regex.Replace(sql, @"\s+", " ").Trim();

        private static int Occurrences(string haystack, string needle)
        {
            var count = 0;
            var index = haystack.IndexOf(needle, StringComparison.Ordinal);

            while (index >= 0)
            {
                count++;
                index = haystack.IndexOf(needle, index + needle.Length, StringComparison.Ordinal);
            }

            return count;
        }
    
        // REMOVED ON THE ORACLE LINE: Migration_Postgres_UsesPartialUniqueIndexesAndWidensPdvIdInPlace
        // and Migration_Throws_ForAProviderItWasNotWrittenFor.
        //
        // Both assert the DUAL-DIALECT contract of the migration as it is written on `dev`: a
        // PostgreSQL branch, and a guard that throws for any provider it was not written for. The
        // migration on this branch is the Oracle branch - it has no provider switch at all, by
        // design - so those two tests assert behaviour that deliberately does not exist here and
        // cannot be made to pass without putting a PostgreSQL branch into the Oracle chain.
        //
        // The remaining five tests in this file exercise the Oracle DDL itself and do apply.
    }
}
