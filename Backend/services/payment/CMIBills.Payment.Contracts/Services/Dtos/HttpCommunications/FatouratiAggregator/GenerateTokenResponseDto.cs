using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator
{
    public class GenerateTokenResponseDto
    {
        public string OrderId { get; set; }
        public string TokenRef { get; set; }
        public string QrCode { get; set; }
        public List<ExtraDataDto> ExtraData { get; set; }
        public string Status { get; set; }
    }
}
