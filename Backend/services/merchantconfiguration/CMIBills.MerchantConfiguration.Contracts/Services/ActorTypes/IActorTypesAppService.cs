using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public partial interface IActorTypesAppService : IApplicationService
    {

        Task<PagedResultDto<ActorTypeDto>> GetListAsync(GetActorTypesInput input);

        Task<ActorTypeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorTypeDto> CreateAsync(ActorTypeCreateDto input);

        Task<ActorTypeDto> UpdateAsync(Guid id, ActorTypeUpdateDto input);
    }
}