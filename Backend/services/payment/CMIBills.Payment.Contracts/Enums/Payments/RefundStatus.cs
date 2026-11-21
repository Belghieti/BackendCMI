using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Enums.Payments
{
    public enum RefundStatus
    {
        Requested = 0,      // Created, waiting for approval
        Approved = 1,       // Validated for processing
        Processing = 2,     // Sent to gateway, waiting response
        Completed = 3,      // Confirmed success
        Failed = 4,         // Gateway or system failure
        Rejected = 5,       // Denied (policy or manual)
        Cancelled = 6       // Aborted before execution
    }
}
