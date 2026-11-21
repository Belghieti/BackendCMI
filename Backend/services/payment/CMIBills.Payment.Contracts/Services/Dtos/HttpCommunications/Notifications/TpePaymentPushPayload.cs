using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    public class TpePaymentPushPayload : TpePushPayloadBase
    {
        public string PayloadType => "PaymentPush";

        public string PaymentReference { get; set; }
        public string PaymentMethode { get; set; }
        public GetImpayesResponse Payload { get; set; }
    }
}
