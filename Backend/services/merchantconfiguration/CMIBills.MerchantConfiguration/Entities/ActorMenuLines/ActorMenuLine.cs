using CMIBills.MerchantConfiguration.Enums;
using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    /// <summary>
    /// Per-actor menu-line visibility override. SPARSE table: only rows that OVERRIDE the default
    /// (opt-out => visible) are stored. Storage shape mirrors ActorPaymentMode / ActorPaymentMethod
    /// (ActorId + typed target id + IsEnabled + ActorType/ActorTypeId), so the same Terminal → PDV →
    /// Operator nearest-explicit-wins resolution applies per MenuLine.
    /// </summary>
    public abstract class ActorMenuLineBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        public virtual int MenuLineId { get; set; }

        public virtual bool IsEnabled { get; set; }

        public virtual ActorType ActorType { get; set; }

        public virtual Guid? ActorTypeId { get; set; }

        protected ActorMenuLineBase()
        {

        }

        public ActorMenuLineBase(Guid id, Guid actorId, int menuLineId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null)
        {
            Id = id;
            ActorId = actorId;
            MenuLineId = menuLineId;
            IsEnabled = isEnabled;
            ActorType = actorType;
            ActorTypeId = actorTypeId;
        }
    }
}
