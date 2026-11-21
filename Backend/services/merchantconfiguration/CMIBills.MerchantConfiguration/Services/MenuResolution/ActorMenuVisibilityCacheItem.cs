using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Services.MenuResolution
{
    /// <summary>
    /// Cached per-actor snapshot of the sparse ActorMenuLine override rows (MenuLineId -> IsEnabled).
    /// Cached PER ACTOR (mirroring the ActorMenuLine write grain) so invalidation on a backoffice
    /// write is exact — only the changed actor's key is evicted.
    /// </summary>
    public class ActorMenuVisibilityCacheItem
    {
        /// <summary>True when the actor has at least one explicit override row.</summary>
        public bool HasAnyOverride { get; set; }

        /// <summary>Explicit overrides for this actor: MenuLineId -> IsEnabled.</summary>
        public Dictionary<int, bool> Overrides { get; set; } = new();
    }
}
