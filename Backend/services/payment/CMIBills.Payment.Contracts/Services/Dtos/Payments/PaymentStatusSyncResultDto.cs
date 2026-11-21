using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class PaymentStatusSyncResultDto
    {
        public string Reference { get; set; }
        public string PreviousStatus { get; set; }
        public string CurrentStatus { get; set; }
        public bool StatusChanged { get; set; }
        public string FatouratiStatus { get; set; }
        public string DateStatut { get; set; }
        public string CodeReconciliation { get; set; }
        public string RefReglement { get; set; }
        public decimal MontantTotalTTC { get; set; }
        public string RefTxFatourati { get; set; }
        public DateTime SyncTimestamp { get; set; }
    }
}
