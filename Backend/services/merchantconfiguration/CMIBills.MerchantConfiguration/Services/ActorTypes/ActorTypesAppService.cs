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
using CMIBills.MerchantConfiguration.ActorTypes;

namespace CMIBills.MerchantConfiguration.ActorTypes
{

    [Authorize(MerchantConfigurationPermissions.ActorTypes.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class ActorTypesAppServiceBase : ApplicationService
    {

        protected IActorTypeRepository _actorTypeRepository;
        protected ActorTypeManager _actorTypeManager;

        public ActorTypesAppServiceBase(IActorTypeRepository actorTypeRepository, ActorTypeManager actorTypeManager)
        {

            _actorTypeRepository = actorTypeRepository;
            _actorTypeManager = actorTypeManager;

        }

        public virtual async Task<PagedResultDto<ActorTypeDto>> GetListAsync(GetActorTypesInput input)
        {
            var totalCount = await _actorTypeRepository.GetCountAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive);
            var items = await _actorTypeRepository.GetListAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorTypeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<ActorType>, List<ActorTypeDto>>(items)
            };
        }

        public virtual async Task<ActorTypeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<ActorType, ActorTypeDto>(await _actorTypeRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.ActorTypes.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorTypeRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.ActorTypes.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorTypeDto> CreateAsync(ActorTypeCreateDto input)
        {

            var actorType = await _actorTypeManager.CreateAsync(
            input.Code, input.Label, input.Description, input.IsActive
            );

            return ObjectMapper.Map<ActorType, ActorTypeDto>(actorType);
        }

        [Authorize(MerchantConfigurationPermissions.ActorTypes.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorTypeDto> UpdateAsync(Guid id, ActorTypeUpdateDto input)
        {

            var actorType = await _actorTypeManager.UpdateAsync(
            id,
            input.Code, input.Label, input.Description, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<ActorType, ActorTypeDto>(actorType);
        }
    }
}