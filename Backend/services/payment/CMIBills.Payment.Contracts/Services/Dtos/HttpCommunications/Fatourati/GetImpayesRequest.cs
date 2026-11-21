using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati
{
    public class GetImpayesRequest : FatouratiBaseRequest
    {
        public string CreancierID { get; set; } // 4-char creditor ID
        public string CreanceID { get; set; } // 2-char debt ID
        public List<CreancierVal> CreancierVals { get; set; } = new();
        public string RefTxFatourati { get; set; } // 12-char Fatourati reference
        public string Outlet { get; set; } // 15-char acceptor ID
        public string Location { get; set; } // 40-char terminal location
        public List<Param> Params { get; set; } = new(); // Additional params
    }

}
