using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Fatourati.Dtos
{
    public class GetBillsResponse
    {
        public string DateServeur { get; set; }
        public string CodeRetour { get; set; } // 3-digit return code
        public string Msg { get; set; } // 50-char message
        public List<ListeCreance> ListeCreances { get; set; } = new();
        public int NbreCreances { get; set; }
        public string MAC { get; set; }
    }

    

    public class ListeCreance
    {
        public string NomCreance { get; set; }
        public string CodeCreance { get; set; }
    }
}
