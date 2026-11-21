using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TerminalStatuses
{
    public partial interface ITerminalStatusesAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalStatusDto>> GetListAsync(GetTerminalStatusesInput input);

        Task<TerminalStatusDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalStatusDto> CreateAsync(TerminalStatusCreateDto input);

        Task<TerminalStatusDto> UpdateAsync(Guid id, TerminalStatusUpdateDto input);
    }
}