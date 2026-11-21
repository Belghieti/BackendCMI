using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.Services.Authorization;

namespace CMIBills.MerchantConfiguration.Operators
{

    [Authorize(MerchantConfigurationPermissions.Operators.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class OperatorsAppServiceBase : ApplicationService
    {

        protected IOperatorRepository _operatorRepository;
        protected OperatorManager _operatorManager;

        public OperatorsAppServiceBase(IOperatorRepository operatorRepository, OperatorManager operatorManager)
        {

            _operatorRepository = operatorRepository;
            _operatorManager = operatorManager;

        }

        public virtual async Task<PagedResultDto<OperatorDto>> GetListAsync(GetOperatorsInput input)
        {
            var totalCount = await _operatorRepository.GetCountAsync(input.FilterText, input.ActorId, input.ContactEmail, input.ContactPhone, input.OperatorTypeId, input.GovernmentLicense, input.RegulatoryBody, input.OperatingLicense, input.LicenseExpiryDateMin, input.LicenseExpiryDateMax, input.CompanySize, input.Industry, input.Website, input.EmployeeCountMin, input.EmployeeCountMax, input.ParentCompanyId, input.MerchantCode);
            var items = await _operatorRepository.GetListAsync(input.FilterText, input.ActorId, input.ContactEmail, input.ContactPhone, input.OperatorTypeId, input.GovernmentLicense, input.RegulatoryBody, input.OperatingLicense, input.LicenseExpiryDateMin, input.LicenseExpiryDateMax, input.CompanySize, input.Industry, input.Website, input.EmployeeCountMin, input.EmployeeCountMax, input.ParentCompanyId,input.MerchantCode, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<OperatorDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Operator>, List<OperatorDto>>(items)
            };
        }

        public virtual async Task<OperatorDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Operator, OperatorDto>(await _operatorRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.Operators.Delete)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Operator)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _operatorRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.Operators.Create)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(ActorIdArgument = "input", ActorIdProperty = "ActorId")]
        public virtual async Task<OperatorDto> CreateAsync(OperatorCreateDto input)
        {

            var operatore = await _operatorManager.CreateAsync(
            input.ActorId, input.ContactEmail, input.ContactPhone, input.OperatorTypeId, input.GovernmentLicense, input.RegulatoryBody, input.OperatingLicense, input.LicenseExpiryDate, input.CompanySize, input.Industry, input.Website, input.EmployeeCount, input.ParentCompanyId, input.MerchantCode
            );

            return ObjectMapper.Map<Operator, OperatorDto>(operatore);
        }

        [Authorize(MerchantConfigurationPermissions.Operators.Edit)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Operator)]
        public virtual async Task<OperatorDto> UpdateAsync(Guid id, OperatorUpdateDto input)
        {

            var operatore = await _operatorManager.UpdateAsync(
            id,
            input.ActorId, input.ContactEmail, input.ContactPhone, input.OperatorTypeId, input.GovernmentLicense, input.RegulatoryBody, input.OperatingLicense, input.LicenseExpiryDate, input.CompanySize, input.Industry, input.Website, input.EmployeeCount, input.ParentCompanyId, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Operator, OperatorDto>(operatore);
        }
    }
}