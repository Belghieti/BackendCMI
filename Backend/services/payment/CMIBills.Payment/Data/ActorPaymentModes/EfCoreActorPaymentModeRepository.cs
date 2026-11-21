using CMIBills.Payment.Enums.Actors;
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

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class EfCoreActorPaymentModeRepositoryBase : EfCoreRepository<PaymentDbContext, ActorPaymentMode, Guid>
    {
        public EfCoreActorPaymentModeRepositoryBase(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
            string? filterText = null,
                        Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, actorId, paymentModeIdMin, paymentModeIdMax, isEnabled, actorType, actorTypeId);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<ActorPaymentMode>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, paymentModeIdMin, paymentModeIdMax, isEnabled, actorType, actorTypeId);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorPaymentModeConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, paymentModeIdMin, paymentModeIdMax, isEnabled, actorType, actorTypeId);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<ActorPaymentMode> ApplyFilter(
            IQueryable<ActorPaymentMode> query,
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => true)
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(paymentModeIdMin.HasValue, e => e.PaymentModeId >= paymentModeIdMin!.Value)
                    .WhereIf(paymentModeIdMax.HasValue, e => e.PaymentModeId <= paymentModeIdMax!.Value)
                    .WhereIf(isEnabled.HasValue, e => e.IsEnabled == isEnabled)
                    .WhereIf(actorType.HasValue, e => e.ActorType == actorType)
                    .WhereIf(actorTypeId.HasValue, e => e.ActorTypeId == actorTypeId);
        }
    }
}