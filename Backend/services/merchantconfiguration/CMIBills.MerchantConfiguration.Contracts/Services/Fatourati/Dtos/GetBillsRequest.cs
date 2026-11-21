using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Fatourati.Dtos
{
    public class GetBillsRequest : GetBillersRequest
    {
        public string CreancierID { get; set; }
    }
}
