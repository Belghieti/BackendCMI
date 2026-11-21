using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.Payment.Receipts
{
    public abstract class ReceiptBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        public virtual Guid TransactionId { get; set; }

        [NotNull]
        public virtual string ReceiptNumber { get; set; }

        [NotNull]
        public virtual string Template { get; set; }

        [NotNull]
        public virtual string Data { get; set; }

        [NotNull]
        public virtual string Format { get; set; }

        public virtual DateTime PrintedAt { get; set; }

        public virtual DateTime ReprintedAt { get; set; }

        public virtual bool IsPrinted { get; set; }

        public virtual int ReprintCount { get; set; }

        // Nullable: printed TPE tickets (customer/merchant) have no QR code.
        // NOTE: on Oracle an empty string is stored as NULL, so this column must
        // be nullable to accept ticket receipts that carry no QR.
        [CanBeNull]
        public virtual string? QrCode { get; set; }

        [CanBeNull]
        public virtual string? DigitalCopy { get; set; }

        public virtual bool EmailSent { get; set; }

        public virtual bool SmsSent { get; set; }

        protected ReceiptBase()
        {

        }

        public ReceiptBase(Guid id, Guid transactionId, string receiptNumber, string template, string data, string format, DateTime printedAt, DateTime reprintedAt, bool isPrinted, int reprintCount, string? qrCode, bool emailSent, bool smsSent, string? digitalCopy = null)
        {

            Id = id;
            Check.NotNull(receiptNumber, nameof(receiptNumber));
            Check.Length(receiptNumber, nameof(receiptNumber), ReceiptConsts.ReceiptNumberMaxLength, 0);
            Check.NotNull(template, nameof(template));
            Check.Length(template, nameof(template), ReceiptConsts.TemplateMaxLength, 0);
            Check.NotNull(data, nameof(data));
            Check.NotNull(format, nameof(format));
            Check.Length(format, nameof(format), ReceiptConsts.FormatMaxLength, 0);
            TransactionId = transactionId;
            ReceiptNumber = receiptNumber;
            Template = template;
            Data = data;
            Format = format;
            PrintedAt = printedAt;
            ReprintedAt = reprintedAt;
            IsPrinted = isPrinted;
            ReprintCount = reprintCount;
            QrCode = qrCode;
            EmailSent = emailSent;
            SmsSent = smsSent;
            DigitalCopy = digitalCopy;
        }

    }
}