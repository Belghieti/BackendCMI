using CMIBills.MerchantConfiguration.Enums;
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

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid ActorId { get; set; }

        public virtual Guid PaymentMethodId { get; set; }

        public virtual bool IsEnabled { get; set; }

        [NotNull]
        public virtual string Configuration { get; set; }

        public virtual decimal FeesOverride { get; set; }

        [NotNull]
        public virtual string LimitsOverride { get; set; }

        public virtual PaymentFlowType? SupportedFlows { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected ActorPaymentMethodBase()
        {

        }

        public ActorPaymentMethodBase(Guid id, Guid actorId, Guid paymentMethodId, bool isEnabled, string configuration, decimal feesOverride, string limitsOverride, PaymentFlowType? supportedFlows = null)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(configuration, nameof(configuration));
            Check.NotNull(limitsOverride, nameof(limitsOverride));
            ActorId = actorId;
            PaymentMethodId = paymentMethodId;
            IsEnabled = isEnabled;
            Configuration = configuration;
            FeesOverride = feesOverride;
            LimitsOverride = limitsOverride;
            SupportedFlows = supportedFlows;
        }

    }
}