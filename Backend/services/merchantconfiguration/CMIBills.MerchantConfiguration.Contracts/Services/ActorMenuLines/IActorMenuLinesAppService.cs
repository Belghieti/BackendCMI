using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public interface IActorMenuLinesAppService : IApplicationService
    {
        Task<PagedResultDto<ActorMenuLineDto>> GetListAsync(GetActorMenuLinesInput input);

        Task<ActorMenuLineDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorMenuLineDto> CreateAsync(ActorMenuLineCreateDto input);

        Task<ActorMenuLineDto> UpdateAsync(Guid id, ActorMenuLineUpdateDto input);
    }
}
