using CMIBills.Payment.Enums.Payments;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

using Volo.Abp;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        public virtual Guid PaymentMethodId { get; set; }

        public virtual bool IsEnabled { get; set; }

        [CanBeNull]
        public virtual string? Configuration { get; set; }

        public virtual decimal FeesOverride { get; set; }

        [CanBeNull]
        public virtual string? LimitsOverride { get; set; }

        public virtual PaymentFlowType? SupportedPaymentFlows { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected ActorPaymentMethodBase()
        {

        }

        public ActorPaymentMethodBase(Guid id, Guid actorId, Guid paymentMethodId, bool isEnabled, decimal feesOverride, string? configuration = null, string? limitsOverride = null, PaymentFlowType? supportedPaymentFlows = null)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            ActorId = actorId;
            PaymentMethodId = paymentMethodId;
            IsEnabled = isEnabled;
            FeesOverride = feesOverride;
            Configuration = configuration;
            LimitsOverride = limitsOverride;
            SupportedPaymentFlows = supportedPaymentFlows;
        }

    }
}