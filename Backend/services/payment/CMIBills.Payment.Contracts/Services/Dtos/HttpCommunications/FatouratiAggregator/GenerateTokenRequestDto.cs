using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator
{
    public class GenerateTokenRequestDto
    {
        public string OrderDate { get; set; }
        public string OrderId { get; set; }
        public List<ItemDto> Items { get; set; }
        public string PaymentType { get; set; }
        public string PaymentMode { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; }
        public string CountryCode { get; set; }
        public string Language { get; set; }
        public bool? isCancellable { get; set; }
        public bool? GenerateQrCode { get; set; }
        public string? ExpiryDate { get; set; }
        public ClientInfoDto ClientInfo { get; set; }
        public string CashierId { get; set; }
        public int? AutoConfirmPayment { get; set; }
        public OrderLinksDto OrderLinks { get; set; }
        public List<ExtraDataDto> ExtraData { get; set; }
    }
}
