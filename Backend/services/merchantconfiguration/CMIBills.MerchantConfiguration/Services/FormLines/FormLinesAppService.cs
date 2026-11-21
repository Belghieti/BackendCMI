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
using CMIBills.MerchantConfiguration.FormLines;
using Microsoft.AspNetCore.Mvc;

namespace CMIBills.MerchantConfiguration.FormLines
{

    [IgnoreAntiforgeryToken]
    [Authorize(MerchantConfigurationPermissions.FormLines.Default)]
    public abstract class FormLinesAppServiceBase : ApplicationService
    {

        protected IFormLineRepository _formLineRepository;
        protected FormLineManager _formLineManager;

        public FormLinesAppServiceBase(IFormLineRepository formLineRepository, FormLineManager formLineManager)
        {

            _formLineRepository = formLineRepository;
            _formLineManager = formLineManager;

        }

        public virtual async Task<PagedResultDto<FormLineDto>> GetListByFormIdAsync(GetFormLineListInput input)
        {
            var formLines = await _formLineRepository.GetListByFormIdAsync(
                input.FormId,
                input.Sorting,
                input.MaxResultCount,
                input.SkipCount);

            return new PagedResultDto<FormLineDto>
            {
                TotalCount = await _formLineRepository.GetCountByFormIdAsync(input.FormId),
                Items = ObjectMapper.Map<List<FormLine>, List<FormLineDto>>(formLines)
            };
        }

        public virtual async Task<PagedResultDto<FormLineDto>> GetListAsync(GetFormLinesInput input)
        {
            var totalCount = await _formLineRepository.GetCountAsync(input.FilterText, input.Label, input.Name, input.FieldType, input.IsRequired, input.Placeholder, input.OrderMin, input.OrderMax, input.DefaultValue, input.HelpText, input.IsVisible, input.IsActive, input.Icon, input.IsReadOnly, input.MaxLengthMin, input.MaxLengthMax, input.MinLengthMin, input.MinLengthMax, input.MaxValueMin, input.MaxValueMax, input.MinValueMin, input.MinValueMax, input.StepMin, input.StepMax, input.Regex, input.OptionsJson, input.OptionsUrl, input.StorageType, input.SystemKey, input.IsInfoToShow);
            var items = await _formLineRepository.GetListAsync(input.FilterText, input.Label, input.Name, input.FieldType, input.IsRequired, input.Placeholder, input.OrderMin, input.OrderMax, input.DefaultValue, input.HelpText, input.IsVisible, input.IsActive, input.Icon, input.IsReadOnly, input.MaxLengthMin, input.MaxLengthMax, input.MinLengthMin, input.MinLengthMax, input.MaxValueMin, input.MaxValueMax, input.MinValueMin, input.MinValueMax, input.StepMin, input.StepMax, input.Regex, input.OptionsJson, input.OptionsUrl, input.StorageType, input.SystemKey, input.IsInfoToShow, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<FormLineDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<FormLine>, List<FormLineDto>>(items)
            };
        }

        public virtual async Task<FormLineDto> GetAsync(int id)
        {
            return ObjectMapper.Map<FormLine, FormLineDto>(await _formLineRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.FormLines.Delete)]
        public virtual async Task DeleteAsync(int id)
        {
            await _formLineRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.FormLines.Create)]
        public virtual async Task<FormLineDto> CreateAsync(FormLineCreateDto input)
        {

            var formLine = await _formLineManager.CreateAsync(input.FormId
            , input.Label, input.Name, input.FieldType, input.IsRequired, input.Order, input.IsVisible, input.IsActive, input.IsReadOnly, input.MaxLength, input.MinLength, input.MaxValue, input.MinValue, input.Step, input.StorageType, input.IsInfoToShow, input.Placeholder, input.DefaultValue, input.HelpText, input.Icon, input.Regex, input.OptionsJson, input.OptionsUrl, input.SystemKey
            );

            return ObjectMapper.Map<FormLine, FormLineDto>(formLine);
        }

        [Authorize(MerchantConfigurationPermissions.FormLines.Edit)]
        public virtual async Task<FormLineDto> UpdateAsync(int id, FormLineUpdateDto input)
        {

            var formLine = await _formLineManager.UpdateAsync(
            id, input.FormId
            , input.Label, input.Name, input.FieldType, input.IsRequired, input.Order, input.IsVisible, input.IsActive, input.IsReadOnly, input.MaxLength, input.MinLength, input.MaxValue, input.MinValue, input.Step, input.StorageType, input.IsInfoToShow, input.Placeholder, input.DefaultValue, input.HelpText, input.Icon, input.Regex, input.OptionsJson, input.OptionsUrl, input.SystemKey
            );

            return ObjectMapper.Map<FormLine, FormLineDto>(formLine);
        }
    }
}