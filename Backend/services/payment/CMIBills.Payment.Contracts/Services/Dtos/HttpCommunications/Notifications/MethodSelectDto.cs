using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    public class MethodSelectDto
    {
        // Existing fields
        public string TransactionRef { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; }
        public string PaymentRef { get; set; }

        // New fields for enhanced TPE payload
        public string OrderId { get; set; }
        public string BillerCode { get; set; }
        public string StoreCode { get; set; }
        public decimal FeeAmount { get; set; }
        public decimal TotalAmountWithFees { get; set; }
        public string OperatorName { get; set; }
        public string ServiceIdentifier { get; set; }
        public string PdvCode { get; set; }
        public string BillerName { get; set; }
        public string CashierId { get; set; }
    }
}
