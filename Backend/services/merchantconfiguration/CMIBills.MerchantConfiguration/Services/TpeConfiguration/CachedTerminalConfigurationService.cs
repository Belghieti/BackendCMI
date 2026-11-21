using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Entities.Views;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;

namespace CMIBills.MerchantConfiguration.TpeConfiguration
{
    /// <summary>
    /// Distributed cache service for terminal configurations using ABP's built-in caching
    /// Uses IDistributedCache&lt;T&gt; for typed, Redis-backed caching.
    ///
    /// <para>
    /// <b>NOT a remote service.</b> This is an internal collaborator: it is injected concretely into
    /// <see cref="TerminalConfigurationAppService"/> and <c>TerminalConfigCacheInvalidator</c>, which
    /// are the real, gated entry points behind <c>TerminalConfigurationController</c>
    /// (<c>[RequireActorAccess]</c>). It inherits <see cref="ApplicationService"/> only to reuse
    /// <c>LazyServiceProvider</c>/<c>Logger</c>, and ABP's conventional-controller convention would
    /// otherwise publish EVERY public method here as an anonymous HTTP endpoint — which it did:
    /// <c>GET cached-terminal-configuration/by-terminal-id/{id}</c> answered 200 with no token and
    /// returned the terminal's SerialNumber (the SoftPOS device code used to log in), its ntfy
    /// channel and its merchant identity, and <c>invalidate-cache</c> was an anonymous write. Marking
    /// it not-remote removes both routes; DI resolution is unaffected (the callers inject the concrete
    /// type). The supported way to read a terminal's config stays the gated controller route; the
    /// supported way to evict is <c>{terminalId}/invalidate-config-cache</c>.
    /// </para>
    /// </summary>
    [RemoteService(false)]
    public class CachedTerminalConfigurationService : ApplicationService
    {
        private readonly ITerminalConfigurationRepository _terminalConfigurationRepository;
        private readonly IDistributedCache<TerminalConfigurationView> _cache;
        private readonly ILogger<CachedTerminalConfigurationService> _logger;

        public CachedTerminalConfigurationService(
            ITerminalConfigurationRepository terminalConfigurationRepository,
            IDistributedCache<TerminalConfigurationView> cache,
            ILogger<CachedTerminalConfigurationService> logger)
        {
            _terminalConfigurationRepository = terminalConfigurationRepository;
            _cache = cache;
            _logger = logger;
        }

        /// <summary>
        /// Get terminal configuration from cache or database
        /// Uses ABP's distributed cache (Redis) with automatic serialization
        /// </summary>
        public async Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId)
        {
            var cacheKey = GetCacheKey(terminalId);

            // 🔹 Try cache first (ABP handles serialization/deserialization)
            var cached = await _cache.GetAsync(cacheKey);
            if (cached != null)
            {
                Logger.LogDebug("Cache HIT for terminal {TerminalId}", terminalId);
                return cached;
            }

            // 🔹 Cache miss - fetch from database
            Logger.LogDebug("Cache MISS for terminal {TerminalId} - fetching from DB", terminalId);
            var terminal = await _terminalConfigurationRepository.GetByTerminalIdAsync(terminalId);

            if (terminal != null)
            {
                // 🔹 CACHE STRATEGY — HIGH TTL + reliable INVALIDATE-ON-CHANGE (invalidation is primary):
                //   (1) Invalidate-on-change (primary): every write that affects this view evicts the key.
                //       Local writes (ActorMenuLine, Actor) are synchronous; cross-service writes
                //       (Payment mode/method, POSAuth terminal) publish ActorConfigChanged/TerminalConfigChanged
                //       over the DURABLE ABP inbox/outbox (at-least-once, ~2s poll each side => ~4s) ->
                //       TerminalConfigCacheInvalidator deletes this key. So a change normally reflects in <5s.
                //   (2) High TTL (this): 30 min — only a genuinely LOST invalidation self-heals here.
                //       (It used to be NO expiry -> a lost event was stale forever; that was the real bug.)
                //   (3) Manual endpoint InvalidateConfigCacheAsync for on-demand refresh (ops/testing).
                await _cache.SetAsync(cacheKey, terminal, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
                Logger.LogDebug("Cached terminal {TerminalId} in distributed cache (TTL 30m, invalidate-on-change primary)", terminalId);
            }

            return terminal;
        }

        /// <summary>
        /// Invalidate cache when terminal is updated (must be called on update/delete).
        /// Virtual so the Part-1 invalidator fan-out and the Part-2 event handlers are unit-testable.
        /// </summary>
        public virtual async Task InvalidateCacheAsync(Guid terminalId)
        {
            var cacheKey = GetCacheKey(terminalId);
            await _cache.RemoveAsync(cacheKey);
            Logger.LogInformation("Invalidated cache for terminal {TerminalId}", terminalId);
        }

        private static string GetCacheKey(Guid terminalId) =>
            $"{nameof(TerminalConfigurationView)}:{terminalId}";
    }
}
