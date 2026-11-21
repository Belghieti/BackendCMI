using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati
{
    public class GetImpayesResponse
    {
        public string DateServeur { get; set; }
        public string RefTxFatourati { get; set; }
        public string CodeRetour { get; set; } // 3-digit return code
        public string Msg { get; set; } // 50-char message
        public string TypeFrais { get; set; } // "commission", "forfait", "forfait_facture"
        public string ValeurFrais { get; set; }
        public string SeuilMinimal { get; set; }
        public List<GlobalParam> GlobalParams { get; set; } = new();
        public string CodeDevise { get; set; }
        public int NbreCreances { get; set; }
        public decimal MontantTotalTTC { get; set; }
        public List<ImpayeParam> ImpayesParams { get; set; } = new();
        public string MAC { get; set; }
    }
}
