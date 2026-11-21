using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace CMIBills.MerchantConfiguration.TpeConfiguration
{
    /// <summary>
    /// LOCAL (MerchantConfiguration-owned) invalidation of the terminal-configuration cache and the
    /// per-actor menu-visibility cache. It is the single choke point the menu feature calls after the
    /// writes it owns (MenuLine / ActorMenuLine), and the intended hook for Part 2's cross-service
    /// invalidation.
    ///
    /// PART 2 (NOT built here): a distributed-event handler in MerchantConfiguration will subscribe to
    /// ActorPaymentMode / ActorPaymentMethod changes (Payment) and Terminal changes (POSAuthentication)
    /// and call <see cref="InvalidateByActorAsync"/> / <see cref="InvalidateAllTerminalsAsync"/> here.
    /// This class is that extension point; do NOT build the event bus wiring in Part 1.
    /// </summary>
    public class TerminalConfigCacheInvalidator : ITransientDependency
    {
        private readonly CachedTerminalConfigurationService _cachedTerminalService;
        private readonly ITerminalActorHierarchyRepository _terminalActorHierarchyRepository;
        private readonly IActorMenuLineVisibilityResolver _menuVisibilityResolver;
        private readonly ILogger<TerminalConfigCacheInvalidator> _logger;

        public TerminalConfigCacheInvalidator(
            CachedTerminalConfigurationService cachedTerminalService,
            ITerminalActorHierarchyRepository terminalActorHierarchyRepository,
            IActorMenuLineVisibilityResolver menuVisibilityResolver,
            ILogger<TerminalConfigCacheInvalidator> logger)
        {
            _cachedTerminalService = cachedTerminalService;
            _terminalActorHierarchyRepository = terminalActorHierarchyRepository;
            _menuVisibilityResolver = menuVisibilityResolver;
            _logger = logger;
        }

        /// <summary>
        /// Evict the cached terminal configuration for EVERY terminal. Used for changes to the GLOBAL
        /// menu catalog (MenuLine create/update/delete) — a catalog row can affect any terminal's menu,
        /// so the correct-but-coarse choice is to evict all terminals. Documented as coarse: acceptable
        /// because the terminal-config cache is short-lived and repopulated lazily on next fetch.
        /// </summary>
        public async Task InvalidateAllTerminalsAsync()
        {
            var terminalIds = await _terminalActorHierarchyRepository.GetAllTerminalIdsAsync();

            foreach (var terminalId in terminalIds)
            {
                await _cachedTerminalService.InvalidateCacheAsync(terminalId);
            }

            _logger.LogInformation(
                "Invalidated terminal-configuration cache for all {Count} terminal(s) after a MenuLine catalog change.",
                terminalIds.Count);
        }

        /// <summary>
        /// Evict the caches affected by a change to a single actor's overrides (ActorMenuLine
        /// create/update/delete): the per-actor menu-visibility cache for that actor, plus the
        /// terminal-configuration cache for every terminal whose Terminal/PDV/Operator chain includes
        /// that actor.
        /// </summary>
        public async Task InvalidateByActorAsync(Guid actorId)
        {
            // Exact per-actor visibility cache eviction (mirrors AuthRequirementResolver.InvalidateAsync).
            await _menuVisibilityResolver.InvalidateAsync(actorId);

            var terminalIds = await _terminalActorHierarchyRepository.GetTerminalIdsByActorAsync(actorId);

            foreach (var terminalId in terminalIds)
            {
                await _cachedTerminalService.InvalidateCacheAsync(terminalId);
            }

            var hostCount = await FanUpToHostsAsync(terminalIds);

            _logger.LogInformation(
                "Invalidated menu-visibility cache for actor {ActorId} and terminal-configuration cache for {Count} affected terminal(s) and {HostCount} host(s) above them.",
                actorId, terminalIds.Count, hostCount);
        }

        /// <summary>
        /// Evict the terminal-configuration (view) cache for a single terminal. Used by the Part-2
        /// cross-service handler for terminal-owned config changes (POSAuthentication). Evicting a
        /// non-existent / never-cached terminal is a no-op.
        /// </summary>
        public async Task InvalidateTerminalAsync(Guid terminalId)
        {
            await _cachedTerminalService.InvalidateCacheAsync(terminalId);

            var hostCount = await FanUpToHostsAsync(new[] { terminalId });

            _logger.LogInformation(
                "Invalidated terminal-configuration cache for terminal {TerminalId} and {HostCount} host(s) above it.",
                terminalId, hostCount);
        }

        /// <summary>
        /// MULTI-MERCHANT (S5.2 / ADR-009). Evict the box above every terminal just evicted.
        ///
        /// <para>
        /// <b>Why invalidation has to fan UP.</b> Before multi-merchant, every cached entry belonged to
        /// exactly one terminal and evicting that terminal was the whole job. A box's configuration is
        /// now <i>assembled from</i> the entries of the merchants on it, so a change to a merchant
        /// changes what the box is served. ADR-009 calls this out as the one genuinely new failure mode
        /// in the design, and this method is where it is answered.
        /// </para>
        ///
        /// <para>
        /// The composed payload itself is not cached, so what actually goes stale is the merchant's own
        /// row — which the caller has already evicted. Evicting the box as well is not redundant
        /// insurance: it is the invariant "everything the box's answer is built from has been evicted"
        /// held at this one choke point, so a later change that DOES cache something under the host key
        /// inherits correct invalidation instead of quietly not having it.
        /// </para>
        ///
        /// <para>
        /// On a standalone fleet no row has a parent, the query returns nothing, and this is one extra
        /// read per invalidation and no extra eviction.
        /// </para>
        ///
        /// <para>
        /// <b>Why this step — and ONLY this step — is fail-soft.</b> The fan-up is the one part of
        /// invalidation that reads <c>Terminals.ParentTerminalId</c>, a column POSAuthentication's S2.2
        /// migration installs. On a database that has not had that migration applied yet the query hard
        /// fails ("no such column"), and letting it out of here would make every config change throw and
        /// couple this service's deployment to POSAuthentication's — MerchantConfiguration could not be
        /// released first. Swallowing it removes that ordering constraint at the cost this class already
        /// accepts everywhere else: eviction is best-effort, and the 30-minute TTL on
        /// <c>TerminalConfigurationView:{id}</c> is the documented fallback for an eviction that is lost.
        /// A lost fan-up therefore means a box can serve a stale composed configuration for at most that
        /// TTL, which is strictly better than the whole invalidation — including the merchant's own,
        /// already-completed eviction — failing.
        /// </para>
        ///
        /// <para>
        /// The direct evictions in the callers are deliberately NOT wrapped: those are the primary job,
        /// they touch nothing that can be missing from the schema, and a failure there is a real cache
        /// outage the caller must see.
        /// </para>
        /// </summary>
        /// <returns>How many distinct hosts were evicted; 0 if the fan-up could not be performed.</returns>
        private async Task<int> FanUpToHostsAsync(IReadOnlyCollection<Guid> terminalIds)
        {
            if (terminalIds == null || terminalIds.Count == 0)
            {
                return 0;
            }

            try
            {
                var hostIds = await _terminalActorHierarchyRepository.GetHostTerminalIdsForAsync(terminalIds);

                if (hostIds == null || hostIds.Count == 0)
                {
                    return 0;
                }

                var evicted = 0;

                foreach (var hostId in hostIds)
                {
                    // A host is never itself hosted (the CHECK constraint makes a parented host
                    // unrepresentable), so there is no second level to walk and no cycle to guard against.
                    if (terminalIds.Contains(hostId))
                    {
                        continue;
                    }

                    await _cachedTerminalService.InvalidateCacheAsync(hostId);
                    evicted++;
                }

                return evicted;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Cache-invalidation fan-up to host terminals FAILED and was swallowed: the {Count} " +
                    "terminal(s) just evicted [{TerminalIds}] were not fanned up to the box(es) they stand " +
                    "on, so a host may serve a stale composed configuration until the 30-minute " +
                    "terminal-configuration TTL expires. The terminals' OWN entries were evicted normally. " +
                    "Most likely cause: this database has not had POSAuthentication's S2.2 migration " +
                    "applied, so Terminals.ParentTerminalId does not exist yet — MerchantConfiguration " +
                    "does not hard-fail on that, so the two services can be deployed in either order.",
                    terminalIds.Count,
                    FormatTerminalIdsForLog(terminalIds));

                return 0;
            }
        }

        /// <summary>
        /// The terminal ids of a failed fan-up, capped: the caller can be evicting an entire operator's
        /// fleet, and a warning line is a diagnostic aid, not a data dump.
        /// </summary>
        private static string FormatTerminalIdsForLog(IReadOnlyCollection<Guid> terminalIds)
        {
            const int maxLogged = 10;

            var listed = string.Join(", ", terminalIds.Take(maxLogged));

            return terminalIds.Count > maxLogged
                ? $"{listed}, +{terminalIds.Count - maxLogged} more"
                : listed;
        }
    }
}
