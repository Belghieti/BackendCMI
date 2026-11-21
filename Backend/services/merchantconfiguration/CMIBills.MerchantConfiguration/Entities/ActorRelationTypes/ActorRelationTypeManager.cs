using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public abstract class ActorRelationTypeManagerBase : DomainService
    {
        protected IActorRelationTypeRepository _actorRelationTypeRepository;

        public ActorRelationTypeManagerBase(IActorRelationTypeRepository actorRelationTypeRepository)
        {
            _actorRelationTypeRepository = actorRelationTypeRepository;
        }

        public virtual async Task<ActorRelationType> CreateAsync(
        string label, bool isActive, bool isBidirectional, string? code = null, string? description = null)
        {
            Check.NotNullOrWhiteSpace(label, nameof(label));

            var actorRelationType = new ActorRelationType(
             GuidGenerator.Create(),
             label, isActive, isBidirectional, code, description
             );

            return await _actorRelationTypeRepository.InsertAsync(actorRelationType);
        }

        public virtual async Task<ActorRelationType> UpdateAsync(
            Guid id,
            string label, bool isActive, bool isBidirectional, string? code = null, string? description = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(label, nameof(label));

            var actorRelationType = await _actorRelationTypeRepository.GetAsync(id);

            actorRelationType.Label = label;
            actorRelationType.IsActive = isActive;
            actorRelationType.IsBidirectional = isBidirectional;
            actorRelationType.Code = code;
            actorRelationType.Description = description;

            actorRelationType.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorRelationTypeRepository.UpdateAsync(actorRelationType);
        }

    }
}