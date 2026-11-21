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
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Services.Authorization;

namespace CMIBills.MerchantConfiguration.Billers
{

    [IgnoreAntiforgeryToken]
    public abstract class BillersAppServiceBase : ApplicationService
    {

        protected IBillerRepository _billerRepository;
        protected BillerManager _billerManager;

        public BillersAppServiceBase(IBillerRepository billerRepository, BillerManager billerManager)
        {

            _billerRepository = billerRepository;
            _billerManager = billerManager;

        }
        [Authorize(MerchantConfigurationPermissions.Billers.Default)]

        public virtual async Task<PagedResultDto<BillerDto>> GetListAsync(GetBillersInput input)
        {
            var totalCount = await _billerRepository.GetCountAsync(input.FilterText, input.ActorId, input.BusinessType, input.VatNumber, input.BankAccountNumber, input.BankName, input.Iban, input.Swift, input.CreditLimitMin, input.CreditLimitMax, input.PaymentTermsMin, input.PaymentTermsMax, input.ContractStartDateMin, input.ContractStartDateMax, input.ContractEndDateMin, input.ContractEndDateMax, input.CommissionRateMin, input.CommissionRateMax, input.RiskLevel, input.KycStatus, input.FatouratiId, input.ParentActorId, (List<Guid>?)null);
            var items = await _billerRepository.GetListAsync(input.FilterText, input.ActorId, input.BusinessType, input.VatNumber, input.BankAccountNumber, input.BankName, input.Iban, input.Swift, input.CreditLimitMin, input.CreditLimitMax, input.PaymentTermsMin, input.PaymentTermsMax, input.ContractStartDateMin, input.ContractStartDateMax, input.ContractEndDateMin, input.ContractEndDateMax, input.CommissionRateMin, input.CommissionRateMax, input.RiskLevel, input.KycStatus, input.FatouratiId, input.ParentActorId, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<BillerDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Biller>, List<BillerDto>>(items)
            };
        }
        [Authorize(MerchantConfigurationPermissions.Billers.Default)]

        public virtual async Task<BillerDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Biller, BillerDto>(await _billerRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.Billers.Delete)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Biller)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _billerRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.Billers.Create)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(ActorIdArgument = "input", ActorIdProperty = "ActorId")]
        public virtual async Task<BillerDto> CreateAsync(BillerCreateDto input)
        {

            var biller = await _billerManager.CreateAsync(
            input.ActorId, input.BusinessType, input.VatNumber, input.BankAccountNumber, input.BankName, input.Iban, input.Swift, input.CreditLimit, input.PaymentTerms, input.ContractStartDate, input.ContractEndDate, input.CommissionRate, input.RiskLevel, input.KycStatus, input.FatouratiId, input.ParentActorId
            );

            return ObjectMapper.Map<Biller, BillerDto>(biller);
        }

        [Authorize(MerchantConfigurationPermissions.Billers.Edit)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Biller)]
        public virtual async Task<BillerDto> UpdateAsync(Guid id, BillerUpdateDto input)
        {

            var biller = await _billerManager.UpdateAsync(
            id,
            input.ActorId, input.BusinessType, input.VatNumber, input.BankAccountNumber, input.BankName, input.Iban, input.Swift, input.CreditLimit, input.PaymentTerms, input.ContractStartDate, input.ContractEndDate, input.CommissionRate, input.RiskLevel, input.KycStatus, input.FatouratiId, input.ParentActorId, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Biller, BillerDto>(biller);
        }
    }
}