using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.Payment.Data;

namespace CMIBills.Payment.PaymentMethods
{
    public abstract class EfCorePaymentMethodRepositoryBase : EfCoreRepository<PaymentDbContext, PaymentMethod, Guid>
    {
        public EfCorePaymentMethodRepositoryBase(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<PaymentMethod>> GetListAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, code, description, provider, isActive, minAmountMin, minAmountMax, maxAmountMin, maxAmountMax, transactionFeeMin, transactionFeeMax, supportedCurrencies, requiredFields, configuration, apiEndpoint, testMode, priorityMin, priorityMax, iconUrl);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? PaymentMethodConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, code, description, provider, isActive, minAmountMin, minAmountMax, maxAmountMin, maxAmountMax, transactionFeeMin, transactionFeeMax, supportedCurrencies, requiredFields, configuration, apiEndpoint, testMode, priorityMin, priorityMax, iconUrl);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<PaymentMethod> ApplyFilter(
            IQueryable<PaymentMethod> query,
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
            string? iconUrl = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Code!.Contains(filterText!) || e.Description!.Contains(filterText!) || e.Provider!.Contains(filterText!) || e.SupportedCurrencies!.Contains(filterText!) || e.RequiredFields!.Contains(filterText!) || e.Configuration!.Contains(filterText!) || e.ApiEndpoint!.Contains(filterText!) || e.IconUrl!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(code), e => e.Code.Contains(code))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(!string.IsNullOrWhiteSpace(provider), e => e.Provider.Contains(provider))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(minAmountMin.HasValue, e => e.MinAmount >= minAmountMin!.Value)
                    .WhereIf(minAmountMax.HasValue, e => e.MinAmount <= minAmountMax!.Value)
                    .WhereIf(maxAmountMin.HasValue, e => e.MaxAmount >= maxAmountMin!.Value)
                    .WhereIf(maxAmountMax.HasValue, e => e.MaxAmount <= maxAmountMax!.Value)
                    .WhereIf(transactionFeeMin.HasValue, e => e.TransactionFee >= transactionFeeMin!.Value)
                    .WhereIf(transactionFeeMax.HasValue, e => e.TransactionFee <= transactionFeeMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(supportedCurrencies), e => e.SupportedCurrencies.Contains(supportedCurrencies))
                    .WhereIf(!string.IsNullOrWhiteSpace(requiredFields), e => e.RequiredFields.Contains(requiredFields))
                    .WhereIf(!string.IsNullOrWhiteSpace(configuration), e => e.Configuration.Contains(configuration))
                    .WhereIf(!string.IsNullOrWhiteSpace(apiEndpoint), e => e.ApiEndpoint.Contains(apiEndpoint))
                    .WhereIf(testMode.HasValue, e => e.TestMode == testMode)
                    .WhereIf(priorityMin.HasValue, e => e.Priority >= priorityMin!.Value)
                    .WhereIf(priorityMax.HasValue, e => e.Priority <= priorityMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(iconUrl), e => e.IconUrl.Contains(iconUrl));
        }
    }
}