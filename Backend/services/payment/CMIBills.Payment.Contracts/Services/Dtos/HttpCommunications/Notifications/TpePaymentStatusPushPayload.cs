using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    public class TpePaymentStatusPushPayload : TpePushPayloadBase
    {
         public string PayloadType => "PaymentStatusUpdate";
         public string PaymentReference { get; set; }
         public string PaymentStatus { get; set; }
         public NotifyPaymentStatusDto Payload { get; set; }
    }
}
