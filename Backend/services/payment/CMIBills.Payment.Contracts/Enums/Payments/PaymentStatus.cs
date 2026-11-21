using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Enums.Payments
{
    public enum PaymentStatus
    {
        Initiated,
        WaitingMethodSelection,
        MethodSelected,
        PushedWaitingApp2App,
        PushedWaitingFatourati,
        Completed,
        Failed,
        Canceled,
        Processing,
        Refunded,
        Autorized,
        Pending,
        Void,
        Reversal,
        Rejected
    }
}
