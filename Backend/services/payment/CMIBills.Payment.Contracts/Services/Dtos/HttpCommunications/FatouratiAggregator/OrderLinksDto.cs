using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator
{
    public class OrderLinksDto
    {
        public string CallbackURL { get; set; }
        public string CancelURL { get; set; }
        [JsonPropertyName("s2sFailURL")]
        public string S2sFailURL { get; set; }
        public string CheckStatusURL { get; set; }
    }
}
