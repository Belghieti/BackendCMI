using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.Payment.Receipts
{
    public abstract class ReceiptUpdateDtoBase
    {
        public Guid TransactionId { get; set; }
        [Required]
        [StringLength(ReceiptConsts.ReceiptNumberMaxLength)]
        public string ReceiptNumber { get; set; } = null!;
        [Required]
        [StringLength(ReceiptConsts.TemplateMaxLength)]
        public string Template { get; set; } = null!;
        [Required]
        public string Data { get; set; } = null!;
        [Required]
        [StringLength(ReceiptConsts.FormatMaxLength)]
        public string Format { get; set; } = null!;
        [Required]
        public DateTime PrintedAt { get; set; }
        [Required]
        public DateTime ReprintedAt { get; set; }
        [Required]
        public bool IsPrinted { get; set; }
        [Required]
        public int ReprintCount { get; set; }
        [Required]
        public string QrCode { get; set; } = null!;
        public string? DigitalCopy { get; set; }
        [Required]
        public bool EmailSent { get; set; }
        [Required]
        public bool SmsSent { get; set; }

    }
}