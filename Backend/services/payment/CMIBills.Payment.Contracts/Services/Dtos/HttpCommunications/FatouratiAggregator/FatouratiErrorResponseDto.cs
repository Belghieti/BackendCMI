using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator
{
    public class FatouratiErrorResponseDto
    {
        public string Code { get; set; }
        public string Message { get; set; }
        public string Reference { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
