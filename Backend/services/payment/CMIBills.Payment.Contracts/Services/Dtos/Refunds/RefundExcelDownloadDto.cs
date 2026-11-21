using CMIBills.Payment.Enums.Payments;
using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.Payment.Refunds
{
    public abstract class RefundExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public string? RefundReference { get; set; }
        public string? FatouratiTransactionRef { get; set; }
        public string? PaymentRef { get; set; }
        public string? PaymentSystemTransactionRef { get; set; }
        public string? OrderId { get; set; }
        public string? ChannelCode { get; set; }
        public string? OperatorCode { get; set; }
        public string? SourceId { get; set; }
        public string? TokenRef { get; set; }
        public decimal? RefundedAmountMin { get; set; }
        public decimal? RefundedAmountMax { get; set; }
        public string? Currency { get; set; }
        public RefundStatus? Status { get; set; }
        public DateTime? TransactionDateMin { get; set; }
        public DateTime? TransactionDateMax { get; set; }
        public bool? IsIntegrityVerified { get; set; }
        public string? RefundSplit { get; set; }
        public string? Metadata { get; set; }

        public RefundExcelDownloadDtoBase()
        {

        }
    }
}