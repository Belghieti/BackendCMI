using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.TerminalStatuses;

namespace CMIBills.MerchantConfiguration.TerminalStatuses
{

    [Authorize(MerchantConfigurationPermissions.TerminalStatuses.Default)]
    public abstract class TerminalStatusesAppServiceBase : ApplicationService
    {

        protected ITerminalStatusRepository _terminalStatusRepository;
        protected TerminalStatusManager _terminalStatusManager;

        public TerminalStatusesAppServiceBase(ITerminalStatusRepository terminalStatusRepository, TerminalStatusManager terminalStatusManager)
        {

            _terminalStatusRepository = terminalStatusRepository;
            _terminalStatusManager = terminalStatusManager;

        }

        public virtual async Task<PagedResultDto<TerminalStatusDto>> GetListAsync(GetTerminalStatusesInput input)
        {
            var totalCount = await _terminalStatusRepository.GetCountAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive);
            var items = await _terminalStatusRepository.GetListAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalStatusDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<TerminalStatus>, List<TerminalStatusDto>>(items)
            };
        }

        public virtual async Task<TerminalStatusDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<TerminalStatus, TerminalStatusDto>(await _terminalStatusRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.TerminalStatuses.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalStatusRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalStatuses.Create)]
        public virtual async Task<TerminalStatusDto> CreateAsync(TerminalStatusCreateDto input)
        {

            var terminalStatus = await _terminalStatusManager.CreateAsync(
            input.Code, input.Label, input.Description, input.IsActive
            );

            return ObjectMapper.Map<TerminalStatus, TerminalStatusDto>(terminalStatus);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalStatuses.Edit)]
        public virtual async Task<TerminalStatusDto> UpdateAsync(Guid id, TerminalStatusUpdateDto input)
        {

            var terminalStatus = await _terminalStatusManager.UpdateAsync(
            id,
            input.Code, input.Label, input.Description, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<TerminalStatus, TerminalStatusDto>(terminalStatus);
        }
    }
}