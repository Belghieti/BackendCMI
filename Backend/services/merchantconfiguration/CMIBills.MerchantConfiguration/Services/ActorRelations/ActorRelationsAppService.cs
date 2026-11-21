using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.ActorRelations;

namespace CMIBills.MerchantConfiguration.ActorRelations
{

    [Authorize(MerchantConfigurationPermissions.ActorRelations.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class ActorRelationsAppServiceBase : ApplicationService
    {

        protected IActorRelationRepository _actorRelationRepository;
        protected ActorRelationManager _actorRelationManager;

        public ActorRelationsAppServiceBase(IActorRelationRepository actorRelationRepository, ActorRelationManager actorRelationManager)
        {

            _actorRelationRepository = actorRelationRepository;
            _actorRelationManager = actorRelationManager;

        }

        public virtual async Task<PagedResultDto<ActorRelationDto>> GetListAsync(GetActorRelationsInput input)
        {
            var totalCount = await _actorRelationRepository.GetCountAsync(input.FilterText, input.FromActorId, input.ToActorId, input.RelationTypeId, input.IsActive, input.ValidFromMin, input.ValidFromMax, input.ValidUntilMin, input.ValidUntilMax);
            var items = await _actorRelationRepository.GetListAsync(input.FilterText, input.FromActorId, input.ToActorId, input.RelationTypeId, input.IsActive, input.ValidFromMin, input.ValidFromMax, input.ValidUntilMin, input.ValidUntilMax, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorRelationDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<ActorRelation>, List<ActorRelationDto>>(items)
            };
        }

        public virtual async Task<ActorRelationDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<ActorRelation, ActorRelationDto>(await _actorRelationRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.ActorRelations.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorRelationRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.ActorRelations.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorRelationDto> CreateAsync(ActorRelationCreateDto input)
        {

            var actorRelation = await _actorRelationManager.CreateAsync(
            input.FromActorId, input.ToActorId, input.RelationTypeId, input.IsActive, input.ValidFrom, input.ValidUntil
            );

            return ObjectMapper.Map<ActorRelation, ActorRelationDto>(actorRelation);
        }

        [Authorize(MerchantConfigurationPermissions.ActorRelations.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorRelationDto> UpdateAsync(Guid id, ActorRelationUpdateDto input)
        {

            var actorRelation = await _actorRelationManager.UpdateAsync(
            id,
            input.FromActorId, input.ToActorId, input.RelationTypeId, input.IsActive, input.ValidFrom, input.ValidUntil, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<ActorRelation, ActorRelationDto>(actorRelation);
        }
    }
}