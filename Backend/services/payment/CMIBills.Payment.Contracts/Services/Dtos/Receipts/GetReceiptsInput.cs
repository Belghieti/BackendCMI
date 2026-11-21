using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.Payment.Receipts
{
    public abstract class GetReceiptsInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? TransactionId { get; set; }
        public string? ReceiptNumber { get; set; }
        public string? Template { get; set; }
        public string? Data { get; set; }
        public string? Format { get; set; }
        public DateTime? PrintedAtMin { get; set; }
        public DateTime? PrintedAtMax { get; set; }
        public DateTime? ReprintedAtMin { get; set; }
        public DateTime? ReprintedAtMax { get; set; }
        public bool? IsPrinted { get; set; }
        public int? ReprintCountMin { get; set; }
        public int? ReprintCountMax { get; set; }
        public string? QrCode { get; set; }
        public string? DigitalCopy { get; set; }
        public bool? EmailSent { get; set; }
        public bool? SmsSent { get; set; }

        public GetReceiptsInputBase()
        {

        }
    }
}