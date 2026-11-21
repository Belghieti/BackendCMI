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
using CMIBills.MerchantConfiguration.PdvTypes;

namespace CMIBills.MerchantConfiguration.PdvTypes
{

    [Authorize(MerchantConfigurationPermissions.PdvTypes.Default)]
    public abstract class PdvTypesAppServiceBase : ApplicationService
    {

        protected IPdvTypeRepository _pdvTypeRepository;
        protected PdvTypeManager _pdvTypeManager;

        public PdvTypesAppServiceBase(IPdvTypeRepository pdvTypeRepository, PdvTypeManager pdvTypeManager)
        {

            _pdvTypeRepository = pdvTypeRepository;
            _pdvTypeManager = pdvTypeManager;

        }

        public virtual async Task<PagedResultDto<PdvTypeDto>> GetListAsync(GetPdvTypesInput input)
        {
            var totalCount = await _pdvTypeRepository.GetCountAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive);
            var items = await _pdvTypeRepository.GetListAsync(input.FilterText, input.Code, input.Label, input.Description, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<PdvTypeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<PdvType>, List<PdvTypeDto>>(items)
            };
        }

        public virtual async Task<PdvTypeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<PdvType, PdvTypeDto>(await _pdvTypeRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.PdvTypes.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _pdvTypeRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.PdvTypes.Create)]
        public virtual async Task<PdvTypeDto> CreateAsync(PdvTypeCreateDto input)
        {

            var pdvType = await _pdvTypeManager.CreateAsync(
            input.Code, input.Label, input.Description, input.IsActive
            );

            return ObjectMapper.Map<PdvType, PdvTypeDto>(pdvType);
        }

        [Authorize(MerchantConfigurationPermissions.PdvTypes.Edit)]
        public virtual async Task<PdvTypeDto> UpdateAsync(Guid id, PdvTypeUpdateDto input)
        {

            var pdvType = await _pdvTypeManager.UpdateAsync(
            id,
            input.Code, input.Label, input.Description, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<PdvType, PdvTypeDto>(pdvType);
        }
    }
}