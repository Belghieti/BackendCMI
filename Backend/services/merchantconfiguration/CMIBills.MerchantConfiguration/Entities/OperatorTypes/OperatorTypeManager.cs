using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.OperatorTypes
{
    public abstract class OperatorTypeManagerBase : DomainService
    {
        protected IOperatorTypeRepository _operatorTypeRepository;

        public OperatorTypeManagerBase(IOperatorTypeRepository operatorTypeRepository)
        {
            _operatorTypeRepository = operatorTypeRepository;
        }

        public virtual async Task<OperatorType> CreateAsync(
        string code, string label, string description, bool isActive)
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), OperatorTypeConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), OperatorTypeConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var operatorType = new OperatorType(
             GuidGenerator.Create(),
             code, label, description, isActive
             );

            return await _operatorTypeRepository.InsertAsync(operatorType);
        }

        public virtual async Task<OperatorType> UpdateAsync(
            Guid id,
            string code, string label, string description, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), OperatorTypeConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), OperatorTypeConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var operatorType = await _operatorTypeRepository.GetAsync(id);

            operatorType.Code = code;
            operatorType.Label = label;
            operatorType.Description = description;
            operatorType.IsActive = isActive;

            operatorType.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _operatorTypeRepository.UpdateAsync(operatorType);
        }

    }
}