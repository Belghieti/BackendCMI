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
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{

    [Authorize(MerchantConfigurationPermissions.TerminalOperatingSystems.Default)]
    public abstract class TerminalOperatingSystemsAppServiceBase : ApplicationService
    {

        protected ITerminalOperatingSystemRepository _terminalOperatingSystemRepository;
        protected TerminalOperatingSystemManager _terminalOperatingSystemManager;

        public TerminalOperatingSystemsAppServiceBase(ITerminalOperatingSystemRepository terminalOperatingSystemRepository, TerminalOperatingSystemManager terminalOperatingSystemManager)
        {

            _terminalOperatingSystemRepository = terminalOperatingSystemRepository;
            _terminalOperatingSystemManager = terminalOperatingSystemManager;

        }

        public virtual async Task<PagedResultDto<TerminalOperatingSystemDto>> GetListAsync(GetTerminalOperatingSystemsInput input)
        {
            var totalCount = await _terminalOperatingSystemRepository.GetCountAsync(input.FilterText, input.Name, input.Version, input.Vendor, input.ReleaseDateMin, input.ReleaseDateMax, input.SupportEndDateMin, input.SupportEndDateMax, input.Architecture, input.MinimumRamMin, input.MinimumRamMax, input.MinimumStorageMin, input.MinimumStorageMax, input.SecurityLevel, input.UpdateFrequency, input.IsActive, input.LicenseType);
            var items = await _terminalOperatingSystemRepository.GetListAsync(input.FilterText, input.Name, input.Version, input.Vendor, input.ReleaseDateMin, input.ReleaseDateMax, input.SupportEndDateMin, input.SupportEndDateMax, input.Architecture, input.MinimumRamMin, input.MinimumRamMax, input.MinimumStorageMin, input.MinimumStorageMax, input.SecurityLevel, input.UpdateFrequency, input.IsActive, input.LicenseType, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalOperatingSystemDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<TerminalOperatingSystem>, List<TerminalOperatingSystemDto>>(items)
            };
        }

        public virtual async Task<TerminalOperatingSystemDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<TerminalOperatingSystem, TerminalOperatingSystemDto>(await _terminalOperatingSystemRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.TerminalOperatingSystems.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalOperatingSystemRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalOperatingSystems.Create)]
        public virtual async Task<TerminalOperatingSystemDto> CreateAsync(TerminalOperatingSystemCreateDto input)
        {

            var terminalOperatingSystem = await _terminalOperatingSystemManager.CreateAsync(
            input.Name, input.Version, input.Vendor, input.ReleaseDate, input.SupportEndDate, input.Architecture, input.MinimumRam, input.MinimumStorage, input.SecurityLevel, input.UpdateFrequency, input.IsActive, input.LicenseType
            );

            return ObjectMapper.Map<TerminalOperatingSystem, TerminalOperatingSystemDto>(terminalOperatingSystem);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalOperatingSystems.Edit)]
        public virtual async Task<TerminalOperatingSystemDto> UpdateAsync(Guid id, TerminalOperatingSystemUpdateDto input)
        {

            var terminalOperatingSystem = await _terminalOperatingSystemManager.UpdateAsync(
            id,
            input.Name, input.Version, input.Vendor, input.ReleaseDate, input.SupportEndDate, input.Architecture, input.MinimumRam, input.MinimumStorage, input.SecurityLevel, input.UpdateFrequency, input.IsActive, input.LicenseType, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<TerminalOperatingSystem, TerminalOperatingSystemDto>(terminalOperatingSystem);
        }
    }
}