using CMIBills.Payment.Enums.Payments;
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

namespace CMIBills.Payment.Refunds
{
    public abstract class EfCoreRefundRepositoryBase : EfCoreRepository<PaymentDbContext, Refund, Guid>
    {
        public EfCoreRefundRepositoryBase(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
            string? filterText = null,
                        string? refundReference = null,
            string? fatouratiTransactionRef = null,
            string? paymentRef = null,
            string? paymentSystemTransactionRef = null,
            string? orderId = null,
            string? channelCode = null,
            string? operatorCode = null,
            string? sourceId = null,
            string? tokenRef = null,
            decimal? refundedAmountMin = null,
            decimal? refundedAmountMax = null,
            string? currency = null,
            RefundStatus? status = null,
            DateTime? transactionDateMin = null,
            DateTime? transactionDateMax = null,
            bool? isIntegrityVerified = null,
            string? refundSplit = null,
            string? metadata = null,
            CancellationToken cancellationToken = default)
        {

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, refundReference, fatouratiTransactionRef, paymentRef, paymentSystemTransactionRef, orderId, channelCode, operatorCode, sourceId, tokenRef, refundedAmountMin, refundedAmountMax, currency, status, transactionDateMin, transactionDateMax, isIntegrityVerified, refundSplit, metadata);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<Refund>> GetListAsync(
            string? filterText = null,
            string? refundReference = null,
            string? fatouratiTransactionRef = null,
            string? paymentRef = null,
            string? paymentSystemTransactionRef = null,
            string? orderId = null,
            string? channelCode = null,
            string? operatorCode = null,
            string? sourceId = null,
            string? tokenRef = null,
            decimal? refundedAmountMin = null,
            decimal? refundedAmountMax = null,
            string? currency = null,
            RefundStatus? status = null,
            DateTime? transactionDateMin = null,
            DateTime? transactionDateMax = null,
            bool? isIntegrityVerified = null,
            string? refundSplit = null,
            string? metadata = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, refundReference, fatouratiTransactionRef, paymentRef, paymentSystemTransactionRef, orderId, channelCode, operatorCode, sourceId, tokenRef, refundedAmountMin, refundedAmountMax, currency, status, transactionDateMin, transactionDateMax, isIntegrityVerified, refundSplit, metadata);
            query = query.OrderBy(CMIBills.Payment.Security.SortingSanitizer.Sanitize(sorting, RefundConsts.GetDefaultSorting(false))); // F-22
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? refundReference = null,
            string? fatouratiTransactionRef = null,
            string? paymentRef = null,
            string? paymentSystemTransactionRef = null,
            string? orderId = null,
            string? channelCode = null,
            string? operatorCode = null,
            string? sourceId = null,
            string? tokenRef = null,
            decimal? refundedAmountMin = null,
            decimal? refundedAmountMax = null,
            string? currency = null,
            RefundStatus? status = null,
            DateTime? transactionDateMin = null,
            DateTime? transactionDateMax = null,
            bool? isIntegrityVerified = null,
            string? refundSplit = null,
            string? metadata = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, refundReference, fatouratiTransactionRef, paymentRef, paymentSystemTransactionRef, orderId, channelCode, operatorCode, sourceId, tokenRef, refundedAmountMin, refundedAmountMax, currency, status, transactionDateMin, transactionDateMax, isIntegrityVerified, refundSplit, metadata);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Refund> ApplyFilter(
            IQueryable<Refund> query,
            string? filterText = null,
            string? refundReference = null,
            string? fatouratiTransactionRef = null,
            string? paymentRef = null,
            string? paymentSystemTransactionRef = null,
            string? orderId = null,
            string? channelCode = null,
            string? operatorCode = null,
            string? sourceId = null,
            string? tokenRef = null,
            decimal? refundedAmountMin = null,
            decimal? refundedAmountMax = null,
            string? currency = null,
            RefundStatus? status = null,
            DateTime? transactionDateMin = null,
            DateTime? transactionDateMax = null,
            bool? isIntegrityVerified = null,
            string? refundSplit = null,
            string? metadata = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.RefundReference!.Contains(filterText!) || e.FatouratiTransactionRef!.Contains(filterText!) || e.PaymentRef!.Contains(filterText!) || e.PaymentSystemTransactionRef!.Contains(filterText!) || e.OrderId!.Contains(filterText!) || e.ChannelCode!.Contains(filterText!) || e.OperatorCode!.Contains(filterText!) || e.SourceId!.Contains(filterText!) || e.TokenRef!.Contains(filterText!) || e.Currency!.Contains(filterText!) || e.RefundSplit!.Contains(filterText!) || e.Metadata!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(refundReference), e => e.RefundReference.Contains(refundReference))
                    .WhereIf(!string.IsNullOrWhiteSpace(fatouratiTransactionRef), e => e.FatouratiTransactionRef.Contains(fatouratiTransactionRef))
                    .WhereIf(!string.IsNullOrWhiteSpace(paymentRef), e => e.PaymentRef.Contains(paymentRef))
                    .WhereIf(!string.IsNullOrWhiteSpace(paymentSystemTransactionRef), e => e.PaymentSystemTransactionRef.Contains(paymentSystemTransactionRef))
                    .WhereIf(!string.IsNullOrWhiteSpace(orderId), e => e.OrderId.Contains(orderId))
                    .WhereIf(!string.IsNullOrWhiteSpace(channelCode), e => e.ChannelCode.Contains(channelCode))
                    .WhereIf(!string.IsNullOrWhiteSpace(operatorCode), e => e.OperatorCode.Contains(operatorCode))
                    .WhereIf(!string.IsNullOrWhiteSpace(sourceId), e => e.SourceId.Contains(sourceId))
                    .WhereIf(!string.IsNullOrWhiteSpace(tokenRef), e => e.TokenRef.Contains(tokenRef))
                    .WhereIf(refundedAmountMin.HasValue, e => e.RefundedAmount >= refundedAmountMin!.Value)
                    .WhereIf(refundedAmountMax.HasValue, e => e.RefundedAmount <= refundedAmountMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(currency), e => e.Currency.Contains(currency))
                    .WhereIf(status.HasValue, e => e.Status == status)
                    .WhereIf(transactionDateMin.HasValue, e => e.TransactionDate >= transactionDateMin!.Value)
                    .WhereIf(transactionDateMax.HasValue, e => e.TransactionDate <= transactionDateMax!.Value)
                    .WhereIf(isIntegrityVerified.HasValue, e => e.IsIntegrityVerified == isIntegrityVerified)
                    .WhereIf(!string.IsNullOrWhiteSpace(refundSplit), e => e.RefundSplit.Contains(refundSplit))
                    .WhereIf(!string.IsNullOrWhiteSpace(metadata), e => e.Metadata.Contains(metadata));
        }
    }
}