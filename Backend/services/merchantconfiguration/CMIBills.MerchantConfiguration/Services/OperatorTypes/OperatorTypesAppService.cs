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
using CMIBills.MerchantConfiguration.OperatorTypes;

namespace CMIBills.MerchantConfiguration.OperatorTypes
{

    [Authorize(MerchantConfigurationPermissions.OperatorTypes.Default)]
    public abstract class OperatorTypesAppServiceBase : ApplicationService
    {

        protected IOperatorTypeRepository _operatorTypeRepository;
        protected OperatorTypeManager _operatorTypeManager;

        public OperatorTypesAppServiceBase(IOperatorTypeRepository operatorTypeRepository, OperatorTypeManager operatorTypeManager)
        {

            _operatorTypeRepository = operatorTypeRepository;
            _operatorTypeManager = operatorTypeManager;

        }

        public virtual async Task<PagedResultDto<OperatorTypeDto>> GetListAsync(GetOperatorTypesInput input)
        {
            var totalCount = await _operatorTypeRepository.GetCountAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive);
            var items = await _operatorTypeRepository.GetListAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<OperatorTypeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<OperatorType>, List<OperatorTypeDto>>(items)
            };
        }

        public virtual async Task<OperatorTypeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<OperatorType, OperatorTypeDto>(await _operatorTypeRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.OperatorTypes.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _operatorTypeRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.OperatorTypes.Create)]
        public virtual async Task<OperatorTypeDto> CreateAsync(OperatorTypeCreateDto input)
        {

            var operatorType = await _operatorTypeManager.CreateAsync(
            input.Code, input.Label, input.Description, input.IsActive
            );

            return ObjectMapper.Map<OperatorType, OperatorTypeDto>(operatorType);
        }

        [Authorize(MerchantConfigurationPermissions.OperatorTypes.Edit)]
        public virtual async Task<OperatorTypeDto> UpdateAsync(Guid id, OperatorTypeUpdateDto input)
        {

            var operatorType = await _operatorTypeManager.UpdateAsync(
            id,
            input.Code, input.Label, input.Description, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<OperatorType, OperatorTypeDto>(operatorType);
        }
    }
}