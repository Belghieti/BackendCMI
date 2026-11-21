using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati
{
    public class SetConfirmationRequest : FatouratiBaseRequest
    {
        public string CreancierID { get; set; }
        public string CreanceID { get; set; }
        public string CodeReconciliation { get; set; }
        public string RefTxFatourati { get; set; }
        public string MontantTotalTTC { get; set; }
        public string CodeAutorisation { get; set; } // 6-char auth code
        public string EmpreintPaiement { get; set; } // 4-char initiator ID
        public bool PaiementTotal { get; set; } // 0=partial, 1=total
        public List<ArticleSelectionne> ListeArticlesSelectionnes { get; set; } = new();
        public List<Param> Params { get; set; } = new();
        public string Outlet { get; set; }
        public string Location { get; set; }
        public string CodeDevise { get; set; }
    }
}
