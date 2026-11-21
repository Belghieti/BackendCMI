using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class LastBillResponseDto
    {
        public string? MerchantLabel { get; set; }

        public string MerchantCode { get; set; }

        public string Store { get; set; }

        public string PdvCode { get; set; }

        public string TerminalId { get; set; }

        public string? CashierId { get; set; }

        public string TokenRef { get; set; }

        public string? QrCode { get; set; }

        public decimal TotalAmount { get; set; }

        public string Currency { get; set; }

        public string? SerialNumber { get; set; }

        public string? PaymentMethod { get; set; }

        public string? PaymentMode { get; set; }

        public string OrderId { get; set; }

        public string CreancierId { get; set; }

        public string CreanceId { get; set; }
    }
}
