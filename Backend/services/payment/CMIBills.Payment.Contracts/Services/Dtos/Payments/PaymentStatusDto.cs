using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class PaymentStatusDto
    {
        public string Reference { get; set; }
        public string Status { get; set; }
        public string FailureReason { get; set; }
    }
}
