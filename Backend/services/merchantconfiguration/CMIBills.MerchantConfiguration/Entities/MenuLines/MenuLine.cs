using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public abstract class MenuLineBase : FullAuditedAggregateRoot<int>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        [NotNull]
        public virtual string DisplayName { get; set; }

        [CanBeNull]
        public virtual string? Icon { get; set; }

        public virtual int Order { get; set; }

        [CanBeNull]
        public virtual string? Route { get; set; }

        [CanBeNull]
        public virtual string? PermissionName { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual bool IsGroup { get; set; }

        public virtual int? ParentId { get; set; }

        /// <summary>
        /// Optional payment-mode gate. NULL = not a mode line (no mode gate). Valid non-null values
        /// are the payment mode codes TPE_PUSH / EXTRACTIVE / DECLARATIVE (validated in the manager).
        /// </summary>
        [CanBeNull]
        public virtual string? PaymentModeCode { get; set; }

        protected MenuLineBase()
        {

        }

        public MenuLineBase(string name, string code, string displayName, int order, bool isActive, bool isGroup, string? icon = null, string? route = null, string? permissionName = null, int? parentId = null, string? paymentModeCode = null)
        {

            Check.NotNull(name, nameof(name));
            Check.NotNull(code, nameof(code));
            Check.NotNull(displayName, nameof(displayName));
            Name = name;
            Code = code;
            DisplayName = displayName;
            Order = order;
            IsActive = isActive;
            IsGroup = isGroup;
            Icon = icon;
            Route = route;
            PermissionName = permissionName;
            ParentId = parentId;
            PaymentModeCode = paymentModeCode;
        }

    }
}