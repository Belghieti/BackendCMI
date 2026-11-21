using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    public class TpeMethodSelectPayload : TpePushPayloadBase
    {
        [JsonPropertyName("payloadType")]
        public string PayloadType => "MethodSelection"; 

        [JsonPropertyName("payload")]
        public MethodSelectDto Payload { get; set; }
    }
}
