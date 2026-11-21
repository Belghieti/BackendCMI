using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati
{
    public class SetConfirmationResponse
    {
        public string DateServeur { get; set; }
        public string RefTxSysPmt { get; set; }
        public string CodeRetour { get; set; }
        public decimal MontantTotalTTC { get; set; }
        public string CodeReconciliation { get; set; }
        public string CodeAutorisation { get; set; }
        public string Msg { get; set; }
        public string RefReglement { get; set; } 
        public string CodeDevise { get; set; }
        public List<Param> Params { get; set; } = new();
        public string MAC { get; set; }
    }
}
