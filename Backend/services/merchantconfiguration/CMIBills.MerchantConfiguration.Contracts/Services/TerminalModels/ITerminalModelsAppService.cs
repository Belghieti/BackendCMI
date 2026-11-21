using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public partial interface ITerminalModelsAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalModelDto>> GetListAsync(GetTerminalModelsInput input);

        Task<TerminalModelDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalModelDto> CreateAsync(TerminalModelCreateDto input);

        Task<TerminalModelDto> UpdateAsync(Guid id, TerminalModelUpdateDto input);
    }
}