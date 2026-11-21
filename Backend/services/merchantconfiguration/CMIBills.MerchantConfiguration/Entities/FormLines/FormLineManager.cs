using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public abstract class FormLineManagerBase : DomainService
    {
        protected IFormLineRepository _formLineRepository;

        public FormLineManagerBase(IFormLineRepository formLineRepository)
        {
            _formLineRepository = formLineRepository;
        }

        public virtual async Task<FormLine> CreateAsync(
        Guid formId, string label, string name, FieldType fieldType, bool isRequired, int order, bool isVisible, bool isActive, bool isReadOnly, int maxLength, int minLength, decimal maxValue, decimal minValue, decimal step, StorageType storageType, bool isInfoToShow, string? placeholder = null, string? defaultValue = null, string? helpText = null, string? icon = null, string? regex = null, string? optionsJson = null, string? optionsUrl = null, string? systemKey = null)
        {
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNull(fieldType, nameof(fieldType));
            Check.NotNull(storageType, nameof(storageType));

            var formLine = new FormLine(

             formId, label, name, fieldType, isRequired, order, isVisible, isActive, isReadOnly, maxLength, minLength, maxValue, minValue, step, storageType, isInfoToShow, placeholder, defaultValue, helpText, icon, regex, optionsJson, optionsUrl, systemKey
             );

            return await _formLineRepository.InsertAsync(formLine);
        }

        public virtual async Task<FormLine> UpdateAsync(
            int id,
            Guid formId, string label, string name, FieldType fieldType, bool isRequired, int order, bool isVisible, bool isActive, bool isReadOnly, int maxLength, int minLength, decimal maxValue, decimal minValue, decimal step, StorageType storageType, bool isInfoToShow, string? placeholder = null, string? defaultValue = null, string? helpText = null, string? icon = null, string? regex = null, string? optionsJson = null, string? optionsUrl = null, string? systemKey = null
        )
        {
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNull(fieldType, nameof(fieldType));
            Check.NotNull(storageType, nameof(storageType));

            var formLine = await _formLineRepository.GetAsync(id);

            formLine.FormId = formId;
            formLine.Label = label;
            formLine.Name = name;
            formLine.FieldType = fieldType;
            formLine.IsRequired = isRequired;
            formLine.Order = order;
            formLine.IsVisible = isVisible;
            formLine.IsActive = isActive;
            formLine.IsReadOnly = isReadOnly;
            formLine.MaxLength = maxLength;
            formLine.MinLength = minLength;
            formLine.MaxValue = maxValue;
            formLine.MinValue = minValue;
            formLine.Step = step;
            formLine.StorageType = storageType;
            formLine.IsInfoToShow = isInfoToShow;
            formLine.Placeholder = placeholder;
            formLine.DefaultValue = defaultValue;
            formLine.HelpText = helpText;
            formLine.Icon = icon;
            formLine.Regex = regex;
            formLine.OptionsJson = optionsJson;
            formLine.OptionsUrl = optionsUrl;
            formLine.SystemKey = systemKey;

            return await _formLineRepository.UpdateAsync(formLine);
        }

    }
}