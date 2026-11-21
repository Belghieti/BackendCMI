using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.PaymentMethods
{
    public partial interface IPaymentMethodRepository : IRepository<PaymentMethod, Guid>
    {
        Task<List<PaymentMethod>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            string? provider = null,
            bool? isActive = null,
            decimal? minAmountMin = null,
            decimal? minAmountMax = null,
            decimal? maxAmountMin = null,
            decimal? maxAmountMax = null,
            decimal? transactionFeeMin = null,
            decimal? transactionFeeMax = null,
            string? supportedCurrencies = null,
            string? requiredFields = null,
            string? configuration = null,
            string? apiEndpoint = null,
            bool? testMode = null,
            int? priorityMin = null,
            int? priorityMax = null,
            string? iconUrl = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? description = null,
            string? provider = null,
            bool? isActive = null,
            decimal? minAmountMin = null,
            decimal? minAmountMax = null,
            decimal? maxAmountMin = null,
            decimal? maxAmountMax = null,
            decimal? transactionFeeMin = null,
            decimal? transactionFeeMax = null,
            string? supportedCurrencies = null,
            string? requiredFields = null,
            string? configuration = null,
            string? apiEndpoint = null,
            bool? testMode = null,
            int? priorityMin = null,
            int? priorityMax = null,
            string? iconUrl = null,
            CancellationToken cancellationToken = default);
    }
}