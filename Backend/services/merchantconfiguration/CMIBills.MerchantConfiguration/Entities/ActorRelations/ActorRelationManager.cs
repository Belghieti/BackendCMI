using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public abstract class ActorRelationManagerBase : DomainService
    {
        protected IActorRelationRepository _actorRelationRepository;

        public ActorRelationManagerBase(IActorRelationRepository actorRelationRepository)
        {
            _actorRelationRepository = actorRelationRepository;
        }

        public virtual async Task<ActorRelation> CreateAsync(
        Guid fromActorId, Guid toActorId, Guid relationTypeId, bool isActive, DateTime validFrom, DateTime validUntil)
        {
            Check.NotNull(validFrom, nameof(validFrom));
            Check.NotNull(validUntil, nameof(validUntil));

            var actorRelation = new ActorRelation(
             GuidGenerator.Create(),
             fromActorId, toActorId, relationTypeId, isActive, validFrom, validUntil
             );

            return await _actorRelationRepository.InsertAsync(actorRelation);
        }

        public virtual async Task<ActorRelation> UpdateAsync(
            Guid id,
            Guid fromActorId, Guid toActorId, Guid relationTypeId, bool isActive, DateTime validFrom, DateTime validUntil, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNull(validFrom, nameof(validFrom));
            Check.NotNull(validUntil, nameof(validUntil));

            var actorRelation = await _actorRelationRepository.GetAsync(id);

            actorRelation.FromActorId = fromActorId;
            actorRelation.ToActorId = toActorId;
            actorRelation.RelationTypeId = relationTypeId;
            actorRelation.IsActive = isActive;
            actorRelation.ValidFrom = validFrom;
            actorRelation.ValidUntil = validUntil;

            actorRelation.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorRelationRepository.UpdateAsync(actorRelation);
        }

    }
}