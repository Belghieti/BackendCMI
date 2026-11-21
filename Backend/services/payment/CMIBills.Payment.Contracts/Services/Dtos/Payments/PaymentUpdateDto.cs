using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;
using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Payments
{
    public abstract class PaymentUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        public string Reference { get; set; } = null!;
        public string? ExternalRef { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public string? Currency { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentMode { get; set; }
        public string? FailureReason { get; set; }
        public string? TransactionRef { get; set; }
        public string? TerminalRef { get; set; }
        public Guid? TerminalId { get; set; }
        public Guid? TransactionId { get; set; }
        public string? PaymentChannel { get; set; }
        public string? OperatorCode { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}