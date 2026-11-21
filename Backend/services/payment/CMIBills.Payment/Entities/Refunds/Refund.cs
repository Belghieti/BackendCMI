using CMIBills.Payment.Enums.Payments;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;
using Volo.Abp.Domain.Entities;

using Volo.Abp;

namespace CMIBills.Payment.Refunds
{
    public abstract class RefundBase : FullAuditedEntity<Guid>, IMultiTenant, IHasConcurrencyStamp
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string RefundReference { get; set; }

        [NotNull]
        public virtual string FatouratiTransactionRef { get; set; }

        [NotNull]
        public virtual string PaymentRef { get; set; }

        [CanBeNull]
        public virtual string? PaymentSystemTransactionRef { get; set; }

        [CanBeNull]
        public virtual string? OrderId { get; set; }

        [CanBeNull]
        public virtual string? ChannelCode { get; set; }

        [CanBeNull]
        public virtual string? OperatorCode { get; set; }

        [CanBeNull]
        public virtual string? SourceId { get; set; }

        [CanBeNull]
        public virtual string? TokenRef { get; set; }

        public virtual decimal RefundedAmount { get; set; }

        [CanBeNull]
        public virtual string? Currency { get; set; }

        public virtual RefundStatus Status { get; set; }

        public virtual DateTime TransactionDate { get; set; }

        public virtual bool IsIntegrityVerified { get; set; }

        [CanBeNull]
        public virtual string? RefundSplit { get; set; }

        [CanBeNull]
        public virtual string? Metadata { get; set; }

        public string ConcurrencyStamp { get; set; }

        protected RefundBase()
        {

        }

        public RefundBase(Guid id, string refundReference, string fatouratiTransactionRef, string paymentRef, decimal refundedAmount, RefundStatus status, DateTime transactionDate, bool isIntegrityVerified, string? paymentSystemTransactionRef = null, string? orderId = null, string? channelCode = null, string? operatorCode = null, string? sourceId = null, string? tokenRef = null, string? currency = null, string? refundSplit = null, string? metadata = null)
        {
            ConcurrencyStamp = Guid.NewGuid().ToString("N");
            Id = id;
            Check.NotNull(refundReference, nameof(refundReference));
            Check.NotNull(fatouratiTransactionRef, nameof(fatouratiTransactionRef));
            Check.NotNull(paymentRef, nameof(paymentRef));
            RefundReference = refundReference;
            FatouratiTransactionRef = fatouratiTransactionRef;
            PaymentRef = paymentRef;
            RefundedAmount = refundedAmount;
            Status = status;
            TransactionDate = transactionDate;
            IsIntegrityVerified = isIntegrityVerified;
            PaymentSystemTransactionRef = paymentSystemTransactionRef;
            OrderId = orderId;
            ChannelCode = channelCode;
            OperatorCode = operatorCode;
            SourceId = sourceId;
            TokenRef = tokenRef;
            Currency = currency;
            RefundSplit = refundSplit;
            Metadata = metadata;
        }

    }
}