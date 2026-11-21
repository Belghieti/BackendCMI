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
using CMIBills.MerchantConfiguration.OperatorBillers;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    [RemoteService(false)]
    [Authorize(MerchantConfigurationPermissions.OperatorBillers.Default)]
    public abstract class OperatorBillersAppServiceBase : ApplicationService
    {

        protected IOperatorBillerRepository _operatorBillerRepository;
        protected OperatorBillerManager _operatorBillerManager;

        public OperatorBillersAppServiceBase(IOperatorBillerRepository operatorBillerRepository, OperatorBillerManager operatorBillerManager)
        {

            _operatorBillerRepository = operatorBillerRepository;
            _operatorBillerManager = operatorBillerManager;

        }

        public virtual async Task<PagedResultDto<OperatorBillerDto>> GetListAsync(GetOperatorBillersInput input)
        {
            var totalCount = await _operatorBillerRepository.GetCountAsync(input.FilterText, input.OperatorId, input.BillerId, input.RelationshipType, input.StartDateMin, input.StartDateMax, input.EndDateMin, input.EndDateMax, input.IsActive);
            var items = await _operatorBillerRepository.GetListAsync(input.FilterText, input.OperatorId, input.BillerId, input.RelationshipType, input.StartDateMin, input.StartDateMax, input.EndDateMin, input.EndDateMax, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<OperatorBillerDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<OperatorBiller>, List<OperatorBillerDto>>(items)
            };
        }

        public virtual async Task<OperatorBillerDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<OperatorBiller, OperatorBillerDto>(await _operatorBillerRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.OperatorBillers.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _operatorBillerRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.OperatorBillers.Create)]
        public virtual async Task<OperatorBillerDto> CreateAsync(OperatorBillerCreateDto input)
        {

            var operatorBiller = await _operatorBillerManager.CreateAsync(
            input.OperatorId, input.BillerId, input.RelationshipType, input.StartDate, input.EndDate, input.IsActive
            );

            return ObjectMapper.Map<OperatorBiller, OperatorBillerDto>(operatorBiller);
        }

        [Authorize(MerchantConfigurationPermissions.OperatorBillers.Edit)]
        public virtual async Task<OperatorBillerDto> UpdateAsync(Guid id, OperatorBillerUpdateDto input)
        {

            var operatorBiller = await _operatorBillerManager.UpdateAsync(
            id,
            input.OperatorId, input.BillerId, input.RelationshipType, input.StartDate, input.EndDate, input.IsActive, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<OperatorBiller, OperatorBillerDto>(operatorBiller);
        }
    }
}