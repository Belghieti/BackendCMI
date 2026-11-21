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
using CMIBills.MerchantConfiguration.TerminalBrands;

namespace CMIBills.MerchantConfiguration.TerminalBrands
{

    [Authorize(MerchantConfigurationPermissions.TerminalBrands.Default)]
    public abstract class TerminalBrandsAppServiceBase : ApplicationService
    {

        protected ITerminalBrandRepository _terminalBrandRepository;
        protected TerminalBrandManager _terminalBrandManager;

        public TerminalBrandsAppServiceBase(ITerminalBrandRepository terminalBrandRepository, TerminalBrandManager terminalBrandManager)
        {

            _terminalBrandRepository = terminalBrandRepository;
            _terminalBrandManager = terminalBrandManager;

        }

        public virtual async Task<PagedResultDto<TerminalBrandDto>> GetListAsync(GetTerminalBrandsInput input)
        {
            var totalCount = await _terminalBrandRepository.GetCountAsync(input.FilterText, input.Name, input.Manufacturer, input.Country, input.Website, input.SupportEmail, input.SupportPhone, input.IsActive, input.CertificationLevel, input.WarrantyPeriodMin, input.WarrantyPeriodMax);
            var items = await _terminalBrandRepository.GetListAsync(input.FilterText, input.Name, input.Manufacturer, input.Country, input.Website, input.SupportEmail, input.SupportPhone, input.IsActive, input.CertificationLevel, input.WarrantyPeriodMin, input.WarrantyPeriodMax, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalBrandDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<TerminalBrand>, List<TerminalBrandDto>>(items)
            };
        }

        public virtual async Task<TerminalBrandDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<TerminalBrand, TerminalBrandDto>(await _terminalBrandRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.TerminalBrands.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalBrandRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalBrands.Create)]
        public virtual async Task<TerminalBrandDto> CreateAsync(TerminalBrandCreateDto input)
        {

            var terminalBrand = await _terminalBrandManager.CreateAsync(
            input.Name, input.Manufacturer, input.Country, input.Website, input.SupportEmail, input.SupportPhone, input.IsActive, input.CertificationLevel, input.WarrantyPeriod
            );

            return ObjectMapper.Map<TerminalBrand, TerminalBrandDto>(terminalBrand);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalBrands.Edit)]
        public virtual async Task<TerminalBrandDto> UpdateAsync(Guid id, TerminalBrandUpdateDto input)
        {

            var terminalBrand = await _terminalBrandManager.UpdateAsync(
            id,
            input.Name, input.Manufacturer, input.Country, input.Website, input.SupportEmail, input.SupportPhone, input.IsActive, input.CertificationLevel, input.WarrantyPeriod, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<TerminalBrand, TerminalBrandDto>(terminalBrand);
        }
    }
}