using CMIBills.Payment.Enums.Payments;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities;

namespace CMIBills.Payment.Refunds
{
    public abstract class RefundUpdateDtoBase : IHasConcurrencyStamp
    {
        [Required]
        public string RefundReference { get; set; } = null!;
        [Required]
        public string FatouratiTransactionRef { get; set; } = null!;
        [Required]
        public string PaymentRef { get; set; } = null!;
        public string? PaymentSystemTransactionRef { get; set; }
        public string? OrderId { get; set; }
        public string? ChannelCode { get; set; }
        public string? OperatorCode { get; set; }
        public string? SourceId { get; set; }
        public string? TokenRef { get; set; }
        public decimal RefundedAmount { get; set; }
        public string? Currency { get; set; }
        public RefundStatus Status { get; set; }
        public DateTime TransactionDate { get; set; }
        public bool IsIntegrityVerified { get; set; }
        public string? RefundSplit { get; set; }
        public string? Metadata { get; set; }

        public string ConcurrencyStamp { get; set; } = null!;
    }
}