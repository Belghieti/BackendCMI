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
using CMIBills.MerchantConfiguration.Actors;

namespace CMIBills.MerchantConfiguration.Actors
{
    
    [Authorize(MerchantConfigurationPermissions.Actors.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class ActorsAppServiceBase : ApplicationService
    {

        protected IActorRepository _actorRepository;
        protected ActorManager _actorManager;

        public ActorsAppServiceBase(IActorRepository actorRepository, ActorManager actorManager)
        {

            _actorRepository = actorRepository;
            _actorManager = actorManager;

        }

        public virtual async Task<PagedResultDto<ActorDto>> GetListAsync(GetActorsInput input)
        {
            var totalCount = await _actorRepository.GetCountAsync(input.FilterText, input.Name, input.Code, input.Description, input.IsActive, input.ActorTypeId);
            var items = await _actorRepository.GetListAsync(input.FilterText, input.Name, input.Code, input.Description, input.IsActive, input.ActorTypeId, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Actor>, List<ActorDto>>(items)
            };
        }

        public virtual async Task<ActorDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Actor, ActorDto>(await _actorRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.Actors.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.Actors.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorDto> CreateAsync(ActorCreateDto input)
        {

            var actor = await _actorManager.CreateAsync(
            input.Name, input.Code, input.Description, input.IsActive, input.ActorTypeId
            );

            return ObjectMapper.Map<Actor, ActorDto>(actor);
        }

        [Authorize(MerchantConfigurationPermissions.Actors.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorDto> UpdateAsync(Guid id, ActorUpdateDto input)
        {

            var actor = await _actorManager.UpdateAsync(
            id,
            input.Name, input.Code, input.Description, input.IsActive, input.ActorTypeId, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Actor, ActorDto>(actor);
        }
    }
}