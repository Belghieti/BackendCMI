using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using CMIBills.MerchantConfiguration.FormLines;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class FormBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        [CanBeNull]
        public virtual string? Title { get; set; }

        [CanBeNull]
        public virtual string? Description { get; set; }

        public virtual Guid? BillId { get; set; }

        public virtual FormType? FormType { get; set; }

        public virtual int Version { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual Layout? Layout { get; set; }

        [CanBeNull]
        public virtual string? SubmitButtonText { get; set; }

        [CanBeNull]
        public virtual string? CancelButtonText { get; set; }

        public virtual bool ShowProgressBar { get; set; }

        [CanBeNull]
        public virtual string? SubmissionLimit { get; set; }

        public ICollection<FormLine> FormLines { get; private set; }

        protected FormBase()
        {

        }

        public FormBase(Guid id, string name, string code, int version, bool isActive, bool showProgressBar, string? title = null, string? description = null, Guid? billId = null, FormType? formType = null, Layout? layout = null, string? submitButtonText = null, string? cancelButtonText = null, string? submissionLimit = null)
        {

            Id = id;
            Check.NotNull(name, nameof(name));
            Check.NotNull(code, nameof(code));
            Name = name;
            Code = code;
            Version = version;
            IsActive = isActive;
            ShowProgressBar = showProgressBar;
            Title = title;
            Description = description;
            BillId = billId;
            FormType = formType;
            Layout = layout;
            SubmitButtonText = submitButtonText;
            CancelButtonText = cancelButtonText;
            SubmissionLimit = submissionLimit;
            FormLines = new Collection<FormLine>();
        }

    }
}