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
using CMIBills.MerchantConfiguration.TerminalCapacities;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{

    [Authorize(MerchantConfigurationPermissions.TerminalCapacities.Default)]
    public abstract class TerminalCapacitiesAppServiceBase : ApplicationService
    {

        protected ITerminalCapacityRepository _terminalCapacityRepository;
        protected TerminalCapacityManager _terminalCapacityManager;

        public TerminalCapacitiesAppServiceBase(ITerminalCapacityRepository terminalCapacityRepository, TerminalCapacityManager terminalCapacityManager)
        {

            _terminalCapacityRepository = terminalCapacityRepository;
            _terminalCapacityManager = terminalCapacityManager;

        }

        public virtual async Task<PagedResultDto<TerminalCapacityDto>> GetListAsync(GetTerminalCapacitiesInput input)
        {
            var totalCount = await _terminalCapacityRepository.GetCountAsync(input.FilterText, input.Name, input.Description, input.CapacityType, input.MaxValueMin, input.MaxValueMax, input.Unit, input.MeasurementMethod, input.BenchmarkValueMin, input.BenchmarkValueMax, input.IsActive);
            var items = await _terminalCapacityRepository.GetListAsync(input.FilterText, input.Name, input.Description, input.CapacityType, input.MaxValueMin, input.MaxValueMax, input.Unit, input.MeasurementMethod, input.BenchmarkValueMin, input.BenchmarkValueMax, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalCapacityDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<TerminalCapacity>, List<TerminalCapacityDto>>(items)
            };
        }

        public virtual async Task<TerminalCapacityDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<TerminalCapacity, TerminalCapacityDto>(await _terminalCapacityRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.TerminalCapacities.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalCapacityRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalCapacities.Create)]
        public virtual async Task<TerminalCapacityDto> CreateAsync(TerminalCapacityCreateDto input)
        {

            var terminalCapacity = await _terminalCapacityManager.CreateAsync(
            input.Name, input.Description, input.CapacityType, input.MaxValue, input.Unit, input.MeasurementMethod, input.BenchmarkValue, input.IsActive
            );

            return ObjectMapper.Map<TerminalCapacity, TerminalCapacityDto>(terminalCapacity);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalCapacities.Edit)]
        public virtual async Task<TerminalCapacityDto> UpdateAsync(Guid id, TerminalCapacityUpdateDto input)
        {

            var terminalCapacity = await _terminalCapacityManager.UpdateAsync(
            id,
            input.Name, input.Description, input.CapacityType, input.MaxValue, input.Unit, input.MeasurementMethod, input.BenchmarkValue, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<TerminalCapacity, TerminalCapacityDto>(terminalCapacity);
        }
    }
}