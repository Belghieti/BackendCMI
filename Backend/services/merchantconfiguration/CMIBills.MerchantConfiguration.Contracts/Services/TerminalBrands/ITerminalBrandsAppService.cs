using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public partial interface ITerminalBrandsAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalBrandDto>> GetListAsync(GetTerminalBrandsInput input);

        Task<TerminalBrandDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalBrandDto> CreateAsync(TerminalBrandCreateDto input);

        Task<TerminalBrandDto> UpdateAsync(Guid id, TerminalBrandUpdateDto input);
    }
}