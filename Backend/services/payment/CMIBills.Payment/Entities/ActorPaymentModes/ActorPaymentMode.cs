using CMIBills.Payment.Enums.Actors;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class ActorPaymentModeBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        public virtual int PaymentModeId { get; set; }

        public virtual bool IsEnabled { get; set; }

        public virtual ActorType ActorType { get; set; }

        public virtual Guid? ActorTypeId { get; set; }

        protected ActorPaymentModeBase()
        {

        }

        public ActorPaymentModeBase(Guid id, Guid actorId, int paymentModeId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null)
        {

            Id = id;
            ActorId = actorId;
            PaymentModeId = paymentModeId;
            IsEnabled = isEnabled;
            ActorType = actorType;
            ActorTypeId = actorTypeId;
        }

    }
}