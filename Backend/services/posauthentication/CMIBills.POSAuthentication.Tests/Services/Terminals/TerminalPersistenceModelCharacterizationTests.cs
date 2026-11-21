// ---------------------------------------------------------------------------------------------
//  CHARACTERIZATION TESTS - S0.3 Terminal CRUD / persistence model and the IsSoftPos drift gate
//
//  These tests describe the schema and migration facts that EXIST TODAY on branch
//  feature/multimerchant-tpe. They are expected to be GREEN. A failure means either a real
//  regression, or a deliberate change that must be reviewed together with the test.
//
//  Why these live here: the uniqueness guards in TerminalsAppService (B07/B09/B11/B14/B15) are the
//  ONLY thing standing between the API and duplicate ExternalTerminalId / SerialNumber values.
//  These tests pin the fact that nothing in the schema backs them up, which is what makes the
//  soft-delete hole and the SingleOrDefault blow-up reachable at all.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using CMIBills.POSAuthentication.Data;
// This branch is the ORACLE line: its migration classes live in Migrations.Oracle, not in the
// un-suffixed namespace dev uses. Without this the test project does not compile here at all.
using CMIBills.POSAuthentication.Migrations.Oracle;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalPersistenceModelCharacterizationTests
    {
        // ================================================ B14 nothing in the schema enforces uniqueness

        /// <summary>
        /// B14 - SURPRISE: the Terminals table declares NO index at all, and in particular no unique
        /// index on ExternalTerminalId or SerialNumber. Every uniqueness rule in S0.3 is application
        /// level only, which is what lets a soft-deleted row be shadowed (B14) and duplicates race in.
        /// </summary>
        [Fact]
        public void Characterization_TerminalsTable_DeclaresNoIndexAndThereforeNoUniquenessConstraint()
        {
            var entityType = BuildModel().FindEntityType(typeof(Terminal));

            entityType.ShouldNotBeNull();
            entityType!.GetTableName().ShouldBe("Terminals");

            var indexes = entityType.GetIndexes().ToList();
            indexes.ShouldBeEmpty();

            entityType.GetIndexes().ShouldNotContain(i =>
                i.Properties.Any(p => p.Name == nameof(Terminal.ExternalTerminalId)));
            entityType.GetIndexes().ShouldNotContain(i =>
                i.Properties.Any(p => p.Name == nameof(Terminal.SerialNumber)));
        }

        /// <summary>
        /// B14 - Terminal is a FullAuditedAggregateRoot, so DeleteAsync is a SOFT delete: the row is
        /// retained with IsDeleted = true and hidden by ABP's ISoftDelete global query filter, which
        /// is exactly why the create-time uniqueness guards cannot see it.
        /// </summary>
        [Fact]
        public void Characterization_Terminal_IsSoftDeleted_AndTheModelCarriesAQueryFilter()
        {
            typeof(ISoftDelete).IsAssignableFrom(typeof(Terminal)).ShouldBeTrue();
            typeof(IAggregateRoot<Guid>).IsAssignableFrom(typeof(Terminal)).ShouldBeTrue();
            typeof(IHasCreationTime).IsAssignableFrom(typeof(Terminal)).ShouldBeTrue();

            var entityType = BuildModel().FindEntityType(typeof(Terminal))!;
            entityType.GetQueryFilter().ShouldNotBeNull();
        }

        /// <summary>B21/B32 - the persisted row carries the four booleans the DTO never exposes.</summary>
        [Fact]
        public void Characterization_TerminalsTable_PersistsIsSoftPosAndTheThreeModeFlags_AllDefaultingToFalse()
        {
            var entityType = BuildModel().FindEntityType(typeof(Terminal))!;

            foreach (var name in new[]
                     {
                         nameof(Terminal.IsSoftPos),
                         nameof(Terminal.PushModeActive),
                         nameof(Terminal.ExtractiveModeActive),
                         nameof(Terminal.DeclarativeModeActive)
                     })
            {
                var property = entityType.FindProperty(name);
                property.ShouldNotBeNull($"{name} must be mapped");
                property!.ClrType.ShouldBe(typeof(bool));
                property.IsNullable.ShouldBeFalse();
                property.GetDefaultValue().ShouldBe(false);
            }
        }

        // ============================================================= B40 no backfill for IsSoftPos

        /// <summary>
        /// B40 - SURPRISE and the second drift mechanism: the migration that introduced IsSoftPos is a
        /// bare AddColumn with defaultValue false and NO backfill statement. Every terminal created
        /// before that migration is IsSoftPos = false regardless of its TerminalTypeId.
        /// </summary>
        [Fact]
        public void Characterization_AddTerminalIsSoftPosMigration_AddsTheColumnWithDefaultFalse_AndBackfillsNothing()
        {
            var operations = new AddTerminalIsSoftPos().UpOperations;

            operations.Count.ShouldBe(1);

            var addColumn = operations.Single().ShouldBeOfType<AddColumnOperation>();
            addColumn.Name.ShouldBe("IsSoftPos");
            addColumn.Table.ShouldBe("Terminals");
            addColumn.ClrType.ShouldBe(typeof(bool));
            addColumn.IsNullable.ShouldBeFalse();
            addColumn.DefaultValue.ShouldBe(false);

            // No UPDATE and no raw SQL => nothing repaired the rows that already existed.
            operations.OfType<UpdateDataOperation>().ShouldBeEmpty();
            operations.OfType<SqlOperation>().ShouldBeEmpty();
        }

        // ==================================================================== B40 where the gate went
        //
        // A previous revision carried a "drift gate" here that opened a PostgreSQL connection and
        // cross-tabbed TerminalTypeId against IsSoftPos - but only when CMIBILLS_S03_POSTGRES_CONNSTRING
        // was set, and it returned green when it was not. Nothing sets it, so the gate never fired.
        // It has been split into the two things it was conflating:
        //
        //   * The CODE half - "IsSoftPos is derived from TerminalTypeCode alone, so the two fields CAN
        //     disagree" - is now TerminalIsSoftPosDriftGateTests in this folder. It drives the real
        //     TerminalsAppService.CreateWithActorAsync in memory, always runs, and needs no database.
        //
        //   * The DATA half - "have live rows ALREADY drifted?" - is a question about data, not code,
        //     and lives as runnable SQL for both dialects (dev PostgreSQL / QA Oracle) plus operating
        //     instructions in Services/Terminals/DriftQueries/.

        // --------------------------------------------------------------------------------- helpers

        private static Microsoft.EntityFrameworkCore.Metadata.IModel BuildModel()
            => new POSAuthenticationDbContext(
                new DbContextOptionsBuilder<POSAuthenticationDbContext>()
                    .UseSqlite("Data Source=:memory:")
                    .Options).Model;
    }
}
