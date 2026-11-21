// ---------------------------------------------------------------------------------------------------
// MULTI-MERCHANT — S5.2, deployment-order safety of the cache-invalidation fan-up.
//
// The fan-up is the only part of invalidation that reads Terminals.ParentTerminalId, a column that
// POSAuthentication's S2.2 migration installs. Against the Epic-0 schema the query does not degrade —
// it hard fails — so before the fix a MerchantConfiguration deployed ahead of POSAuthentication threw
// on every config change. These tests are run against a REAL (SQLite in-memory) database in BOTH schema
// flavours, because that coupling only exists at the SQL boundary and a fake hierarchy repository would
// have to be told to throw, i.e. would assert the test author's belief rather than the database's.
//
// The pairing matters as much as either half:
//   * pre-migration  -> the query really throws, and invalidation completes anyway;
//   * post-migration -> the fan-up still finds and evicts the box, so the swallow did not neuter it.
//
// The last two tests hold the OTHER half of the finding: the swallow is scoped to the fan-up. The
// direct evictions and the actor fan-out still propagate, because a Redis outage is a real failure the
// caller has to see, not a best-effort step with a TTL behind it.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Terminals;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Volo.Abp.Caching;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class HostFanUpFailSoftTests
    {
        private static readonly Guid HostId = Guid.Parse("5e1f0000-0000-0000-0000-000000000001");
        private static readonly Guid MerchantAId = Guid.Parse("5e1f000a-000a-000a-000a-00000000000a");
        private static readonly Guid StandaloneId = Guid.Parse("5e1f5555-5555-5555-5555-555555555555");

        private static readonly Guid PdvActorId = Guid.Parse("5e1faaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid OperatorActorId = Guid.Parse("5e1fbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        private static string CacheKey(Guid terminalId) => $"{nameof(TerminalConfigurationView)}:{terminalId}";

        // =========================================================================================
        // The pre-migration database: the coupling the fix removes.
        // =========================================================================================

        [Fact]
        public async Task OnAPreS22Database_TheFanUpQueryReallyDoesHardFail()
        {
            // The premise of the other tests, measured rather than assumed: if this ever stops throwing,
            // the fail-soft tests below would be passing for the wrong reason.
            using var db = TerminalsDatabase.WithoutParentTerminalIdColumn();

            var boom = await Should.ThrowAsync<Exception>(
                () => db.Repository.GetHostTerminalIdsForAsync(new[] { MerchantAId }));

            var root = boom.GetBaseException();
            root.ShouldBeOfType<SqliteException>();
            root.Message.ShouldContain("no such column");
            root.Message.ShouldContain(nameof(TerminalHierarchyRef.ParentTerminalId));

            // The two reads invalidation depends on are unaffected by the missing column, which is why
            // the fan-up is the only step that needs to tolerate this schema.
            (await db.Repository.GetTerminalIdsByActorAsync(PdvActorId))
                .ShouldBe(new[] { MerchantAId, StandaloneId }, ignoreOrder: true);
            (await db.Repository.GetHierarchyAsync(MerchantAId)).PdvActorId.ShouldBe(PdvActorId);
        }

        [Fact]
        public async Task OnAPreS22Database_InvalidateTerminal_StillEvictsTheTerminal_AndDoesNotThrow()
        {
            using var db = TerminalsDatabase.WithoutParentTerminalIdColumn();
            var harness = new InvalidatorHarness(db.Repository);
            harness.SeedCachedRow(MerchantAId);

            await Should.NotThrowAsync(() => harness.Invalidator.InvalidateTerminalAsync(MerchantAId));

            // The primary job happened: the terminal's own entry is gone, and exactly one key was
            // touched — the swallowed fan-up did not take the real eviction down with it.
            harness.Cache.RemovedKeys.ShouldBe(new[] { CacheKey(MerchantAId) });
            harness.Cache.Contains(CacheKey(MerchantAId)).ShouldBeFalse();

            // The caller is told it fanned up to nothing, rather than being told a lie or nothing at all.
            harness.SingleEntry(LogLevel.Information).State["HostCount"].ShouldBe(0);
        }

        [Fact]
        public async Task OnAPreS22Database_TheSwallowedFanUp_LogsAWarningThatNamesTheCause()
        {
            using var db = TerminalsDatabase.WithoutParentTerminalIdColumn();
            var harness = new InvalidatorHarness(db.Repository);

            await harness.Invalidator.InvalidateTerminalAsync(MerchantAId);

            var warning = harness.SingleEntry(LogLevel.Warning);

            // A swallowed exception that is not diagnosable is just a hidden failure.
            warning.Exception.ShouldNotBeNull().GetBaseException().ShouldBeOfType<SqliteException>();
            warning.Message.ShouldContain(nameof(TerminalHierarchyRef.ParentTerminalId));
            warning.Message.ShouldContain("30-minute");

            // Structured context: how many terminals lost their fan-up, and which ones.
            warning.State["Count"].ShouldBe(1);
            warning.State["TerminalIds"].ShouldBe(MerchantAId.ToString());
        }

        [Fact]
        public async Task OnAPreS22Database_InvalidateByActor_StillEvictsEveryTerminalAndTheMenuCache()
        {
            using var db = TerminalsDatabase.WithoutParentTerminalIdColumn();
            var harness = new InvalidatorHarness(db.Repository);
            harness.SeedCachedRow(MerchantAId);
            harness.SeedCachedRow(StandaloneId);

            await Should.NotThrowAsync(() => harness.Invalidator.InvalidateByActorAsync(PdvActorId));

            harness.Cache.RemovedKeys.ShouldBe(
                new[] { CacheKey(MerchantAId), CacheKey(StandaloneId) },
                ignoreOrder: true);
            harness.Cache.Keys.ShouldBeEmpty();

            await harness.VisibilityResolver.Received(1).InvalidateAsync(PdvActorId);

            // Both terminals were in one batched fan-up, so one warning — not one per terminal.
            harness.Entries(LogLevel.Warning).Count.ShouldBe(1);
            harness.SingleEntry(LogLevel.Warning).State["Count"].ShouldBe(2);
        }

        [Fact]
        public async Task TheSwallowedWarning_CapsTheTerminalIdListInsteadOfDumpingAWholeFleet()
        {
            var fleet = Enumerable.Range(1, 25)
                .Select(i => Guid.Parse($"5e1f0000-0000-0000-0000-{i:D12}"))
                .ToList();

            var hierarchy = Substitute.For<ITerminalActorHierarchyRepository>();
            hierarchy.GetTerminalIdsByActorAsync(OperatorActorId, Arg.Any<CancellationToken>())
                .Returns(fleet);
            hierarchy.GetHostTerminalIdsForAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
                .Returns<List<Guid>>(_ => throw new InvalidOperationException("42703: column does not exist"));

            var harness = new InvalidatorHarness(hierarchy);

            await harness.Invalidator.InvalidateByActorAsync(OperatorActorId);

            var warning = harness.SingleEntry(LogLevel.Warning);
            warning.State["Count"].ShouldBe(25);

            var listed = (string)warning.State["TerminalIds"]!;
            listed.ShouldBe(string.Join(", ", fleet.Take(10)) + ", +15 more");
            listed.Split(',').Length.ShouldBe(11);
        }

        // =========================================================================================
        // The post-migration database: the fan-up still does its job.
        // =========================================================================================

        [Fact]
        public async Task OnAMigratedDatabase_TheFanUpStillResolvesAndEvictsTheBox()
        {
            using var db = TerminalsDatabase.WithParentTerminalIdColumn();

            // Same query, same repository, column present: real host ids come back.
            (await db.Repository.GetHostTerminalIdsForAsync(new[] { MerchantAId })).ShouldBe(new[] { HostId });

            var harness = new InvalidatorHarness(db.Repository);
            harness.SeedCachedRow(MerchantAId);
            harness.SeedCachedRow(HostId);

            await harness.Invalidator.InvalidateTerminalAsync(MerchantAId);

            harness.Cache.RemovedKeys.ShouldBe(new[] { CacheKey(MerchantAId), CacheKey(HostId) });
            harness.Cache.Keys.ShouldBeEmpty();

            // One host was evicted, and nothing was swallowed on the way.
            harness.SingleEntry(LogLevel.Information).State["HostCount"].ShouldBe(1);
            harness.Entries(LogLevel.Warning).ShouldBeEmpty();
        }

        [Fact]
        public async Task OnAMigratedDatabase_AStandaloneTerminalStillFansUpToNothing()
        {
            using var db = TerminalsDatabase.WithParentTerminalIdColumn();
            var harness = new InvalidatorHarness(db.Repository);
            harness.SeedCachedRow(StandaloneId);

            await harness.Invalidator.InvalidateTerminalAsync(StandaloneId);

            harness.Cache.RemovedKeys.ShouldBe(new[] { CacheKey(StandaloneId) });
            harness.SingleEntry(LogLevel.Information).State["HostCount"].ShouldBe(0);

            // A quiet zero from a working query must not be logged as a swallowed failure — otherwise
            // the warning becomes noise on the standalone fleet and stops meaning anything.
            harness.Entries(LogLevel.Warning).ShouldBeEmpty();
        }

        // =========================================================================================
        // The swallow is the FAN-UP's, not the invalidator's.
        // =========================================================================================

        [Fact]
        public async Task ADirectEvictionFailure_StillPropagates_TheInvalidatorIsNotFailSoft()
        {
            var cache = MockCachedService();
            cache.When(c => c.InvalidateCacheAsync(MerchantAId))
                 .Do(_ => throw new InvalidOperationException("redis is down"));

            var log = new RecordingLogger<TerminalConfigCacheInvalidator>();
            var invalidator = new TerminalConfigCacheInvalidator(
                cache,
                Substitute.For<ITerminalActorHierarchyRepository>(),
                Substitute.For<IActorMenuLineVisibilityResolver>(),
                log);

            var thrown = await Should.ThrowAsync<InvalidOperationException>(
                () => invalidator.InvalidateTerminalAsync(MerchantAId));

            thrown.Message.ShouldBe("redis is down");
            log.Entries.ShouldBeEmpty();
        }

        [Fact]
        public async Task AFanOutReadFailure_StillPropagates_OnlyTheFanUpIsSwallowed()
        {
            var hierarchy = Substitute.For<ITerminalActorHierarchyRepository>();
            hierarchy.GetTerminalIdsByActorAsync(PdvActorId, Arg.Any<CancellationToken>())
                .Returns<List<Guid>>(_ => throw new InvalidOperationException("fan-out read failed"));

            var log = new RecordingLogger<TerminalConfigCacheInvalidator>();
            var invalidator = new TerminalConfigCacheInvalidator(
                MockCachedService(),
                hierarchy,
                Substitute.For<IActorMenuLineVisibilityResolver>(),
                log);

            // Same repository, same kind of failure, different step: this one is the primary read and
            // must still reach the event handler that decides whether to retry.
            var thrown = await Should.ThrowAsync<InvalidOperationException>(
                () => invalidator.InvalidateByActorAsync(PdvActorId));

            thrown.Message.ShouldBe("fan-out read failed");
            log.Entries.ShouldBeEmpty();
        }

        private static CachedTerminalConfigurationService MockCachedService()
            => Substitute.For<CachedTerminalConfigurationService>(
                Substitute.For<ITerminalConfigurationRepository>(),
                Substitute.For<IDistributedCache<TerminalConfigurationView>>(),
                Substitute.For<ILogger<CachedTerminalConfigurationService>>());

        // -----------------------------------------------------------------------------------------
        // Support
        // -----------------------------------------------------------------------------------------

        /// <summary>
        /// The shared "Terminals" table, created by hand in one of its two real-world shapes: the Epic-0
        /// schema and the schema POSAuthentication's S2.2 migration leaves behind. "Terminals" is owned
        /// by POSAuthentication and excluded from MerchantConfiguration's migrations, so hand-creating it
        /// is also what the existing repository tests do.
        /// </summary>
        private sealed class TerminalsDatabase : IDisposable
        {
            private readonly SqliteConnection _connection;
            private readonly MerchantConfigurationDbContext _context;
            private readonly bool _hasParentColumn;

            public EfCoreTerminalActorHierarchyRepository Repository { get; }

            private TerminalsDatabase(bool hasParentColumn)
            {
                _hasParentColumn = hasParentColumn;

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
                        "\"ParentActorId\" TEXT NOT NULL, " +
                        (hasParentColumn ? "\"ParentTerminalId\" TEXT NULL, " : string.Empty) +
                        "\"IsDeleted\" INTEGER NOT NULL)";
                    create.ExecuteNonQuery();
                }

                var guidMapping = _context.Database
                    .GetService<IRelationalTypeMappingSource>()
                    .FindMapping(typeof(Guid))!;

                // The box, one merchant on it, and an unrelated standalone terminal. On the Epic-0
                // schema the parent link is simply unrepresentable — which is the whole point.
                Insert(guidMapping, HostId, pdvId: null, parentTerminalId: null);
                Insert(guidMapping, MerchantAId, PdvActorId, HostId);
                Insert(guidMapping, StandaloneId, PdvActorId, parentTerminalId: null);

                var provider = Substitute.For<IDbContextProvider<MerchantConfigurationDbContext>>();
                provider.GetDbContextAsync().Returns(_ => Task.FromResult(_context));
                Repository = new EfCoreTerminalActorHierarchyRepository(provider);
            }

            public static TerminalsDatabase WithoutParentTerminalIdColumn() => new(hasParentColumn: false);

            public static TerminalsDatabase WithParentTerminalIdColumn() => new(hasParentColumn: true);

            private void Insert(RelationalTypeMapping guidMapping, Guid id, Guid? pdvId, Guid? parentTerminalId)
            {
                using var command = _connection.CreateCommand();
                command.CommandText =
                    "INSERT INTO \"Terminals\" (\"Id\",\"ActorId\",\"PdvId\",\"ParentActorId\"," +
                    (_hasParentColumn ? "\"ParentTerminalId\"," : string.Empty) +
                    "\"IsDeleted\") VALUES (" +
                    guidMapping.GenerateSqlLiteral(id) + "," +
                    guidMapping.GenerateSqlLiteral(id) + "," +   // Terminals.Id == Terminals.ActorId
                    (pdvId == null ? "NULL" : guidMapping.GenerateSqlLiteral(pdvId.Value)) + "," +
                    guidMapping.GenerateSqlLiteral(OperatorActorId) + "," +
                    (_hasParentColumn
                        ? (parentTerminalId == null ? "NULL," : guidMapping.GenerateSqlLiteral(parentTerminalId.Value) + ",")
                        : string.Empty) +
                    "0)";
                command.ExecuteNonQuery();
            }

            public void Dispose()
            {
                _context.Dispose();
                _connection.Dispose();
            }
        }

        /// <summary>
        /// The REAL <see cref="CachedTerminalConfigurationService"/> and the REAL
        /// <see cref="TerminalConfigCacheInvalidator"/> over the recording cache from
        /// MultiMerchantTpeFixtures and a logger that keeps its structured state, so "what was logged"
        /// is asserted on values rather than on a received-call.
        /// </summary>
        private sealed class InvalidatorHarness
        {
            public FakeTerminalConfigurationRepository ViewRepository { get; } = new();
            public RecordingDistributedCache Cache { get; } = new();
            public IActorMenuLineVisibilityResolver VisibilityResolver { get; } = Substitute.For<IActorMenuLineVisibilityResolver>();
            public RecordingLogger<TerminalConfigCacheInvalidator> Log { get; } = new();

            public TerminalConfigCacheInvalidator Invalidator { get; }

            public InvalidatorHarness(ITerminalActorHierarchyRepository hierarchy)
            {
                var cachedService = new CachedTerminalConfigurationService(
                    ViewRepository,
                    Cache,
                    Substitute.For<ILogger<CachedTerminalConfigurationService>>())
                {
                    LazyServiceProvider = TpeFixtures.LazyServices()
                };

                Invalidator = new TerminalConfigCacheInvalidator(
                    cachedService, hierarchy, VisibilityResolver, Log);
            }

            public void SeedCachedRow(Guid terminalId)
                => Cache.Seed(CacheKey(terminalId), new TerminalConfigurationView { TerminalInternalId = terminalId });

            public IReadOnlyList<LoggedEntry> Entries(LogLevel level)
                => Log.Entries.Where(e => e.Level == level).ToList();

            public LoggedEntry SingleEntry(LogLevel level) => Entries(level).ShouldHaveSingleItem();
        }

        private sealed record LoggedEntry(
            LogLevel Level,
            string Message,
            Exception? Exception,
            IReadOnlyDictionary<string, object?> State);

        private sealed class RecordingLogger<T> : ILogger<T>
        {
            private readonly ConcurrentQueue<LoggedEntry> _entries = new();

            public IReadOnlyList<LoggedEntry> Entries => _entries.ToList();

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var values = state as IReadOnlyList<KeyValuePair<string, object?>>;

                _entries.Enqueue(new LoggedEntry(
                    logLevel,
                    formatter(state, exception),
                    exception,
                    values?.ToDictionary(kv => kv.Key, kv => kv.Value) ?? new Dictionary<string, object?>()));
            }
        }
    }
}
