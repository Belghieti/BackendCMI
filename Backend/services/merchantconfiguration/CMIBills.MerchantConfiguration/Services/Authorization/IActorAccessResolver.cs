using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>
    /// Which backoffice entity a CRUD route's <c>{id}</c> identifies, when that id is the ENTITY's own PK
    /// (not an actor id). The resolver loads the entity and extracts its actor id (Bill is two hops via Biller).
    /// </summary>
    public enum ActorEntityKind
    {
        None = 0,
        Operator = 1,
        Pdv = 2,
        Biller = 3,
        Bill = 4,

        // W3 list-scoping ④: the route's {id} is the entity's own PK; the resolver loads the row and returns
        // its direct ActorId (single-hop, exactly like Operator/Pdv/Biller). Used by the per-item GetAsync gate.
        ActorMenuLine = 5,
        UserActorAssignment = 6
    }

    /// <summary>
    /// Resolves an arbitrary actor's upward ancestry chain (self + PDV + Operator) so a caller's
    /// assigned anchors can be tested against it, WITHOUT the token ever enumerating descendants.
    ///
    /// The type is probed, not required from the caller, because the different endpoints hand us a
    /// bare actor id (a terminal, a PDV, or an operator ActorId) with no reliable type marker:
    ///   1. TERMINAL — a row in the Terminals projection whose Id == ActorId (this system's invariant);
    ///      chain = { terminalActorId, pdvActorId, operatorActorId }.
    ///   2. PDV       — a PointsOfService row found by ActorId; chain = { pdvActorId, parentOperatorActorId }.
    ///   3. OPERATOR  — neither of the above; treated as a hierarchy root; chain = { actorId }.
    ///
    /// "Access" is then simply: caller-anchors ∩ chain ≠ ∅. This is the anchor + resolve-at-check model
    /// (Azure-RBAC-style scope inheritance): membership is computed against data the service already owns,
    /// so the JWT stays small and never goes stale from descendant growth.
    /// </summary>
    public interface IActorAccessResolver
    {
        /// <summary>
        /// The set of actor ids that grant access to <paramref name="actorId"/> — itself plus each ancestor.
        /// Empty when the actor cannot be located (caller should treat empty as "deny").
        /// </summary>
        Task<IReadOnlyCollection<Guid>> ResolveAncestryChainAsync(Guid actorId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Load a backoffice entity by its own PK and return the actor id it belongs to (Bill → Biller → ActorId).
        /// Returns null when the entity does not exist (caller should let the endpoint return its own 404
        /// rather than deny — a missing entity is not an access decision).
        /// </summary>
        Task<Guid?> ResolveEntityActorIdAsync(ActorEntityKind kind, Guid entityId, CancellationToken cancellationToken = default);

        /// <summary>
        /// MULTI-MERCHANT (E8/S8.3). The terminals HOSTED ON <paramref name="hostTerminalId"/> — the
        /// merchants standing on that box. Deliberately a separate call from
        /// <see cref="ResolveAncestryChainAsync"/>: that one walks UP and its answer is what
        /// <c>SelfOnly</c> and <c>WithinChain</c> are defined in terms of, so widening it would change
        /// two rules that must not change. This walks DOWN exactly one level — a hosted row can never
        /// itself be a host, because a Host has no PDV and a Hosted row has one.
        /// Empty for a standalone terminal, which is every terminal today.
        /// </summary>
        Task<IReadOnlyCollection<Guid>> ResolveHostedTerminalIdsAsync(Guid hostTerminalId, CancellationToken cancellationToken = default);
    }
}
