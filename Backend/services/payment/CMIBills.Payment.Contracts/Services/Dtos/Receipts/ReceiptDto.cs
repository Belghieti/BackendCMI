using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;

namespace CMIBills.Payment.Receipts
{
    public abstract class ReceiptDtoBase : FullAuditedEntityDto<Guid>
    {
        public Guid TransactionId { get; set; }
        public string ReceiptNumber { get; set; } = null!;
        public string Template { get; set; } = null!;
        public string Data { get; set; } = null!;
        public string Format { get; set; } = null!;
        public DateTime PrintedAt { get; set; }
        public DateTime ReprintedAt { get; set; }
        public bool IsPrinted { get; set; }
        public int ReprintCount { get; set; }
        public string QrCode { get; set; } = null!;
        public string? DigitalCopy { get; set; }
        public bool EmailSent { get; set; }
        public bool SmsSent { get; set; }

    }
}