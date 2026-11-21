using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Payment.Data.Authorization
{
    /// <summary>
    /// Resolved Terminal -> PDV -> Operator actor ids for a terminal. Any level may be
    /// <c>null</c> if the terminal row could not be located.
    /// </summary>
    public record TerminalActorHierarchy(Guid? TerminalActorId, Guid? PdvActorId, Guid? OperatorActorId);

    /// <summary>
    /// The self + parent actor ids of a PDV row, or <c>null</c> when the actor is not a PDV.
    /// </summary>
    public record PdvAncestry(Guid ActorId, Guid? ParentActorId);

    /// <summary>
    /// Thin, read-only access over the shared "Terminals" / "PointsOfServices" tables (via the keyless
    /// <c>TerminalHierarchyRef</c> / <c>PointsOfServiceRef</c> projections) exposing exactly the queries the
    /// actor-scoping resolvers need. Payment owns none of these tables; this is a read-only probe used only
    /// to walk the actor hierarchy up (ancestry) and down (descendants) for W4 scoping.
    /// </summary>
    public interface IActorHierarchyReadRepository : ITransientDependency
    {
        /// <summary>
        /// Terminal internal ids (== terminal actor ids) whose Terminal/PDV/Operator chain includes the
        /// given actor id. Operator anchor -> all its terminals; PDV anchor -> its terminals; Terminal -> itself.
        /// </summary>
        Task<List<Guid>> GetTerminalIdsByActorAsync(Guid actorId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolve the (terminal, pdv, operator) actor ids for a terminal by its internal id
        /// (Terminals.Id == terminal actor id). All-null triple when the terminal row is absent.
        /// </summary>
        Task<TerminalActorHierarchy> GetTerminalHierarchyAsync(Guid terminalInternalId, CancellationToken cancellationToken = default);

        /// <summary>Child PDV actor ids whose ParentActorId == the given anchor (an Operator anchor -> its PDVs).</summary>
        Task<List<Guid>> GetChildPdvActorIdsByParentAsync(Guid parentActorId, CancellationToken cancellationToken = default);

        /// <summary>The PDV row (self + parent operator) for the given actor id, or null when the actor is not a PDV.</summary>
        Task<PdvAncestry?> GetPdvAncestryByActorIdAsync(Guid actorId, CancellationToken cancellationToken = default);

        /// <summary>
        /// MULTI-MERCHANT (E6/S6.4). The merchants standing on one box: the non-deleted terminal ids whose
        /// <c>ParentTerminalId</c> is <paramref name="hostTerminalId"/>. Empty for every terminal in the
        /// standalone fleet, which is what makes the widened read scope a no-op for them.
        /// </summary>
        Task<List<Guid>> GetHostedTerminalIdsAsync(Guid hostTerminalId, CancellationToken cancellationToken = default);
    }
}
