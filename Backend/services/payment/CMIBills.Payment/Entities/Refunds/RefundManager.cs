using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.Payment.Refunds
{
    public abstract class RefundManagerBase : DomainService
    {
        protected IRefundRepository _refundRepository;

        public RefundManagerBase(IRefundRepository refundRepository)
        {
            _refundRepository = refundRepository;
        }

        public virtual async Task<Refund> CreateAsync(
        string refundReference, string fatouratiTransactionRef, string paymentRef, decimal refundedAmount, RefundStatus status, DateTime transactionDate, bool isIntegrityVerified, string? paymentSystemTransactionRef = null, string? orderId = null, string? channelCode = null, string? operatorCode = null, string? sourceId = null, string? tokenRef = null, string? currency = null, string? refundSplit = null, string? metadata = null)
        {
            Check.NotNullOrWhiteSpace(refundReference, nameof(refundReference));
            Check.NotNullOrWhiteSpace(fatouratiTransactionRef, nameof(fatouratiTransactionRef));
            Check.NotNullOrWhiteSpace(paymentRef, nameof(paymentRef));
            Check.NotNull(status, nameof(status));
            Check.NotNull(transactionDate, nameof(transactionDate));

            var refund = new Refund(
             GuidGenerator.Create(),
             refundReference, fatouratiTransactionRef, paymentRef, refundedAmount, status, transactionDate, isIntegrityVerified, paymentSystemTransactionRef, orderId, channelCode, operatorCode, sourceId, tokenRef, currency, refundSplit, metadata
             );

            return await _refundRepository.InsertAsync(refund);
        }

        public virtual async Task<Refund> UpdateAsync(
            Guid id,
            string refundReference, string fatouratiTransactionRef, string paymentRef, decimal refundedAmount, RefundStatus status, DateTime transactionDate, bool isIntegrityVerified, string? paymentSystemTransactionRef = null, string? orderId = null, string? channelCode = null, string? operatorCode = null, string? sourceId = null, string? tokenRef = null, string? currency = null, string? refundSplit = null, string? metadata = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(refundReference, nameof(refundReference));
            Check.NotNullOrWhiteSpace(fatouratiTransactionRef, nameof(fatouratiTransactionRef));
            Check.NotNullOrWhiteSpace(paymentRef, nameof(paymentRef));
            Check.NotNull(status, nameof(status));
            Check.NotNull(transactionDate, nameof(transactionDate));

            var refund = await _refundRepository.GetAsync(id);

            refund.RefundReference = refundReference;
            refund.FatouratiTransactionRef = fatouratiTransactionRef;
            refund.PaymentRef = paymentRef;
            refund.RefundedAmount = refundedAmount;
            refund.Status = status;
            refund.TransactionDate = transactionDate;
            refund.IsIntegrityVerified = isIntegrityVerified;
            refund.PaymentSystemTransactionRef = paymentSystemTransactionRef;
            refund.OrderId = orderId;
            refund.ChannelCode = channelCode;
            refund.OperatorCode = operatorCode;
            refund.SourceId = sourceId;
            refund.TokenRef = tokenRef;
            refund.Currency = currency;
            refund.RefundSplit = refundSplit;
            refund.Metadata = metadata;

            refund.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _refundRepository.UpdateAsync(refund);
        }

    }
}