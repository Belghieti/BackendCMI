using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Events.EventHandlers;
using CMIBills.MerchantConfiguration.Events.Etos;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Volo.Abp.Caching;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// Part 2 — cross-service cache invalidation. Tests the invalidator fan-out (actor -> terminals) and
    /// the two distributed-event handlers, including idempotency / never-throw on unknown or poison events.
    /// </summary>
    public class CacheInvalidationEventHandlerTests
    {
        private static readonly Guid Actor = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid T1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid T2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        private static CachedTerminalConfigurationService MockCache()
        {
            // InvalidateCacheAsync is virtual, so NSubstitute can spy on it; async members auto-return
            // a completed task.
            return Substitute.For<CachedTerminalConfigurationService>(
                Substitute.For<ITerminalConfigurationRepository>(),
                Substitute.For<IDistributedCache<TerminalConfigurationView>>(),
                Substitute.For<ILogger<CachedTerminalConfigurationService>>());
        }

        private static (TerminalConfigCacheInvalidator invalidator,
                        CachedTerminalConfigurationService cache,
                        ITerminalActorHierarchyRepository hierarchy,
                        IActorMenuLineVisibilityResolver resolver) BuildInvalidator()
        {
            var cache = MockCache();
            var hierarchy = Substitute.For<ITerminalActorHierarchyRepository>();
            var resolver = Substitute.For<IActorMenuLineVisibilityResolver>();
            var invalidator = new TerminalConfigCacheInvalidator(
                cache, hierarchy, resolver, Substitute.For<ILogger<TerminalConfigCacheInvalidator>>());
            return (invalidator, cache, hierarchy, resolver);
        }

        [Fact]
        public async Task InvalidateByActorAsync_fans_out_to_all_terminals_and_clears_resolver()
        {
            var (invalidator, cache, hierarchy, resolver) = BuildInvalidator();
            hierarchy.GetTerminalIdsByActorAsync(Actor, Arg.Any<CancellationToken>())
                .Returns(new List<Guid> { T1, T2 });

            await invalidator.InvalidateByActorAsync(Actor);

            await cache.Received(1).InvalidateCacheAsync(T1);
            await cache.Received(1).InvalidateCacheAsync(T2);
            await resolver.Received(1).InvalidateAsync(Actor);
        }

        [Fact]
        public async Task InvalidateTerminalAsync_evicts_only_that_terminal()
        {
            var (invalidator, cache, _, _) = BuildInvalidator();

            await invalidator.InvalidateTerminalAsync(T1);

            await cache.Received(1).InvalidateCacheAsync(T1);
        }

        [Fact]
        public async Task ActorConfigChanged_handler_invalidates_the_actors_terminals()
        {
            var (invalidator, cache, hierarchy, _) = BuildInvalidator();
            hierarchy.GetTerminalIdsByActorAsync(Actor, Arg.Any<CancellationToken>())
                .Returns(new List<Guid> { T1 });

            var handler = new ActorConfigChangedEventHandler(
                invalidator, Substitute.For<ILogger<ActorConfigChangedEventHandler>>());

            await handler.HandleEventAsync(new ActorConfigChangedEto { ActorId = Actor, Kind = "PaymentMode" });

            await cache.Received(1).InvalidateCacheAsync(T1);
        }

        [Fact]
        public async Task ActorConfigChanged_handler_is_noop_and_does_not_throw_on_empty_actor()
        {
            var (invalidator, cache, _, _) = BuildInvalidator();
            var handler = new ActorConfigChangedEventHandler(
                invalidator, Substitute.For<ILogger<ActorConfigChangedEventHandler>>());

            await Should.NotThrowAsync(() =>
                handler.HandleEventAsync(new ActorConfigChangedEto { ActorId = Guid.Empty }));

            await cache.DidNotReceive().InvalidateCacheAsync(Arg.Any<Guid>());
        }

        [Fact]
        public async Task ActorConfigChanged_handler_swallows_poison_events()
        {
            var (invalidator, _, hierarchy, _) = BuildInvalidator();
            hierarchy.GetTerminalIdsByActorAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns<List<Guid>>(_ => throw new InvalidOperationException("boom"));

            var handler = new ActorConfigChangedEventHandler(
                invalidator, Substitute.For<ILogger<ActorConfigChangedEventHandler>>());

            // Must NOT throw — a poison event cannot be allowed to wedge the RabbitMQ queue.
            await Should.NotThrowAsync(() =>
                handler.HandleEventAsync(new ActorConfigChangedEto { ActorId = Actor }));
        }

        [Fact]
        public async Task TerminalConfigChanged_handler_evicts_that_terminal()
        {
            var (invalidator, cache, _, _) = BuildInvalidator();
            var handler = new TerminalConfigChangedEventHandler(
                invalidator, Substitute.For<ILogger<TerminalConfigChangedEventHandler>>());

            await handler.HandleEventAsync(new TerminalConfigChangedEto { TerminalId = T1 });

            await cache.Received(1).InvalidateCacheAsync(T1);
        }

        [Fact]
        public async Task TerminalConfigChanged_handler_is_noop_and_does_not_throw_on_empty_terminal()
        {
            var (invalidator, cache, _, _) = BuildInvalidator();
            var handler = new TerminalConfigChangedEventHandler(
                invalidator, Substitute.For<ILogger<TerminalConfigChangedEventHandler>>());

            await Should.NotThrowAsync(() =>
                handler.HandleEventAsync(new TerminalConfigChangedEto { TerminalId = Guid.Empty }));

            await cache.DidNotReceive().InvalidateCacheAsync(Arg.Any<Guid>());
        }
    }
}
