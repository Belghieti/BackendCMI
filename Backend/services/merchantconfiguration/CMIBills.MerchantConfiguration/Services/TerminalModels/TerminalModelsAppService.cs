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
using CMIBills.MerchantConfiguration.TerminalModels;

namespace CMIBills.MerchantConfiguration.TerminalModels
{

    [Authorize(MerchantConfigurationPermissions.TerminalModels.Default)]
    public abstract class TerminalModelsAppServiceBase : ApplicationService
    {

        protected ITerminalModelRepository _terminalModelRepository;
        protected TerminalModelManager _terminalModelManager;

        public TerminalModelsAppServiceBase(ITerminalModelRepository terminalModelRepository, TerminalModelManager terminalModelManager)
        {

            _terminalModelRepository = terminalModelRepository;
            _terminalModelManager = terminalModelManager;

        }

        public virtual async Task<PagedResultDto<TerminalModelDto>> GetListAsync(GetTerminalModelsInput input)
        {
            var totalCount = await _terminalModelRepository.GetCountAsync(input.FilterText, input.TerminalBrandId, input.ModelName, input.ModelNumber, input.ReleaseDateMin, input.ReleaseDateMax, input.EndOfLifeDateMin, input.EndOfLifeDateMax, input.Dimensions, input.WeightMin, input.WeightMax, input.DisplaySize, input.DisplayType, input.KeypadType, input.ConnectivityOptions, input.PowerConsumptionMin, input.PowerConsumptionMax, input.OperatingTemperature, input.StorageTemperature, input.Humidity, input.Certifications, input.IsActive);
            var items = await _terminalModelRepository.GetListAsync(input.FilterText, input.TerminalBrandId, input.ModelName, input.ModelNumber, input.ReleaseDateMin, input.ReleaseDateMax, input.EndOfLifeDateMin, input.EndOfLifeDateMax, input.Dimensions, input.WeightMin, input.WeightMax, input.DisplaySize, input.DisplayType, input.KeypadType, input.ConnectivityOptions, input.PowerConsumptionMin, input.PowerConsumptionMax, input.OperatingTemperature, input.StorageTemperature, input.Humidity, input.Certifications, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalModelDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<TerminalModel>, List<TerminalModelDto>>(items)
            };
        }

        public virtual async Task<TerminalModelDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<TerminalModel, TerminalModelDto>(await _terminalModelRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.TerminalModels.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalModelRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalModels.Create)]
        public virtual async Task<TerminalModelDto> CreateAsync(TerminalModelCreateDto input)
        {

            var terminalModel = await _terminalModelManager.CreateAsync(
            input.TerminalBrandId, input.ModelName, input.ModelNumber, input.ReleaseDate, input.EndOfLifeDate, input.Dimensions, input.Weight, input.DisplaySize, input.DisplayType, input.KeypadType, input.ConnectivityOptions, input.PowerConsumption, input.OperatingTemperature, input.StorageTemperature, input.Humidity, input.Certifications, input.IsActive
            );

            return ObjectMapper.Map<TerminalModel, TerminalModelDto>(terminalModel);
        }

        [Authorize(MerchantConfigurationPermissions.TerminalModels.Edit)]
        public virtual async Task<TerminalModelDto> UpdateAsync(Guid id, TerminalModelUpdateDto input)
        {

            var terminalModel = await _terminalModelManager.UpdateAsync(
            id,
            input.TerminalBrandId, input.ModelName, input.ModelNumber, input.ReleaseDate, input.EndOfLifeDate, input.Dimensions, input.Weight, input.DisplaySize, input.DisplayType, input.KeypadType, input.ConnectivityOptions, input.PowerConsumption, input.OperatingTemperature, input.StorageTemperature, input.Humidity, input.Certifications, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<TerminalModel, TerminalModelDto>(terminalModel);
        }
    }
}