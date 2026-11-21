using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public abstract class FormLineBase : FullAuditedEntity<int>, IMultiTenant
    {
        public virtual Guid FormId { get; set; }

        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Label { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        public virtual FieldType FieldType { get; set; }

        public virtual bool IsRequired { get; set; }

        [CanBeNull]
        public virtual string? Placeholder { get; set; }

        public virtual int Order { get; set; }

        [CanBeNull]
        public virtual string? DefaultValue { get; set; }

        [CanBeNull]
        public virtual string? HelpText { get; set; }

        public virtual bool IsVisible { get; set; }

        public virtual bool IsActive { get; set; }

        [CanBeNull]
        public virtual string? Icon { get; set; }

        public virtual bool IsReadOnly { get; set; }

        public virtual int MaxLength { get; set; }

        public virtual int MinLength { get; set; }

        public virtual decimal MaxValue { get; set; }

        public virtual decimal MinValue { get; set; }

        public virtual decimal Step { get; set; }

        [CanBeNull]
        public virtual string? Regex { get; set; }

        [CanBeNull]
        public virtual string? OptionsJson { get; set; }

        [CanBeNull]
        public virtual string? OptionsUrl { get; set; }

        public virtual StorageType StorageType { get; set; }

        [CanBeNull]
        public virtual string? SystemKey { get; set; }

        public virtual bool IsInfoToShow { get; set; }

        protected FormLineBase()
        {

        }

        public FormLineBase(Guid formId, string label, string name, FieldType fieldType, bool isRequired, int order, bool isVisible, bool isActive, bool isReadOnly, int maxLength, int minLength, decimal maxValue, decimal minValue, decimal step, StorageType storageType, bool isInfoToShow, string? placeholder = null, string? defaultValue = null, string? helpText = null, string? icon = null, string? regex = null, string? optionsJson = null, string? optionsUrl = null, string? systemKey = null)
        {

            Check.NotNull(label, nameof(label));
            Check.NotNull(name, nameof(name));
            FormId = formId;
            Label = label;
            Name = name;
            FieldType = fieldType;
            IsRequired = isRequired;
            Order = order;
            IsVisible = isVisible;
            IsActive = isActive;
            IsReadOnly = isReadOnly;
            MaxLength = maxLength;
            MinLength = minLength;
            MaxValue = maxValue;
            MinValue = minValue;
            Step = step;
            StorageType = storageType;
            IsInfoToShow = isInfoToShow;
            Placeholder = placeholder;
            DefaultValue = defaultValue;
            HelpText = helpText;
            Icon = icon;
            Regex = regex;
            OptionsJson = optionsJson;
            OptionsUrl = optionsUrl;
            SystemKey = systemKey;
        }

    }
}