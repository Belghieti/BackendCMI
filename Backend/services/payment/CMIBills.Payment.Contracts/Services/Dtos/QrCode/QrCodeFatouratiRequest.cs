using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.QrCode
{
    public class QrCodeFatouratiRequest
    {
        [JsonPropertyName("f")]
        public string CreditorCode { get; set; }

        [JsonPropertyName("c")]
        public string DebtCode { get; set; }

        [JsonPropertyName("if")]
        public List<InputFormValDto> InputFormVals { get; set; }

        [JsonPropertyName("gp")]
        public List<GlobalParamDto>? GlobalParams { get; set; }
    }
}
