using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public partial interface IFatouratiSystemKeysAppService : IApplicationService
    {
        Task<PagedResultDto<FatouratiSystemKeyDto>> GetListAsync(GetFatouratiSystemKeysInput input);

        Task<FatouratiSystemKeyDto> GetAsync(Guid id);

        Task<FatouratiSystemKeyDto> CreateAsync(FatouratiSystemKeyCreateDto input);

        Task<FatouratiSystemKeyDto> UpdateAsync(Guid id, FatouratiSystemKeyUpdateDto input);

        Task DeleteAsync(Guid id);
    }
}
