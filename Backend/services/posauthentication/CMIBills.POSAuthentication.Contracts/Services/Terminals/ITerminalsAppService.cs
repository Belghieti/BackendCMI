using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.POSAuthentication.Terminals
{
    public partial interface ITerminalsAppService : IApplicationService
    {

        Task<PagedResultDto<TerminalDto>> GetListAsync(GetTerminalsInput input);

        Task<TerminalDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<TerminalDto> CreateAsync(TerminalCreateDto input);

        Task<TerminalDto> UpdateAsync(Guid id, TerminalUpdateDto input);

        
    }
}