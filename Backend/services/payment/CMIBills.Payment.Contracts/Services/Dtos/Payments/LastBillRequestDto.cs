using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class LastBillRequestDto
    {
        public string PdvCode { get; set; }

        public string TerminalId { get; set; }

        public string SerialNumber { get; set; }
    }
}
