using CMIBills.MerchantConfiguration.Enums;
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

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    public abstract class EfCoreActorPaymentMethodRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, ActorPaymentMethod, Guid>
    {
        public EfCoreActorPaymentMethodRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<ActorPaymentMethod>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedFlows = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, paymentMethodId, isEnabled, configuration, feesOverrideMin, feesOverrideMax, limitsOverride, supportedFlows);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorPaymentMethodConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedFlows = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, paymentMethodId, isEnabled, configuration, feesOverrideMin, feesOverrideMax, limitsOverride, supportedFlows);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<ActorPaymentMethod> ApplyFilter(
            IQueryable<ActorPaymentMethod> query,
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedFlows = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Configuration!.Contains(filterText!) || e.LimitsOverride!.Contains(filterText!))
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(paymentMethodId.HasValue, e => e.PaymentMethodId == paymentMethodId)
                    .WhereIf(isEnabled.HasValue, e => e.IsEnabled == isEnabled)
                    .WhereIf(!string.IsNullOrWhiteSpace(configuration), e => e.Configuration.Contains(configuration))
                    .WhereIf(feesOverrideMin.HasValue, e => e.FeesOverride >= feesOverrideMin!.Value)
                    .WhereIf(feesOverrideMax.HasValue, e => e.FeesOverride <= feesOverrideMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(limitsOverride), e => e.LimitsOverride.Contains(limitsOverride))
                    .WhereIf(supportedFlows.HasValue, e => e.SupportedFlows == supportedFlows);
        }
    }
}