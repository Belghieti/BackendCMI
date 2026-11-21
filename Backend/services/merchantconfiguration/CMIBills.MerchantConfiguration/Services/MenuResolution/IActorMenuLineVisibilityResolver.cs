using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.MenuResolution
{
    public interface IActorMenuLineVisibilityResolver
    {
        /// <summary>
        /// Resolve visibility for each MenuLine id over the Terminal → PDV → Operator chain, applying
        /// per-line nearest-explicit-wins with an opt-out (visible-by-default) rule.
        /// </summary>
        Task<IReadOnlyDictionary<int, bool>> ResolveVisibilityAsync(
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId,
            IEnumerable<int> menuLineIds);

        /// <summary>Evict the cached override snapshot for a single actor (exact invalidation).</summary>
        Task InvalidateAsync(Guid actorId);
    }
}
