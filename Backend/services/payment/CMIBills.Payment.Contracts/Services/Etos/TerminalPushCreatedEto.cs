using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.EventBus;

namespace CMIBills.Payment.Services.Etos
{
    [EventName("Terminal.Push.Created")]
    public class TerminalPushCreatedEto
    {
        public Guid PushId { get; set; } = Guid.NewGuid();
        public Guid? TerminalId { get; set; }
        public string PushType { get; set; } // "Selection" or "Payment"
        public string PayloadJson { get; set; }
        public Guid? PaymentId { get; set; }
        public string PaymentReference { get; set; }
    }

}
