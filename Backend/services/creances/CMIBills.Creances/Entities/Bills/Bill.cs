using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.Creances.Bills
{
    public abstract class BillBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid BillerId { get; set; }

        [NotNull]
        public virtual string Reference { get; set; }

        [NotNull]
        public virtual string ExternalReference { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Description { get; set; }

        [NotNull]
        public virtual string Category { get; set; }

        [NotNull]
        public virtual string Currency { get; set; }

        [NotNull]
        public virtual string Priority { get; set; }

        [NotNull]
        public virtual string Status { get; set; }

        [NotNull]
        public virtual string FtouratiId { get; set; }

        public virtual DateTime SyncDate { get; set; }

        public virtual bool IsActive { get; set; }

        [NotNull]
        public virtual string Notes { get; set; }

        protected BillBase()
        {

        }

        public BillBase(Guid id, Guid billerId, string reference, string externalReference, string name, string description, string category, string currency, string priority, string status, string ftouratiId, DateTime syncDate, bool isActive, string notes)
        {

            Id = id;
            Check.NotNull(reference, nameof(reference));
            Check.Length(reference, nameof(reference), BillConsts.ReferenceMaxLength, 0);
            Check.NotNull(externalReference, nameof(externalReference));
            Check.Length(externalReference, nameof(externalReference), BillConsts.ExternalReferenceMaxLength, 0);
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), BillConsts.NameMaxLength, 0);
            Check.NotNull(description, nameof(description));
            Check.NotNull(category, nameof(category));
            Check.Length(category, nameof(category), BillConsts.CategoryMaxLength, 0);
            Check.NotNull(currency, nameof(currency));
            Check.Length(currency, nameof(currency), BillConsts.CurrencyMaxLength, 0);
            Check.NotNull(priority, nameof(priority));
            Check.Length(priority, nameof(priority), BillConsts.PriorityMaxLength, 0);
            Check.NotNull(status, nameof(status));
            Check.Length(status, nameof(status), BillConsts.StatusMaxLength, 0);
            Check.NotNull(ftouratiId, nameof(ftouratiId));
            Check.Length(ftouratiId, nameof(ftouratiId), BillConsts.FtouratiIdMaxLength, 0);
            Check.NotNull(notes, nameof(notes));
            BillerId = billerId;
            Reference = reference;
            ExternalReference = externalReference;
            Name = name;
            Description = description;
            Category = category;
            Currency = currency;
            Priority = priority;
            Status = status;
            FtouratiId = ftouratiId;
            SyncDate = syncDate;
            IsActive = isActive;
            Notes = notes;
        }

    }
}