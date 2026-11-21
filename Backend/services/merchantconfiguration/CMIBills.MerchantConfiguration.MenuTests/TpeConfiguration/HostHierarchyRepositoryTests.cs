// ---------------------------------------------------------------------------------------------------
// MULTI-MERCHANT — S5.1 / S5.2, at the database boundary.
//
// The two new reads over the shared "Terminals" table are the only part of Epic 5 that produces SQL, so
// they are exercised against a real (SQLite in-memory) database rather than a fake: a LINQ expression
// that cannot translate fails here and nowhere else. The third test is the one that matters most - a
// Host has a NULL PdvId (ADR-004), and reading that column into a non-nullable Guid throws on exactly
// the row the composed configuration is built from.
//
// "Terminals" is owned by POSAuthentication and excluded from MerchantConfiguration's migrations, so it
// is created here by hand to match the read-only TerminalHierarchyRef map - now including the nullable
// PdvId and the nullable ParentTerminalId that S2.2 installed.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.Data.Terminals;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class HostHierarchyRepositoryTests : IDisposable
    {
        private static readonly Guid HostId = Guid.Parse("5d1f0000-0000-0000-0000-000000000001");
        private static readonly Guid MerchantAId = Guid.Parse("5d1f000a-000a-000a-000a-00000000000a");
        private static readonly Guid MerchantBId = Guid.Parse("5d1f000b-000b-000b-000b-00000000000b");
        private static readonly Guid DetachedId = Guid.Parse("5d1f000d-000d-000d-000d-00000000000d");
        private static readonly Guid RemovedId = Guid.Parse("5d1f000e-000e-000e-000e-00000000000e");
        private static readonly Guid StandaloneId = Guid.Parse("5d1f5555-5555-5555-5555-555555555555");

        private static readonly Guid PdvActorId = Guid.Parse("5d1faaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid OperatorActorId = Guid.Parse("5d1fbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        private readonly SqliteConnection _connection;
        private readonly MerchantConfigurationDbContext _context;
        private readonly EfCoreTerminalActorHierarchyRepository _repository;

        public HostHierarchyRepositoryTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            _context = new MerchantConfigurationDbContext(
                new DbContextOptionsBuilder<MerchantConfigurationDbContext>()
                    .UseSqlite(_connection)
                    .Options);

            using (var create = _connection.CreateCommand())
            {
                create.CommandText =
                    "CREATE TABLE \"Terminals\" (" +
                    "\"Id\" TEXT NOT NULL, \"ActorId\" TEXT NOT NULL, \"PdvId\" TEXT NULL, " +
                    "\"ParentActorId\" TEXT NOT NULL, \"ParentTerminalId\" TEXT NULL, " +
                    "\"IsDeleted\" INTEGER NOT NULL)";
                create.ExecuteNonQuery();
            }

            var guidMapping = _context.Database
                .GetService<IRelationalTypeMappingSource>()
                .FindMapping(typeof(Guid))!;

            // The box: no merchant, no host.
            Insert(guidMapping, HostId, pdvId: null, parentTerminalId: null, isDeleted: false);
            // Two merchants on it, and one that used to be on it.
            Insert(guidMapping, MerchantAId, PdvActorId, HostId, isDeleted: false);
            Insert(guidMapping, MerchantBId, PdvActorId, HostId, isDeleted: false);
            Insert(guidMapping, RemovedId, PdvActorId, HostId, isDeleted: true);
            Insert(guidMapping, DetachedId, PdvActorId, parentTerminalId: null, isDeleted: false);
            // An ordinary terminal that has nothing to do with the box.
            Insert(guidMapping, StandaloneId, PdvActorId, parentTerminalId: null, isDeleted: false);

            var provider = Substitute.For<IDbContextProvider<MerchantConfigurationDbContext>>();
            provider.GetDbContextAsync().Returns(_ => Task.FromResult(_context));
            _repository = new EfCoreTerminalActorHierarchyRepository(provider);
        }

        [Fact]
        public async Task GetHierarchy_ForAHostWithNoMerchant_ReturnsANullPdv_AndDoesNotThrow()
        {
            // ADR-004. Before S2.2 this column was NOT NULL and the projection read it into a Guid;
            // a box would have thrown an InvalidCastException on the row the composed configuration is
            // assembled from. This is the assertion that the widening happened on BOTH sides.
            var hierarchy = await _repository.GetHierarchyAsync(HostId);

            hierarchy.TerminalActorId.ShouldBe(HostId);
            hierarchy.PdvActorId.ShouldBeNull();
        }

        [Fact]
        public async Task GetHierarchy_ForAMerchantOnTheBox_StillResolvesItsOwnChain()
        {
            var hierarchy = await _repository.GetHierarchyAsync(MerchantAId);

            hierarchy.TerminalActorId.ShouldBe(MerchantAId);
            hierarchy.PdvActorId.ShouldBe(PdvActorId);
            hierarchy.OperatorActorId.ShouldBe(OperatorActorId);
        }

        [Fact]
        public async Task GetHostedTerminalIds_ReturnsTheLiveMerchantsOnThatBoxOnly()
        {
            var hosted = await _repository.GetHostedTerminalIdsAsync(HostId);

            hosted.ShouldBe(new[] { MerchantAId, MerchantBId }, ignoreOrder: true);

            // A deleted merchant is off the box, a detached one was never re-attached, and a standalone
            // terminal was never on it.
            hosted.ShouldNotContain(RemovedId);
            hosted.ShouldNotContain(DetachedId);
            hosted.ShouldNotContain(StandaloneId);
            hosted.ShouldNotContain(HostId);
        }

        /// <summary>
        /// The ordering guarantee, with teeth.
        ///
        /// <para>
        /// The sibling tests here all use <c>ignoreOrder</c> or compare two consecutive reads, and the
        /// seeded merchants happen to be inserted in the same sequence their ids sort in — so deleting
        /// the production <c>OrderBy(t =&gt; t.Id)</c> left the entire suite green while PostgreSQL and
        /// Oracle would have started returning physical order, i.e. a differently-ordered array per
        /// request for the same box. This test seeds a merchant whose id sorts FIRST but is inserted
        /// LAST, so insertion order and id order disagree, and then asserts the exact sequence.
        /// Remove the OrderBy and this goes red.
        /// </para>
        /// </summary>
        [Fact]
        public async Task GetHostedTerminalIds_AreOrderedByTerminalId_NotByInsertionOrder()
        {
            var guidMapping = _context.Database
                .GetService<IRelationalTypeMappingSource>()
                .FindMapping(typeof(Guid))!;

            // Sorts before MerchantA (…000a) and MerchantB (…000b), but goes into the table after both.
            var sortsFirstInsertedLast = Guid.Parse("5d1f0009-0009-0009-0009-000000000009");
            Insert(guidMapping, sortsFirstInsertedLast, PdvActorId, HostId, isDeleted: false);

            var hosted = await _repository.GetHostedTerminalIdsAsync(HostId);

            hosted.ShouldBe(new[] { sortsFirstInsertedLast, MerchantAId, MerchantBId });
        }

        [Fact]
        public async Task GetHostedTerminalIds_IsStableAcrossCalls()
        {
            var first = await _repository.GetHostedTerminalIdsAsync(HostId);
            var second = await _repository.GetHostedTerminalIdsAsync(HostId);

            second.ShouldBe(first);
        }

        [Fact]
        public async Task GetHostedTerminalIds_ForATerminalThatIsNotABox_IsEmpty()
        {
            (await _repository.GetHostedTerminalIdsAsync(StandaloneId)).ShouldBeEmpty();
            (await _repository.GetHostedTerminalIdsAsync(Guid.NewGuid())).ShouldBeEmpty();
        }

        [Fact]
        public async Task GetHostTerminalIdsFor_ReturnsTheBoxOnce_ForAllTheMerchantsOnIt()
        {
            var hosts = await _repository.GetHostTerminalIdsForAsync(
                new[] { MerchantAId, MerchantBId, StandaloneId });

            // Distinct: two merchants on one box must not evict it twice (S5.2).
            hosts.ShouldBe(new[] { HostId });
        }

        [Fact]
        public async Task GetHostTerminalIdsFor_AStandaloneFleetProducesNothingToFanUpTo()
        {
            var hosts = await _repository.GetHostTerminalIdsForAsync(new[] { StandaloneId, DetachedId });

            hosts.ShouldBeEmpty();
        }

        [Fact]
        public async Task GetHostTerminalIdsFor_ADeletedMerchantDoesNotDragItsBoxIntoTheEviction()
        {
            var hosts = await _repository.GetHostTerminalIdsForAsync(new[] { RemovedId });

            // Nothing reads a deleted merchant's row any more, so evicting its box on its behalf would
            // be an eviction for nobody.
            hosts.ShouldBeEmpty();
        }

        [Fact]
        public async Task GetHostTerminalIdsFor_AnEmptyOrNullInputIsAnImmediateNoOp()
        {
            (await _repository.GetHostTerminalIdsForAsync(Array.Empty<Guid>())).ShouldBeEmpty();
            (await _repository.GetHostTerminalIdsForAsync(null!)).ShouldBeEmpty();
        }

        // =============================================================================================
        // E8/S8.3 — the authorization resolver's downward probe, over the same real table.
        //
        // TerminalCallerRule.WithinChainOrHosted is only as good as what IActorAccessResolver answers, and
        // the filter tests drive that through a substitute. These two prove the production resolver
        // actually reaches the database and applies the same live/deleted rule the repository does — i.e.
        // that the widening is wired to something, and that it stops where the data says it stops.
        // =============================================================================================

        [Fact]
        public async Task ResolverHostedTerminalIds_ForABox_AreTheLiveMerchantsOnIt()
        {
            var hosted = await CreateResolver().ResolveHostedTerminalIdsAsync(HostId);

            hosted.ShouldBe(new[] { MerchantAId, MerchantBId }, ignoreOrder: true);
            hosted.ShouldNotContain(RemovedId);
            hosted.ShouldNotContain(DetachedId);
        }

        [Fact]
        public async Task ResolverHostedTerminalIds_ForAnythingThatIsNotABox_IsEmpty()
        {
            var resolver = CreateResolver();

            (await resolver.ResolveHostedTerminalIdsAsync(StandaloneId)).ShouldBeEmpty();
            (await resolver.ResolveHostedTerminalIdsAsync(MerchantAId)).ShouldBeEmpty();
            (await resolver.ResolveHostedTerminalIdsAsync(Guid.Empty)).ShouldBeEmpty();
        }

        /// <summary>
        /// The real resolver over the real hierarchy repository; the other six repositories are only ever
        /// touched by the ancestry / entity paths, which this probe does not take.
        /// </summary>
        private CMIBills.MerchantConfiguration.Services.Authorization.ActorAccessResolver CreateResolver() => new(
            _repository,
            Substitute.For<CMIBills.MerchantConfiguration.PointsOfServices.IPointsOfServiceRepository>(),
            Substitute.For<CMIBills.MerchantConfiguration.Operators.IOperatorRepository>(),
            Substitute.For<CMIBills.MerchantConfiguration.Billers.IBillerRepository>(),
            Substitute.For<CMIBills.MerchantConfiguration.Bills.IBillRepository>(),
            Substitute.For<CMIBills.MerchantConfiguration.ActorMenuLines.IActorMenuLineRepository>(),
            Substitute.For<CMIBills.MerchantConfiguration.UserActorAssignments.IUserActorAssignmentRepository>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<
                CMIBills.MerchantConfiguration.Services.Authorization.ActorAccessResolver>.Instance);

        private void Insert(
            RelationalTypeMapping guidMapping,
            Guid id,
            Guid? pdvId,
            Guid? parentTerminalId,
            bool isDeleted)
        {
            using var command = _connection.CreateCommand();
            command.CommandText =
                "INSERT INTO \"Terminals\" (\"Id\",\"ActorId\",\"PdvId\",\"ParentActorId\",\"ParentTerminalId\",\"IsDeleted\") VALUES (" +
                guidMapping.GenerateSqlLiteral(id) + "," +
                guidMapping.GenerateSqlLiteral(id) + "," +   // Terminals.Id == Terminals.ActorId
                (pdvId == null ? "NULL" : guidMapping.GenerateSqlLiteral(pdvId.Value)) + "," +
                guidMapping.GenerateSqlLiteral(OperatorActorId) + "," +
                (parentTerminalId == null ? "NULL" : guidMapping.GenerateSqlLiteral(parentTerminalId.Value)) + "," +
                (isDeleted ? "1" : "0") + ")";
            command.ExecuteNonQuery();
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }
    }
}
