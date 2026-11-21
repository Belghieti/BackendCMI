using System;

namespace CMIBills.Payment.Entities.Authorization
{
    /// <summary>
    /// Read-only, keyless projection over the physical "PointsOfServices" table (owned by the
    /// MerchantConfiguration service but co-located in the same PostgreSQL database Payment shares).
    /// Payment does NOT own this table, so this entity is mapped read-only and excluded from migrations.
    /// It exposes only the two actor ids needed to walk PDV ancestry / descendants for actor-scoping:
    ///   - ActorId        => the PDV's own actor id
    ///   - ParentActorId  => the owning Operator actor id (nullable)
    /// </summary>
    public class PointsOfServiceRef
    {
        public Guid ActorId { get; set; }

        public Guid? ParentActorId { get; set; }
    }
}
