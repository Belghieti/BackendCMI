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
using CMIBills.MerchantConfiguration.TerminalTypes;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{

    [Authorize(MerchantConfigurationPermissions.TerminalTypes.Default)]
    public abstract class TerminalTypesAppServiceBase : ApplicationService
    {

        protected ITerminalTypeRepository _terminalTypeRepository;
        protected TerminalTypeManager _terminalTypeManager;

        public TerminalTypesAppServiceBase(ITerminalTypeRepository terminalTypeRepository, TerminalTypeManager terminalTypeManager)
        {

            _terminalTypeRepository = terminalTypeRepository;
            _terminalTypeManager = terminalTypeManager;

        }

        public virtual async Task<PagedResultDto<TerminalTypeDto>> GetListAsync(GetTerminalTypesInput input)
        {
            var totalCount = await _terminalTypeRepository.GetCountAsync(input.FilterText, input.Name, input.Description, input.Category, input.SupportedOperations, input.SecurityFeatures, input.ConnectivityRequirements, input.PowerRequirements, input.EnvironmentalRequirements, input.ComplianceStandards, input.IsActive);
            var items = await _terminalTypeRepository.GetListAsync(input.FilterText, input.Name, input.Description, input.Category, input.SupportedOperations, input.SecurityFeatures, input.ConnectivityRequirements, input.PowerRequirements, input.EnvironmentalRequirements, input.ComplianceStandards, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalTypeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<TerminalType>, List<TerminalTypeDto>>(items)
            };
        }

        public virtual async Task<TerminalTypeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<TerminalType, TerminalTypeDto>(await _terminalTypeRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.TerminalTypes.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalTypeRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalTypes.Create)]
        public virtual async Task<TerminalTypeDto> CreateAsync(TerminalTypeCreateDto input)
        {

            var terminalType = await _terminalTypeManager.CreateAsync(
            input.Name, input.Description, input.Category, input.SupportedOperations, input.SecurityFeatures, input.ConnectivityRequirements, input.PowerRequirements, input.EnvironmentalRequirements, input.ComplianceStandards, input.IsActive
            );

            return ObjectMapper.Map<TerminalType, TerminalTypeDto>(terminalType);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalTypes.Edit)]
        public virtual async Task<TerminalTypeDto> UpdateAsync(Guid id, TerminalTypeUpdateDto input)
        {

            var terminalType = await _terminalTypeManager.UpdateAsync(
            id,
            input.Name, input.Description, input.Category, input.SupportedOperations, input.SecurityFeatures, input.ConnectivityRequirements, input.PowerRequirements, input.EnvironmentalRequirements, input.ComplianceStandards, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<TerminalType, TerminalTypeDto>(terminalType);
        }
    }
}