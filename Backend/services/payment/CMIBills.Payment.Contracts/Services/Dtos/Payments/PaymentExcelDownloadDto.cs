using Volo.Abp.Application.Dtos;
using System;
using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Payments
{
    public abstract class PaymentExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public string? Reference { get; set; }
        public string? ExternalRef { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public decimal? TotalAmountMin { get; set; }
        public decimal? TotalAmountMax { get; set; }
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

        public PaymentExcelDownloadDtoBase()
        {

        }
    }
}