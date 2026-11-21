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

namespace CMIBills.Payment.PaymentModes
{
    public abstract class PaymentModeBase : FullAuditedEntity<int>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        [CanBeNull]
        public virtual string? Name { get; set; }

        [CanBeNull]
        public virtual string? Description { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected PaymentModeBase()
        {

        }

        public PaymentModeBase(string code, bool isActive, string? name = null, string? description = null)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");

            Check.NotNull(code, nameof(code));
            Code = code;
            IsActive = isActive;
            Name = name;
            Description = description;
        }

    }
}