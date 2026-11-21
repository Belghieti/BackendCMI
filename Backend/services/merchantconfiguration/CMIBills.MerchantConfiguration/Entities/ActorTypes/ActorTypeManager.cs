using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public abstract class ActorTypeManagerBase : DomainService
    {
        protected IActorTypeRepository _actorTypeRepository;

        public ActorTypeManagerBase(IActorTypeRepository actorTypeRepository)
        {
            _actorTypeRepository = actorTypeRepository;
        }

        public virtual async Task<ActorType> CreateAsync(
        string code, string label, string description, bool isActive)
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), ActorTypeConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), ActorTypeConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var actorType = new ActorType(
             GuidGenerator.Create(),
             code, label, description, isActive
             );

            return await _actorTypeRepository.InsertAsync(actorType);
        }

        public virtual async Task<ActorType> UpdateAsync(
            Guid id,
            string code, string label, string description, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), ActorTypeConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), ActorTypeConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var actorType = await _actorTypeRepository.GetAsync(id);

            actorType.Code = code;
            actorType.Label = label;
            actorType.Description = description;
            actorType.IsActive = isActive;

            actorType.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorTypeRepository.UpdateAsync(actorType);
        }

    }
}