using System;

namespace CMIBills.Payment.Entities.Authorization
{
    /// <summary>
    /// Read-only, keyless projection over the physical "Terminals" table (owned by the POSAuthentication
    /// service but co-located in the same PostgreSQL database that Payment and MerchantConfiguration share).
    /// Payment does NOT own this table, so this entity is mapped read-only and excluded from migrations.
    /// It exposes only the three actor ids needed to walk the Terminal -> PDV -> Operator hierarchy for
    /// actor-scoping resolution (same recipe MerchantConfiguration uses):
    ///   - ActorId          => the terminal's own actor id
    ///   - PdvId            => the PDV actor id (== PointsOfServices.ActorId), NULL on a Host
    ///   - ParentActorId    => the operator actor id (== Operators.ActorId)
    ///   - ParentTerminalId => the host this row stands on, NULL unless it is Hosted
    /// The invariant this relies on: Terminals.Id == the terminal's actor id.
    /// </summary>
    public class TerminalHierarchyRef
    {
        public Guid Id { get; set; }

        public Guid ActorId { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (E6/S6.4, ADR-004). Nullable, because the column became nullable in S2.2: a
        /// Host bills for nobody and says so with a null PDV. Reading it into a non-nullable
        /// <see cref="Guid"/> would throw the moment a box's own hierarchy was resolved — which is
        /// exactly what happens when a box authenticates and reads a payment.
        /// </summary>
        public Guid? PdvId { get; set; }

        public Guid ParentActorId { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (E6/S6.4, ADR-007). The host this row stands on, or null.
        ///
        /// <para>
        /// Payment only ever READS it, to widen a box's read scope to the merchants standing on it.
        /// POSAuthentication remains the only writer.
        /// </para>
        /// </summary>
        public Guid? ParentTerminalId { get; set; }

        public bool IsDeleted { get; set; }
    }
}
