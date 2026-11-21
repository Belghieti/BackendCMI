using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.Billers
{
    public partial interface IBillerRepository : IRepository<Biller, Guid>
    {
        Task<List<Biller>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}