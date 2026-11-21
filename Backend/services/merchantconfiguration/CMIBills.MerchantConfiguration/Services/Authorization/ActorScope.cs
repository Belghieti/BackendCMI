using System;
using System.Collections.Generic;
using System.Linq;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <summary>
    /// The set of actor ids a caller is allowed to SEE when listing/reading an actor-scoped resource,
    /// or <see cref="IsUnrestricted"/> when the caller may see everything (super-admin / read-across).
    /// Resource-agnostic: the ids span every actor level (Operator, PDV, Terminal — and, once wired,
    /// Biller). Each resource applies it against its own actor foreign key (e.g. PDV filters
    /// <c>PointsOfService.ActorId ∈ ActorIds</c>); ids that are not of the resource's level simply never match.
    /// </summary>
    public sealed class ActorScope
    {
        /// <summary>See-everything scope (no id filter applied).</summary>
        public static ActorScope Unrestricted { get; } = new(unrestricted: true, Array.Empty<Guid>());

        /// <summary>Authenticated caller with no accessible actor — the query must yield nothing.</summary>
        public static ActorScope Empty { get; } = new(unrestricted: false, Array.Empty<Guid>());

        /// <summary>True when the caller may see everything; <see cref="ActorIds"/> is then irrelevant.</summary>
        public bool IsUnrestricted { get; }

        /// <summary>The concrete, de-duplicated actor ids the caller may see (empty when <see cref="IsEmpty"/>).</summary>
        public IReadOnlyCollection<Guid> ActorIds { get; }

        /// <summary>True for an authenticated-but-unscoped caller: not unrestricted and no accessible actor.</summary>
        public bool IsEmpty => !IsUnrestricted && ActorIds.Count == 0;

        private ActorScope(bool unrestricted, IReadOnlyCollection<Guid> actorIds)
        {
            IsUnrestricted = unrestricted;
            ActorIds = actorIds;
        }

        /// <summary>Build a bounded scope from a concrete id set (de-duplicated). Empty input yields <see cref="Empty"/>.</summary>
        public static ActorScope ForActors(IEnumerable<Guid> actorIds)
        {
            var list = actorIds.Distinct().ToList();
            return list.Count == 0 ? Empty : new ActorScope(unrestricted: false, list);
        }
    }
}
