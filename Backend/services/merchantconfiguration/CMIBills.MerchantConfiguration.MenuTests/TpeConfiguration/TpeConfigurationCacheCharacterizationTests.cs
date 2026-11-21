// ---------------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.4 / caching layer of GET api/merchantconfiguration/{terminalId}/tpe-configuration.
//
// These tests describe behaviour that ALREADY EXISTS on this branch and are expected to be GREEN.
// A failure means either (a) a REAL REGRESSION, or (b) a DELIBERATE change that must be reviewed and
// deliberately re-baselined here. Do NOT "fix" production to turn one of these green.
//
// Covers B04 (cache key format), B05 (miss -> DB -> write-back w/ 30-min TTL), B06 (hit -> no DB),
// B07 (missing terminals are NOT negatively cached), B08 (InvalidateCacheAsync removes exactly one
// key), B09 (invalidate then read is fresh), B10 (invalidate does NOT clear the menu-visibility cache).
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Volo.Abp.Caching;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TpeConfigurationCacheCharacterizationTests
    {
        // ---------------------------------------------------------------------------------------
        // B04 — the cache key is exactly "TerminalConfigurationView:{guid}".
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CacheKey_IsTypeNameColonLowercaseDashedGuid()
        {
            var harness = new TpeHarness().WithRepositoryRow(TpeFixtures.GoldenView());

            await harness.CachedService.GetByTerminalIdAsync(TpeFixtures.TerminalId);
            await harness.CachedService.InvalidateCacheAsync(TpeFixtures.TerminalId);

            const string expected = "TerminalConfigurationView:5b1f1111-1111-1111-1111-111111111111";

            // The literal produced by $"{nameof(TerminalConfigurationView)}:{terminalId}".
            TpeFixtures.CacheKey(TpeFixtures.TerminalId).ShouldBe(expected);

            harness.SetCalls().Select(c => c.Key).ShouldBe(new[] { expected });
            harness.RemoveKeys().ShouldBe(new[] { expected });

            // ABP's DistributedCacheKeyNormalizer prefixes this inner key with the cache-name/tenant
            // envelope before it reaches Redis; the physical key is therefore:
            $"c:{nameof(TerminalConfigurationView)},k:{expected}"
                .ShouldBe("c:TerminalConfigurationView,k:TerminalConfigurationView:5b1f1111-1111-1111-1111-111111111111");
        }

        // ---------------------------------------------------------------------------------------
        // B05 — cache MISS: exactly one repository read, written back with a 30-minute absolute TTL.
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CacheMiss_ReadsRepositoryOnce_AndWritesBackWith30MinuteAbsoluteTtl()
        {
            var row = TpeFixtures.GoldenView();
            var harness = new TpeHarness().WithRepositoryRow(row);

            var result = await harness.CachedService.GetByTerminalIdAsync(TpeFixtures.TerminalId);

            ReferenceEquals(result, row).ShouldBeTrue();
            harness.RepositoryCallCount().ShouldBe(1);

            var setCalls = harness.SetCalls();
            setCalls.Count.ShouldBe(1);
            setCalls[0].Key.ShouldBe(TpeFixtures.CacheKey(TpeFixtures.TerminalId));
            ReferenceEquals(setCalls[0].Value, row).ShouldBeTrue();

            var options = setCalls[0].Options.ShouldNotBeNull();
            options.AbsoluteExpirationRelativeToNow.ShouldBe(TimeSpan.FromMinutes(30));
            options.SlidingExpiration.ShouldBeNull();
            options.AbsoluteExpiration.ShouldBeNull();
        }

        // ---------------------------------------------------------------------------------------
        // B06 — cache HIT: the repository is never touched and nothing is re-written.
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CacheHit_NeverTouchesRepositoryAndNeverRewrites()
        {
            var cached = TpeFixtures.GoldenView();
            var fromDb = TpeFixtures.GoldenView();
            var harness = new TpeHarness()
                .WithRepositoryRow(fromDb)
                .WithCachedRow(cached);

            var result = await harness.CachedService.GetByTerminalIdAsync(TpeFixtures.TerminalId);

            ReferenceEquals(result, cached).ShouldBeTrue();
            ReferenceEquals(result, fromDb).ShouldBeFalse();
            harness.RepositoryCallCount().ShouldBe(0);
            harness.SetCalls().ShouldBeEmpty();
        }

        // ---------------------------------------------------------------------------------------
        // B07 — a NON-EXISTENT terminal is not negatively cached: every request is a fresh DB round-trip.
        //
        // CONCERN (recorded, not fixed): this makes an unknown/soft-deleted terminal id an uncached
        // DB hit per request — a cheap amplification vector on a POS-authenticated endpoint.
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_MissingTerminal_IsNotNegativelyCached_AndHitsTheDbEveryTime()
        {
            var harness = new TpeHarness().WithRepositoryRow(null);

            var first = await harness.CachedService.GetByTerminalIdAsync(TpeFixtures.TerminalId);
            var second = await harness.CachedService.GetByTerminalIdAsync(TpeFixtures.TerminalId);

            first.ShouldBeNull();
            second.ShouldBeNull();
            harness.SetCalls().ShouldBeEmpty();
            harness.Store.ShouldBeEmpty();
            harness.RepositoryCallCount().ShouldBe(2);
        }

        // ---------------------------------------------------------------------------------------
        // B08 — InvalidateCacheAsync removes exactly one key, touches no repository, and is idempotent.
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InvalidateCacheAsync_RemovesExactlyOneKey_AndIsIdempotent()
        {
            var harness = new TpeHarness().WithCachedRow(TpeFixtures.GoldenView());

            await harness.CachedService.InvalidateCacheAsync(TpeFixtures.TerminalId);
            harness.Store.ShouldBeEmpty();

            // Second eviction on an already-absent key must be a silent no-op (no throw).
            await Should.NotThrowAsync(() => harness.CachedService.InvalidateCacheAsync(TpeFixtures.TerminalId));

            harness.RemoveKeys().ShouldBe(new[]
            {
                TpeFixtures.CacheKey(TpeFixtures.TerminalId),
                TpeFixtures.CacheKey(TpeFixtures.TerminalId)
            });
            harness.RepositoryCallCount().ShouldBe(0);
        }

        [Fact]
        public void Characterization_InvalidateCacheAsync_IsVirtual_SoTheInvalidatorFanOutStaysSpyable()
        {
            var method = typeof(CachedTerminalConfigurationService)
                .GetMethod(nameof(CachedTerminalConfigurationService.InvalidateCacheAsync))
                .ShouldNotBeNull();

            method.IsVirtual.ShouldBeTrue();
            method.IsFinal.ShouldBeFalse();
        }

        [Fact]
        public async Task Characterization_InvalidateCacheAsync_OnlyEvictsTheRequestedTerminal()
        {
            var other = Guid.Parse("5b1f9999-9999-9999-9999-999999999999");
            var harness = new TpeHarness()
                .WithCachedRow(TpeFixtures.GoldenView())
                .WithCachedRow(TpeFixtures.GoldenView(), other);

            await harness.CachedService.InvalidateCacheAsync(TpeFixtures.TerminalId);

            harness.Store.Keys.ShouldBe(new[] { TpeFixtures.CacheKey(other) });
        }

        // ---------------------------------------------------------------------------------------
        // B09 — invalidate, then read: the next read comes back FRESH from the database.
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InvalidateConfigCacheThenRead_ReturnsFreshDatabaseRow()
        {
            var v1 = TpeFixtures.GoldenView();
            v1.MerchantName = "Operateur Un";

            var v2 = TpeFixtures.GoldenView();
            v2.MerchantName = "Operateur DEUX";

            var harness = new TpeHarness();

            // The repository returns V1 first, then V2 on every later call.
            var callNumber = 0;
            harness.Repository.GetByTerminalIdAsync(TpeFixtures.TerminalId)
                .Returns(_ => Task.FromResult(callNumber++ == 0 ? v1 : v2));

            // 1) cold read -> miss -> DB call #1 -> written back.
            var cold = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
            cold.Data.TpeInfo.MerchantAffiliation.MerchantName.ShouldBe("Operateur Un");
            harness.RepositoryCallCount().ShouldBe(1);

            // 2) warm read -> hit -> still the stale V1, still 1 DB call.
            var warm = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
            warm.Data.TpeInfo.MerchantAffiliation.MerchantName.ShouldBe("Operateur Un");
            harness.RepositoryCallCount().ShouldBe(1);

            // 3) manual eviction.
            await harness.Service.InvalidateConfigCacheAsync(TpeFixtures.TerminalId);
            harness.RemoveKeys().ShouldBe(new[] { TpeFixtures.CacheKey(TpeFixtures.TerminalId) });
            harness.Store.ShouldBeEmpty();

            // 4) next read -> miss -> DB call #2 -> V2 surfaces and is re-cached with the 30-min TTL.
            var fresh = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
            fresh.Data.TpeInfo.MerchantAffiliation.MerchantName.ShouldBe("Operateur DEUX");
            harness.RepositoryCallCount().ShouldBe(2);

            var setCalls = harness.SetCalls();
            setCalls.Count.ShouldBe(2);
            ReferenceEquals(setCalls[1].Value, v2).ShouldBeTrue();
            setCalls[1].Options!.AbsoluteExpirationRelativeToNow.ShouldBe(TimeSpan.FromMinutes(30));
        }

        // ---------------------------------------------------------------------------------------
        // B10 — the manual endpoint clears ONLY the terminal-config view key. The per-actor
        // menu-visibility cache (60 s TTL) is untouched, so a just-changed menu override can still be
        // served stale for up to a minute after a "refresh now".
        //
        // CONCERN (recorded, not fixed): the backoffice "invalidate-config-cache" button does not do
        // what its name suggests for the MENU part of the payload. Only
        // TerminalConfigCacheInvalidator.InvalidateByActorAsync clears both caches.
        // ---------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InvalidateConfigCacheAsync_DoesNotClearTheMenuVisibilityCache()
        {
            var harness = new TpeHarness().WithCachedRow(TpeFixtures.GoldenView());

            await harness.Service.InvalidateConfigCacheAsync(TpeFixtures.TerminalId);

            harness.RemoveKeys().ShouldBe(new[] { TpeFixtures.CacheKey(TpeFixtures.TerminalId) });
            await harness.VisibilityResolver.DidNotReceive().InvalidateAsync(Arg.Any<Guid>());
        }

        [Fact]
        public async Task Characterization_OnlyTheActorInvalidator_ClearsBothTheViewAndTheMenuVisibilityCaches()
        {
            var cachedService = Substitute.For<CachedTerminalConfigurationService>(
                Substitute.For<ITerminalConfigurationRepository>(),
                Substitute.For<IDistributedCache<TerminalConfigurationView>>(),
                Substitute.For<ILogger<CachedTerminalConfigurationService>>());

            var hierarchy = Substitute.For<ITerminalActorHierarchyRepository>();
            hierarchy.GetTerminalIdsByActorAsync(TpeFixtures.PdvActorId, Arg.Any<CancellationToken>())
                .Returns(new List<Guid> { TpeFixtures.TerminalId });

            var resolver = Substitute.For<IActorMenuLineVisibilityResolver>();

            var invalidator = new TerminalConfigCacheInvalidator(
                cachedService,
                hierarchy,
                resolver,
                Substitute.For<ILogger<TerminalConfigCacheInvalidator>>());

            await invalidator.InvalidateByActorAsync(TpeFixtures.PdvActorId);

            await cachedService.Received(1).InvalidateCacheAsync(TpeFixtures.TerminalId);
            await resolver.Received(1).InvalidateAsync(TpeFixtures.PdvActorId);
        }

        [Fact]
        public void Characterization_MenuVisibilityCacheTtl_Is60Seconds()
        {
            // The staleness window B10 talks about: a menu override change that is not routed through
            // TerminalConfigCacheInvalidator self-heals only after this TTL.
            var field = typeof(ActorMenuLineVisibilityResolver)
                .GetField("CacheTtl", BindingFlags.NonPublic | BindingFlags.Static)
                .ShouldNotBeNull();

            field.GetValue(null).ShouldBe(TimeSpan.FromSeconds(60));
        }
    }
}
