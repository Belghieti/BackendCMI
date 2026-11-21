using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;
using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Payments
{
    public abstract class PaymentBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Reference { get; set; }

        [CanBeNull]
        public virtual string? ExternalRef { get; set; }

        [CanBeNull]
        public virtual PaymentStatus? PaymentStatus { get; set; }

        public virtual decimal TotalAmount { get; set; }

        [CanBeNull]
        public virtual string? Currency { get; set; }

        [CanBeNull]
        public virtual string? PaymentMethod { get; set; }

        [CanBeNull]
        public virtual string? PaymentMode { get; set; }

        [CanBeNull]
        public virtual string? FailureReason { get; set; }

        [CanBeNull]
        public virtual string? TransactionRef { get; set; }

        [CanBeNull]
        public virtual string? TerminalRef { get; set; }

        public virtual Guid? TerminalId { get; set; }

        public virtual Guid? TransactionId { get; set; }

        [CanBeNull]
        public virtual string? PaymentChannel { get; set; }

        [CanBeNull]
        public virtual string? OperatorCode { get; set; }

        protected PaymentBase()
        {

        }

        public PaymentBase(Guid id, string reference, decimal totalAmount, string? externalRef = null, PaymentStatus? paymentStatus = null, string? currency = null, string? paymentMethod = null, string? paymentMode = null, string? failureReason = null, string? transactionRef = null, string? terminalRef = null, Guid? terminalId = null, Guid? transactionId = null, string? paymentChannel = null, string? operatorCode = null)
        {

            Id = id;
            Check.NotNull(reference, nameof(reference));
            Reference = reference;
            TotalAmount = totalAmount;
            ExternalRef = externalRef;
            PaymentStatus = paymentStatus;
            Currency = currency;
            PaymentMethod = paymentMethod;
            PaymentMode = paymentMode;
            FailureReason = failureReason;
            TransactionRef = transactionRef;
            TerminalRef = terminalRef;
            TerminalId = terminalId;
            TransactionId = transactionId;
            PaymentChannel = paymentChannel;
            OperatorCode = operatorCode;
        }

    }
}