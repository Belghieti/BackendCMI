using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Actors
{
    public partial interface IActorsAppService : IApplicationService
    {

        Task<PagedResultDto<ActorDto>> GetListAsync(GetActorsInput input);

        Task<ActorDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorDto> CreateAsync(ActorCreateDto input);

        Task<ActorDto> UpdateAsync(Guid id, ActorUpdateDto input);
    }
}