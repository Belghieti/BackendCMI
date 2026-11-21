using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public partial interface ITerminalTypesAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalTypeDto>> GetListAsync(GetTerminalTypesInput input);

        Task<TerminalTypeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalTypeDto> CreateAsync(TerminalTypeCreateDto input);

        Task<TerminalTypeDto> UpdateAsync(Guid id, TerminalTypeUpdateDto input);
    }
}