using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.Refunds
{
    public partial interface IRefundRepository : IRepository<Refund, Guid>
    {

        Task DeleteAllAsync(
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
            CancellationToken cancellationToken = default);
        Task<List<Refund>> GetListAsync(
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
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}