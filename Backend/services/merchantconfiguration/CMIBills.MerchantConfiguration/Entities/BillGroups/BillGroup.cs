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

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public abstract class BillGroupBase : FullAuditedEntity<int>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        public virtual Guid BillId { get; set; }

        [CanBeNull]
        public virtual string? BillCode { get; set; }

        [CanBeNull]
        public virtual string? BillerCode { get; set; }

        [CanBeNull]
        public virtual string? Name { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected BillGroupBase()
        {

        }

        public BillGroupBase(string code, Guid billId, bool isActive, string? billCode = null, string? billerCode = null, string? name = null)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");

            Check.NotNull(code, nameof(code));
            Code = code;
            BillId = billId;
            IsActive = isActive;
            BillCode = billCode;
            BillerCode = billerCode;
            Name = name;
        }

    }
}