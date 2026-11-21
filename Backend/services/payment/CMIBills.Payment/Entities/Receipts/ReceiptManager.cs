using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace CMIBills.Payment.Receipts
{
    public abstract class ReceiptManagerBase : DomainService
    {
        protected IReceiptRepository _receiptRepository;

        public ReceiptManagerBase(IReceiptRepository receiptRepository)
        {
            _receiptRepository = receiptRepository;
        }

        public virtual async Task<Receipt> CreateAsync(
        Guid transactionId, string receiptNumber, string template, string data, string format, DateTime printedAt, DateTime reprintedAt, bool isPrinted, int reprintCount, string qrCode, bool emailSent, bool smsSent, string? digitalCopy = null)
        {
            Check.NotNullOrWhiteSpace(receiptNumber, nameof(receiptNumber));
            Check.Length(receiptNumber, nameof(receiptNumber), ReceiptConsts.ReceiptNumberMaxLength);
            Check.NotNullOrWhiteSpace(template, nameof(template));
            Check.Length(template, nameof(template), ReceiptConsts.TemplateMaxLength);
            Check.NotNullOrWhiteSpace(data, nameof(data));
            Check.NotNullOrWhiteSpace(format, nameof(format));
            Check.Length(format, nameof(format), ReceiptConsts.FormatMaxLength);
            Check.NotNull(printedAt, nameof(printedAt));
            Check.NotNull(reprintedAt, nameof(reprintedAt));
            Check.NotNullOrWhiteSpace(qrCode, nameof(qrCode));

            var receipt = new Receipt(
             GuidGenerator.Create(),
             transactionId, receiptNumber, template, data, format, printedAt, reprintedAt, isPrinted, reprintCount, qrCode, emailSent, smsSent, digitalCopy
             );

            return await _receiptRepository.InsertAsync(receipt);
        }

        public virtual async Task<Receipt> UpdateAsync(
            Guid id,
            Guid transactionId, string receiptNumber, string template, string data, string format, DateTime printedAt, DateTime reprintedAt, bool isPrinted, int reprintCount, string qrCode, bool emailSent, bool smsSent, string? digitalCopy = null
        )
        {
            Check.NotNullOrWhiteSpace(receiptNumber, nameof(receiptNumber));
            Check.Length(receiptNumber, nameof(receiptNumber), ReceiptConsts.ReceiptNumberMaxLength);
            Check.NotNullOrWhiteSpace(template, nameof(template));
            Check.Length(template, nameof(template), ReceiptConsts.TemplateMaxLength);
            Check.NotNullOrWhiteSpace(data, nameof(data));
            Check.NotNullOrWhiteSpace(format, nameof(format));
            Check.Length(format, nameof(format), ReceiptConsts.FormatMaxLength);
            Check.NotNull(printedAt, nameof(printedAt));
            Check.NotNull(reprintedAt, nameof(reprintedAt));
            Check.NotNullOrWhiteSpace(qrCode, nameof(qrCode));

            var receipt = await _receiptRepository.GetAsync(id);

            receipt.TransactionId = transactionId;
            receipt.ReceiptNumber = receiptNumber;
            receipt.Template = template;
            receipt.Data = data;
            receipt.Format = format;
            receipt.PrintedAt = printedAt;
            receipt.ReprintedAt = reprintedAt;
            receipt.IsPrinted = isPrinted;
            receipt.ReprintCount = reprintCount;
            receipt.QrCode = qrCode;
            receipt.EmailSent = emailSent;
            receipt.SmsSent = smsSent;
            receipt.DigitalCopy = digitalCopy;

            return await _receiptRepository.UpdateAsync(receipt);
        }

    }
}