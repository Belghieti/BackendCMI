using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class ConfirmA2ACancellationRequest
    {
        public string PaymentRef { get; set; }
        public bool CancellationSuccess { get; set; }
        public string? CancellationMessage { get; set; }
        public string CancellationType {get; set;  }
        public List<ExtraDataDto>? ExtraData { get; set; }
    }
}
