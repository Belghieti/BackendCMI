using System;
using System.Collections.Generic;

using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace CMIBills.Payment.Payments
{
    public abstract class PaymentDtoBase : FullAuditedEntityDto<Guid>, IHasConcurrencyStamp
    {
        public string Reference { get; set; } = null!;
        public string? ExternalRef { get; set; }
        public string? PaymentStatus { get; set; }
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