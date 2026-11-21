using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.PdvTypes
{
    public abstract class PdvTypeManagerBase : DomainService
    {
        protected IPdvTypeRepository _pdvTypeRepository;

        public PdvTypeManagerBase(IPdvTypeRepository pdvTypeRepository)
        {
            _pdvTypeRepository = pdvTypeRepository;
        }

        public virtual async Task<PdvType> CreateAsync(
        string code, string label, string description, bool isActive)
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), PdvTypeConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), PdvTypeConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var pdvType = new PdvType(
             GuidGenerator.Create(),
             code, label, description, isActive
             );

            return await _pdvTypeRepository.InsertAsync(pdvType);
        }

        public virtual async Task<PdvType> UpdateAsync(
            Guid id,
            string code, string label, string description, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), PdvTypeConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), PdvTypeConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var pdvType = await _pdvTypeRepository.GetAsync(id);

            pdvType.Code = code;
            pdvType.Label = label;
            pdvType.Description = description;
            pdvType.IsActive = isActive;

            pdvType.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _pdvTypeRepository.UpdateAsync(pdvType);
        }

    }
}