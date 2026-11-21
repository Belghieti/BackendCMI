using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class InitiatePaymentResultDto
    {
        public string PaymentReference { get; set; }
        public bool RequiresMethodSelection { get; set; }
    }
}
