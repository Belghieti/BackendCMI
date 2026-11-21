using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.Billers
{
    public abstract class EfCoreBillerRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, Biller, Guid>
    {
        public EfCoreBillerRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<Biller>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimitMin, creditLimitMax, paymentTermsMin, paymentTermsMax, contractStartDateMin, contractStartDateMax, contractEndDateMin, contractEndDateMax, commissionRateMin, commissionRateMax, riskLevel, kycStatus, fatouratiId, parentActorId);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? BillerConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimitMin, creditLimitMax, paymentTermsMin, paymentTermsMax, contractStartDateMin, contractStartDateMax, contractEndDateMin, contractEndDateMax, commissionRateMin, commissionRateMax, riskLevel, kycStatus, fatouratiId, parentActorId);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Biller> ApplyFilter(
            IQueryable<Biller> query,
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.BusinessType!.Contains(filterText!) || e.VatNumber!.Contains(filterText!) || e.BankAccountNumber!.Contains(filterText!) || e.BankName!.Contains(filterText!) || e.Iban!.Contains(filterText!) || e.Swift!.Contains(filterText!) || e.RiskLevel!.Contains(filterText!) || e.KycStatus!.Contains(filterText!) || e.FatouratiId!.Contains(filterText!))
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(!string.IsNullOrWhiteSpace(businessType), e => e.BusinessType.Contains(businessType))
                    .WhereIf(!string.IsNullOrWhiteSpace(vatNumber), e => e.VatNumber.Contains(vatNumber))
                    .WhereIf(!string.IsNullOrWhiteSpace(bankAccountNumber), e => e.BankAccountNumber.Contains(bankAccountNumber))
                    .WhereIf(!string.IsNullOrWhiteSpace(bankName), e => e.BankName.Contains(bankName))
                    .WhereIf(!string.IsNullOrWhiteSpace(iban), e => e.Iban.Contains(iban))
                    .WhereIf(!string.IsNullOrWhiteSpace(swift), e => e.Swift.Contains(swift))
                    .WhereIf(creditLimitMin.HasValue, e => e.CreditLimit >= creditLimitMin!.Value)
                    .WhereIf(creditLimitMax.HasValue, e => e.CreditLimit <= creditLimitMax!.Value)
                    .WhereIf(paymentTermsMin.HasValue, e => e.PaymentTerms >= paymentTermsMin!.Value)
                    .WhereIf(paymentTermsMax.HasValue, e => e.PaymentTerms <= paymentTermsMax!.Value)
                    .WhereIf(contractStartDateMin.HasValue, e => e.ContractStartDate >= contractStartDateMin!.Value)
                    .WhereIf(contractStartDateMax.HasValue, e => e.ContractStartDate <= contractStartDateMax!.Value)
                    .WhereIf(contractEndDateMin.HasValue, e => e.ContractEndDate >= contractEndDateMin!.Value)
                    .WhereIf(contractEndDateMax.HasValue, e => e.ContractEndDate <= contractEndDateMax!.Value)
                    .WhereIf(commissionRateMin.HasValue, e => e.CommissionRate >= commissionRateMin!.Value)
                    .WhereIf(commissionRateMax.HasValue, e => e.CommissionRate <= commissionRateMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(riskLevel), e => e.RiskLevel.Contains(riskLevel))
                    .WhereIf(!string.IsNullOrWhiteSpace(kycStatus), e => e.KycStatus.Contains(kycStatus))
                    .WhereIf(!string.IsNullOrWhiteSpace(fatouratiId), e => e.FatouratiId.Contains(fatouratiId))
                    .WhereIf(parentActorId.HasValue, e => e.ParentActorId == parentActorId);
        }


    }
}