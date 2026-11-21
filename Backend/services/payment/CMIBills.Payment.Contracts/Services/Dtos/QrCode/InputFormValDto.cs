using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.QrCode
{
    public class InputFormValDto
    {
        [JsonPropertyName("n")]
        public string Name { get; set; }

        [JsonPropertyName("v")]
        public string Value { get; set; }
    }
}
