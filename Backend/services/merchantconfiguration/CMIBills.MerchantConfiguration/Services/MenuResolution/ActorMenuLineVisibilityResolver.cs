using CMIBills.MerchantConfiguration.ActorMenuLines;
using Microsoft.Extensions.Caching.Distributed;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;

namespace CMIBills.MerchantConfiguration.Services.MenuResolution
{
    /// <summary>
    /// Cached (Redis) resolver for per-actor menu-line visibility. Caches the EXPLICIT override rows
    /// PER ACTOR (mirroring the ActorMenuLine write grain), then applies the Terminal → PDV → Operator
    /// per-line nearest-explicit-wins walk in code via <see cref="MenuVisibilityResolution"/> — the same
    /// hierarchy and cache-then-walk shape as the Payment service's AuthRequirementResolver.
    /// Per-actor caching makes invalidation on backoffice writes exact.
    /// </summary>
    public class ActorMenuLineVisibilityResolver : IActorMenuLineVisibilityResolver, ITransientDependency
    {
        private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

        private readonly IActorMenuLineRepository _repository;
        private readonly IDistributedCache<ActorMenuVisibilityCacheItem> _cache;

        public ActorMenuLineVisibilityResolver(
            IActorMenuLineRepository repository,
            IDistributedCache<ActorMenuVisibilityCacheItem> cache)
        {
            _repository = repository;
            _cache = cache;
        }

        public async Task<IReadOnlyDictionary<int, bool>> ResolveVisibilityAsync(
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId,
            IEnumerable<int> menuLineIds)
        {
            // Nearest-first chain: Terminal → PDV → Operator (skip absent levels).
            var chain = new List<Guid>();
            if (terminalActorId.HasValue) chain.Add(terminalActorId.Value);
            if (pdvActorId.HasValue) chain.Add(pdvActorId.Value);
            if (operatorActorId.HasValue) chain.Add(operatorActorId.Value);

            // Load (cached) explicit overrides for each distinct actor in the chain.
            var explicitByActor = new Dictionary<Guid, IReadOnlyDictionary<int, bool>>();
            foreach (var actorId in chain)
            {
                if (explicitByActor.ContainsKey(actorId))
                {
                    continue;
                }

                var item = await GetOverridesCachedAsync(actorId).ConfigureAwait(false);
                explicitByActor[actorId] = item.Overrides;
            }

            return MenuVisibilityResolution.Resolve(chain, explicitByActor, menuLineIds);
        }

        public async Task InvalidateAsync(Guid actorId)
        {
            await _cache.RemoveAsync(CacheKey(actorId)).ConfigureAwait(false);
        }

        private async Task<ActorMenuVisibilityCacheItem> GetOverridesCachedAsync(Guid actorId)
        {
            return await _cache.GetOrAddAsync(
                CacheKey(actorId),
                async () =>
                {
                    var rows = await _repository.GetOverridesByActorAsync(actorId).ConfigureAwait(false);
                    var overrides = new Dictionary<int, bool>();
                    foreach (var row in rows)
                    {
                        // Last write wins if (defensively) duplicated for a (actor, menuline) pair.
                        overrides[row.MenuLineId] = row.IsEnabled;
                    }

                    return new ActorMenuVisibilityCacheItem
                    {
                        HasAnyOverride = overrides.Count > 0,
                        Overrides = overrides
                    };
                },
                () => new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = CacheTtl
                }).ConfigureAwait(false);
        }

        private static string CacheKey(Guid actorId) => actorId.ToString("N");
    }
}
