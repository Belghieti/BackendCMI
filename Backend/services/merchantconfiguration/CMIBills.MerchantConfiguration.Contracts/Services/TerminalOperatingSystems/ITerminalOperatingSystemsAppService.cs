using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public partial interface ITerminalOperatingSystemsAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalOperatingSystemDto>> GetListAsync(GetTerminalOperatingSystemsInput input);

        Task<TerminalOperatingSystemDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalOperatingSystemDto> CreateAsync(TerminalOperatingSystemCreateDto input);

        Task<TerminalOperatingSystemDto> UpdateAsync(Guid id, TerminalOperatingSystemUpdateDto input);
    }
}