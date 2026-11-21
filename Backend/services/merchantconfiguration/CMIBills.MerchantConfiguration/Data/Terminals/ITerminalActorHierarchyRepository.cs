using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace CMIBills.MerchantConfiguration.Data.Terminals
{
    /// <summary>
    /// Resolved Terminal → PDV → Operator actor ids for a terminal. Any level may be
    /// <c>null</c> if the terminal row could not be found.
    /// </summary>
    public record TerminalActorHierarchy(Guid? TerminalActorId, Guid? PdvActorId, Guid? OperatorActorId);

    /// <summary>
    /// Read-only access over the shared "Terminals" table for menu-visibility resolution and for the
    /// LOCAL terminal-config cache invalidation this feature owns.
    /// </summary>
    public interface ITerminalActorHierarchyRepository : ITransientDependency
    {
        /// <summary>Resolve the (terminal, pdv, operator) actor ids for a terminal by its internal id.</summary>
        Task<TerminalActorHierarchy> GetHierarchyAsync(Guid terminalInternalId, CancellationToken cancellationToken = default);

        /// <summary>All (non-deleted) terminal internal ids — used for coarse "evict everything" invalidation.</summary>
        Task<List<Guid>> GetAllTerminalIdsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Terminal internal ids whose Terminal/PDV/Operator chain includes the given actor id
        /// (terminal actor, pdv actor, or operator actor) — used for exact per-actor invalidation.
        /// </summary>
        Task<List<Guid>> GetTerminalIdsByActorAsync(Guid actorId, CancellationToken cancellationToken = default);

        /// <summary>
        /// MULTI-MERCHANT (S5.1). The merchants standing on one box: the non-deleted terminal ids whose
        /// <c>ParentTerminalId</c> is <paramref name="hostId"/>, oldest first.
        ///
        /// <para>
        /// Ordered by <c>CreationTime</c> then <c>Id</c> so the composed configuration's <c>hosted</c>
        /// array has a stable order across requests — an unordered array would make two identical
        /// reads differ and turn every golden-master comparison into a coin toss.
        /// </para>
        ///
        /// <para>
        /// The result is deliberately NOT cached: attaching or detaching a merchant must show up on the
        /// box's very next read, and the per-row view entries it drives are individually cached anyway.
        /// </para>
        /// </summary>
        Task<List<Guid>> GetHostedTerminalIdsAsync(Guid hostId, CancellationToken cancellationToken = default);

        /// <summary>
        /// MULTI-MERCHANT (S5.2). The boxes that the given terminals stand on — the distinct non-null
        /// <c>ParentTerminalId</c> values among them. Used to fan cache invalidation UP: evicting a
        /// merchant must also evict the box whose composed configuration is assembled from it.
        ///
        /// <para>
        /// Batched rather than one lookup per terminal because the caller can be evicting every terminal
        /// under an operator, and a per-row round trip would turn one config change into hundreds.
        /// A standalone fleet returns an empty list, which is the whole no-op.
        /// </para>
        /// </summary>
        Task<List<Guid>> GetHostTerminalIdsForAsync(IReadOnlyCollection<Guid> terminalIds, CancellationToken cancellationToken = default);
    }
}
