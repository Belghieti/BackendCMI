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
using CMIBills.MerchantConfiguration.ActorRelationTypes;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{

    [Authorize(MerchantConfigurationPermissions.ActorRelationTypes.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class ActorRelationTypesAppServiceBase : ApplicationService
    {

        protected IActorRelationTypeRepository _actorRelationTypeRepository;
        protected ActorRelationTypeManager _actorRelationTypeManager;

        public ActorRelationTypesAppServiceBase(IActorRelationTypeRepository actorRelationTypeRepository, ActorRelationTypeManager actorRelationTypeManager)
        {

            _actorRelationTypeRepository = actorRelationTypeRepository;
            _actorRelationTypeManager = actorRelationTypeManager;

        }

        public virtual async Task<PagedResultDto<ActorRelationTypeDto>> GetListAsync(GetActorRelationTypesInput input)
        {
            var totalCount = await _actorRelationTypeRepository.GetCountAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive, input.IsBidirectional);
            var items = await _actorRelationTypeRepository.GetListAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive, input.IsBidirectional, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorRelationTypeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<ActorRelationType>, List<ActorRelationTypeDto>>(items)
            };
        }

        public virtual async Task<ActorRelationTypeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<ActorRelationType, ActorRelationTypeDto>(await _actorRelationTypeRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.ActorRelationTypes.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorRelationTypeRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.ActorRelationTypes.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorRelationTypeDto> CreateAsync(ActorRelationTypeCreateDto input)
        {

            var actorRelationType = await _actorRelationTypeManager.CreateAsync(
            input.Label, input.IsActive, input.IsBidirectional, input.Code, input.Description
            );

            return ObjectMapper.Map<ActorRelationType, ActorRelationTypeDto>(actorRelationType);
        }

        [Authorize(MerchantConfigurationPermissions.ActorRelationTypes.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorRelationTypeDto> UpdateAsync(Guid id, ActorRelationTypeUpdateDto input)
        {

            var actorRelationType = await _actorRelationTypeManager.UpdateAsync(
            id,
            input.Label, input.IsActive, input.IsBidirectional, input.Code, input.Description, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<ActorRelationType, ActorRelationTypeDto>(actorRelationType);
        }
    }
}