// ---------------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.4 / the MenuConfiguration block of the tpe-configuration payload.
//
// These tests describe behaviour that ALREADY EXISTS on this branch and are expected to be GREEN.
// A failure means either (a) a REAL REGRESSION, or (b) a DELIBERATE change that must be reviewed and
// deliberately re-baselined here. Do NOT "fix" production to turn one of these green.
//
// Covers B36 (empty catalog short-circuit), B37 (the composer is driven by the VIEW's mode flags, never
// recomputed), B38 (a terminal missing from Terminals degrades to "everything visible"),
// B39 (catalog source = the full MenuLine table ordered by Order, with no permission filtering, and the
// load-bearing [RemoteService(false)] + [AllowAnonymous] pair).
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Terminals;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Caching;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TpeConfigurationMenuCharacterizationTests
    {
        private static MenuLineDto Line(
            int id,
            string code,
            int order = 0,
            bool isActive = true,
            bool isGroup = false,
            int? parentId = null,
            string? paymentModeCode = null)
            => new MenuLineDto
            {
                Id = id,
                Name = code,
                Code = code,
                DisplayName = code,
                Icon = "icon-" + code.ToLowerInvariant(),
                Route = "/" + code.ToLowerInvariant(),
                Order = order,
                IsActive = isActive,
                IsGroup = isGroup,
                ParentId = parentId,
                PaymentModeCode = paymentModeCode,
                ConcurrencyStamp = "x"
            };

        // =========================================================================================
        // B36 — an empty catalog short-circuits BEFORE any hierarchy or visibility lookup.
        // =========================================================================================

        [Fact]
        public async Task Characterization_EmptyMenuCatalog_ShortCircuitsBeforeHierarchyAndVisibilityLookups()
        {
            var harness = new TpeHarness().WithRepositoryRow(TpeFixtures.GoldenView());
            harness.MenuLines.GetForCurrentUserAsync().Returns(_ => Task.FromResult(new List<MenuLineDto>()));

            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            dto.Data.MenuConfiguration.ShouldNotBeNull();
            dto.Data.MenuConfiguration.ShouldBeEmpty();

            await harness.Hierarchy.DidNotReceive().GetHierarchyAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
            await harness.VisibilityResolver.DidNotReceive().ResolveVisibilityAsync(
                Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<IEnumerable<int>>());
        }

        [Fact]
        public async Task Characterization_NullMenuCatalog_IsTreatedExactlyLikeAnEmptyOne()
        {
            var harness = new TpeHarness().WithRepositoryRow(TpeFixtures.GoldenView());
            harness.MenuLines.GetForCurrentUserAsync().Returns(_ => Task.FromResult<List<MenuLineDto>>(null!));

            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            dto.Data.MenuConfiguration.ShouldBeEmpty();
            await harness.Hierarchy.DidNotReceive().GetHierarchyAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        }

        // =========================================================================================
        // B37 — the composer is fed the view's own mode flags, and every emitted item has Show = true.
        // =========================================================================================

        [Fact]
        public async Task Characterization_MenuComposition_IsDrivenByTheViewsOwnModeFlags_NotByEnabledModes()
        {
            var catalog = new List<MenuLineDto>
            {
                Line(1, "PAY_EXTRACTIVE", order: 1, paymentModeCode: MenuLinePaymentModeCodes.Extractive),
                Line(2, "PAY_DECLARATIVE", order: 2, paymentModeCode: MenuLinePaymentModeCodes.Declarative),
                Line(3, "PAY_PUSH", order: 3, paymentModeCode: MenuLinePaymentModeCodes.TpePush),
                Line(4, "HISTORY", order: 4)
            };

            var view = TpeFixtures.GoldenView();
            view.TerminalExtractiveModeActive = true;
            view.TerminalDeclarativeModeActive = false;
            view.TerminalPushModeActive = true;

            // Deliberately CONTRADICT the flags in payment_modes_data: DECLARATIVE is listed as enabled,
            // EXTRACTIVE is not. The composer must ignore this and use the flag columns only.
            view.PaymentModesData =
                """
                [{"mode_id":2,"mode_code":"DECLARATIVE","mode_name":"Déclaratif","mode_description":"d","auth_requirement":null}]
                """;

            var harness = new TpeHarness().WithRepositoryRow(view);
            harness.MenuLines.GetForCurrentUserAsync().Returns(_ => Task.FromResult(catalog));
            harness.Hierarchy.GetHierarchyAsync(TpeFixtures.TerminalId, Arg.Any<CancellationToken>())
                .Returns(new TerminalActorHierarchy(TpeFixtures.TerminalId, TpeFixtures.PdvActorId, TpeFixtures.OperatorActorId));
            harness.VisibilityResolver
                .ResolveVisibilityAsync(Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<IEnumerable<int>>())
                .Returns((IReadOnlyDictionary<int, bool>)new Dictionary<int, bool>());

            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            // EXTRACTIVE + PUSH survive (flag columns), DECLARATIVE is dropped even though the modes
            // blob says it is enabled. Action lines (null PaymentModeCode) are never mode-gated.
            dto.Data.MenuConfiguration.Select(m => m.Id).ShouldBe(new[] { 1, 3, 4 });

            // Hidden lines are DROPPED, never emitted with Show = false.
            dto.Data.MenuConfiguration.All(m => m.Show).ShouldBeTrue();

            // ... while the modes blob itself is still shipped verbatim.
            dto.Data.PaymentModes.EnabledModes.Select(m => m.ModeCode).ShouldBe(new[] { "DECLARATIVE" });
        }

        [Fact]
        public async Task Characterization_MenuComposition_ResolvesHierarchyByInternalIdAndPassesTheWholeCatalogToTheResolver()
        {
            var catalog = new List<MenuLineDto> { Line(11, "A", order: 1), Line(22, "B", order: 2) };

            var harness = new TpeHarness().WithRepositoryRow(TpeFixtures.GoldenView());
            harness.MenuLines.GetForCurrentUserAsync().Returns(_ => Task.FromResult(catalog));
            harness.Hierarchy.GetHierarchyAsync(TpeFixtures.TerminalId, Arg.Any<CancellationToken>())
                .Returns(new TerminalActorHierarchy(TpeFixtures.TerminalId, TpeFixtures.PdvActorId, TpeFixtures.OperatorActorId));
            harness.VisibilityResolver
                .ResolveVisibilityAsync(Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<IEnumerable<int>>())
                .Returns((IReadOnlyDictionary<int, bool>)new Dictionary<int, bool> { [22] = false });

            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            await harness.Hierarchy.Received(1)
                .GetHierarchyAsync(TpeFixtures.TerminalId, Arg.Any<CancellationToken>());

            await harness.VisibilityResolver.Received(1).ResolveVisibilityAsync(
                TpeFixtures.TerminalId,
                TpeFixtures.PdvActorId,
                TpeFixtures.OperatorActorId,
                Arg.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 11, 22 })));

            // The resolver's explicit `false` removes line 22.
            dto.Data.MenuConfiguration.Select(m => m.Id).ShouldBe(new[] { 11 });

            var item = dto.Data.MenuConfiguration.Single();
            item.Show.ShouldBeTrue();
            item.Label.ShouldBe("A");
            item.Icon.ShouldBe("icon-a");
            item.Route.ShouldBe("/a");
            item.Order.ShouldBe(1);
            item.IsGroup.ShouldBeFalse();
            item.ParentId.ShouldBeNull();
        }

        // =========================================================================================
        // B38 — a terminal missing from the Terminals table degrades to "everything visible".
        //
        // CONCERN (recorded, not fixed): a soft-deleted terminal still gets a FULL menu.
        // =========================================================================================

        [Fact]
        public async Task Characterization_TerminalMissingFromTerminalsTable_YieldsAnEmptyActorChain_SoEveryLineIsVisible()
        {
            var catalog = new List<MenuLineDto>
            {
                Line(1, "A", order: 1),
                Line(2, "B", order: 2),
                Line(3, "C", order: 3)
            };

            // The real (uncached, pure) resolver, over a repository that must never be consulted.
            var overrideRepository = Substitute.For<IActorMenuLineRepository>();
            var visibilityCache = Substitute.For<IDistributedCache<ActorMenuVisibilityCacheItem>>();
            var realResolver = new ActorMenuLineVisibilityResolver(overrideRepository, visibilityCache);

            var harness = new TpeHarness().WithRepositoryRow(TpeFixtures.GoldenView());
            harness.MenuLines.GetForCurrentUserAsync().Returns(_ => Task.FromResult(catalog));

            // GetHierarchyAsync returns the "row not found" sentinel.
            harness.Hierarchy.GetHierarchyAsync(TpeFixtures.TerminalId, Arg.Any<CancellationToken>())
                .Returns(new TerminalActorHierarchy(null, null, null));

            var service = new CMIBills.MerchantConfiguration.TpeConfiguration.TerminalConfigurationAppService(
                harness.Repository,
                harness.MenuLines,
                harness.Actors,
                harness.CurrentUser,
                harness.CachedService,
                realResolver,
                harness.Hierarchy)
            {
                LazyServiceProvider = TpeFixtures.LazyServices()
            };

            var dto = await service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            dto.Data.MenuConfiguration.Select(m => m.Id).ShouldBe(new[] { 1, 2, 3 });

            // The empty chain short-circuits: no override row is ever loaded and no cache key is touched.
            overrideRepository.ReceivedCalls().ShouldBeEmpty();
            visibilityCache.ReceivedCalls().ShouldBeEmpty();
        }

        [Fact]
        public async Task Characterization_TerminalHierarchyRepository_ReturnsAllNullsForMissingOrSoftDeletedRows()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<MerchantConfigurationDbContext>()
                .UseSqlite(connection)
                .Options;

            using var context = new MerchantConfigurationDbContext(options);

            // "Terminals" is owned by POSAuthentication and excluded from MerchantConfiguration's
            // migrations, so it is created here by hand to match the read-only TerminalHierarchyRef map.
            using (var create = connection.CreateCommand())
            {
                create.CommandText =
                    "CREATE TABLE \"Terminals\" (" +
                    "\"Id\" TEXT NOT NULL, \"ActorId\" TEXT NOT NULL, \"PdvId\" TEXT NOT NULL, " +
                    "\"ParentActorId\" TEXT NOT NULL, \"IsDeleted\" INTEGER NOT NULL)";
                create.ExecuteNonQuery();
            }

            var live = Guid.Parse("5b1faaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
            var deleted = Guid.Parse("5b1fbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
            var absent = Guid.Parse("5b1fcccc-cccc-cccc-cccc-cccccccccccc");

            // Rows are written through EF's OWN Guid literal (SQLite stores Guids as UPPERCASE dashed
            // TEXT), so the seed data and the query parameters agree. This is a SQLite harness detail —
            // production is PostgreSQL with real uuid columns.
            var guidMapping = context.Database
                .GetService<IRelationalTypeMappingSource>()
                .FindMapping(typeof(Guid))
                .ShouldNotBeNull();

            Insert(connection, guidMapping, live, TpeFixtures.PdvActorId, TpeFixtures.OperatorActorId, isDeleted: false);
            Insert(connection, guidMapping, deleted, TpeFixtures.PdvActorId, TpeFixtures.OperatorActorId, isDeleted: true);

            var provider = Substitute.For<IDbContextProvider<MerchantConfigurationDbContext>>();
            provider.GetDbContextAsync().Returns(_ => Task.FromResult(context));
            var repository = new EfCoreTerminalActorHierarchyRepository(provider);

            var found = await repository.GetHierarchyAsync(live);
            found.TerminalActorId.ShouldBe(live);
            found.PdvActorId.ShouldBe(TpeFixtures.PdvActorId);
            found.OperatorActorId.ShouldBe(TpeFixtures.OperatorActorId);

            // Soft-deleted and absent both collapse to the same "all null" sentinel.
            var softDeleted = await repository.GetHierarchyAsync(deleted);
            softDeleted.ShouldBe(new TerminalActorHierarchy(null, null, null));

            var missing = await repository.GetHierarchyAsync(absent);
            missing.ShouldBe(new TerminalActorHierarchy(null, null, null));
        }

        private static void Insert(
            SqliteConnection connection,
            RelationalTypeMapping guidMapping,
            Guid id,
            Guid pdvId,
            Guid parentActorId,
            bool isDeleted)
        {
            using var command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO \"Terminals\" (\"Id\",\"ActorId\",\"PdvId\",\"ParentActorId\",\"IsDeleted\") VALUES (" +
                guidMapping.GenerateSqlLiteral(id) + "," +
                guidMapping.GenerateSqlLiteral(id) + "," +   // Terminals.Id == Terminals.ActorId
                guidMapping.GenerateSqlLiteral(pdvId) + "," +
                guidMapping.GenerateSqlLiteral(parentActorId) + "," +
                (isDeleted ? "1" : "0") + ")";
            command.ExecuteNonQuery();
        }

        // =========================================================================================
        // B39 — the catalog source is the FULL MenuLine table, ordered by Order, unfiltered by permission.
        // =========================================================================================

        [Fact]
        public void Characterization_GetForCurrentUser_IsNotARemoteService_ButIsAllowAnonymous()
        {
            var method = typeof(MenuLinesAppService)
                .GetMethod(nameof(MenuLinesAppService.GetForCurrentUserAsync))
                .ShouldNotBeNull();

            var remoteService = method.GetCustomAttribute<RemoteServiceAttribute>().ShouldNotBeNull();
            remoteService.IsEnabled.ShouldBeFalse();

            // LOAD-BEARING: without [AllowAnonymous] ABP's authorization interceptor demands
            // MerchantConfiguration.MenuLines on this INTERNAL call and the whole tpe-configuration
            // request 403s for a terminal session.
            method.GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        }

        [Fact]
        public async Task Characterization_GetForCurrentUser_ReturnsTheWholeCatalogOrderedByOrder_WithNoPermissionFiltering()
        {
            var repository = Substitute.For<IMenuLineRepository>();
            var permissionChecker = Substitute.For<IPermissionChecker>();

            var entities = new List<MenuLine>();
            repository.GetListAsync().Returns(_ => Task.FromResult(entities));

            // Deliberately out of order, and two rows carry a PermissionName that is granted to nobody.
            var mapped = new List<MenuLineDto>
            {
                Line(3, "THIRD", order: 30),
                Line(1, "FIRST", order: 10),
                Line(2, "SECOND", order: 20)
            };
            mapped[0].PermissionName = "Menu.Never.Granted";
            mapped[1].PermissionName = null;
            mapped[2].PermissionName = "Menu.Also.Never.Granted";

            var objectMapper = Substitute.For<IObjectMapper>();
            objectMapper.Map<List<MenuLine>, List<MenuLineDto>>(Arg.Any<List<MenuLine>>()).Returns(mapped);

            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            Microsoft.Extensions.DependencyInjection.LoggingServiceCollectionExtensions.AddLogging(services);
            Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions
                .AddSingleton(services, objectMapper);

            var service = new MenuLinesAppService(
                repository,
                new MenuLineManager(repository),
                Substitute.For<IDistributedCache<MenuLineDownloadTokenCacheItem, string>>(),
                permissionChecker)
            {
                LazyServiceProvider = new Volo.Abp.DependencyInjection.AbpLazyServiceProvider(
                    Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions
                        .BuildServiceProvider(services))
            };

            var result = await service.GetForCurrentUserAsync();

            result.Select(x => x.Id).ShouldBe(new[] { 1, 2, 3 });
            result.Select(x => x.Order).ShouldBe(new[] { 10, 20, 30 });

            // PermissionName is deliberately NOT enforced (there are zero Menu.* grants in the DB, so
            // enforcing it would blank the menu) — every row survives and the checker is never called.
            result.Count.ShouldBe(3);
            permissionChecker.ReceivedCalls().ShouldBeEmpty();
        }
    }
}
