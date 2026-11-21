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

namespace CMIBills.MerchantConfiguration.TerminalStatuses
{
    public abstract class TerminalStatusBase : AuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        [NotNull]
        public virtual string Label { get; set; }

        [NotNull]
        public virtual string Description { get; set; }

        public virtual bool IsActive { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected TerminalStatusBase()
        {

        }

        public TerminalStatusBase(Guid id, string code, string label, string description, bool isActive)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(code, nameof(code));
            Check.Length(code, nameof(code), TerminalStatusConsts.CodeMaxLength, 0);
            Check.NotNull(label, nameof(label));
            Check.Length(label, nameof(label), TerminalStatusConsts.LabelMaxLength, 0);
            Check.NotNull(description, nameof(description));
            Code = code;
            Label = label;
            Description = description;
            IsActive = isActive;
        }

    }
}