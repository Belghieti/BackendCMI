using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class PaymentConfirmationJobArgs
    {
        public Guid PaymentId { get; set; }
        public string PaymentRef { get; set; }
        public int RetryCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public UpdatePaymentStatusDto PaymentStatusObject { get; set; }
    }
}
