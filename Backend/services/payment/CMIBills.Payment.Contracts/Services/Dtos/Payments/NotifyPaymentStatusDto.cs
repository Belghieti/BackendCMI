using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class NotifyPaymentStatusDto
    {
        public string PaymentSystemLabel { get; set; }
        public string FatouratiTransactionNumber { get; set; }
        public string PdvCode { get; set; }
        public string TerminalId { get; set; }
        public string SerialNumber { get; set; }
        public string TokenRef { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal? ClientFeesAmount { get; set; }
        public string Currency { get; set; }
        public string TransactionStatus { get; set; }
        public string TransactionDate { get; set; }
        public string OrderId { get; set; }
    }
}
