using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public partial interface IActorRelationTypesAppService : IApplicationService
    {

        Task<PagedResultDto<ActorRelationTypeDto>> GetListAsync(GetActorRelationTypesInput input);

        Task<ActorRelationTypeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorRelationTypeDto> CreateAsync(ActorRelationTypeCreateDto input);

        Task<ActorRelationTypeDto> UpdateAsync(Guid id, ActorRelationTypeUpdateDto input);
    }
}