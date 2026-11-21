using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public partial interface ITerminalCapacitiesAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalCapacityDto>> GetListAsync(GetTerminalCapacitiesInput input);

        Task<TerminalCapacityDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalCapacityDto> CreateAsync(TerminalCapacityCreateDto input);

        Task<TerminalCapacityDto> UpdateAsync(Guid id, TerminalCapacityUpdateDto input);
    }
}