using System;

namespace CMIBills.MerchantConfiguration.Entities.Terminals
{
    /// <summary>
    /// Read-only, keyless projection over the physical "Terminals" table (owned by the POSAuthentication
    /// service but co-located in the same PostgreSQL database — the same table vw_terminal_configuration2
    /// already joins). MerchantConfiguration does NOT own this table, so this entity is mapped read-only
    /// and excluded from migrations. It exposes only the ids needed to walk the
    /// Terminal → PDV → Operator hierarchy for menu-visibility resolution, plus the multi-merchant
    /// parent link:
    ///   - ActorId          => the terminal's own actor id
    ///   - PdvId            => the PDV actor id (== PointsOfServices.ActorId), NULL on a Host
    ///   - ParentActorId    => the operator actor id (== Operators.ActorId)
    ///   - ParentTerminalId => the host this row stands on, NULL unless it is Hosted
    /// </summary>
    public class TerminalHierarchyRef
    {
        public Guid Id { get; set; }

        public Guid ActorId { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (S5.1 / ADR-004). Nullable, because the column became nullable in S2.2: a
        /// Host bills for nobody and says so with a null PDV. Reading it into a non-nullable
        /// <see cref="Guid"/> would throw on the first box the hierarchy is resolved for, which is
        /// exactly the row the composed host configuration is built from.
        /// </summary>
        public Guid? PdvId { get; set; }

        public Guid ParentActorId { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (S5.1 / ADR-007). The host this row is hosted on, or null.
        ///
        /// <para>
        /// MerchantConfiguration only ever READS it: to list the merchants standing on a box when it
        /// composes the host configuration, and to fan cache invalidation UP from a merchant to its
        /// box (S5.2). POSAuthentication remains the only writer.
        /// </para>
        /// </summary>
        public Guid? ParentTerminalId { get; set; }

        public bool IsDeleted { get; set; }
    }
}
