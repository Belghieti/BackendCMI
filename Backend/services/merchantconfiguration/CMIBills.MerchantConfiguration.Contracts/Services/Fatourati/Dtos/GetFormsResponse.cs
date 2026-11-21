using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Fatourati.Dtos
{
    public class GetFormsResponse
    {
        public string DateServeur { get; set; } = string.Empty;
        public string CodeRetour { get; set; } = string.Empty; // 3-digit return code
        public string Msg { get; set; } = string.Empty; // 50-char message
        public List<CreancierParam> CreancierParams { get; set; } = new();
        public int NbreParams { get; set; }
        public string RefTxFatourati { get; set; } = string.Empty;
        public string MAC { get; set; } = string.Empty;
    }


    public class CreancierParam
    {
        public string Libelle { get; set; } = string.Empty;
        public string NomChamp { get; set; } = string.Empty;
        public string TypeChamp { get; set; } = string.Empty;
        public List<string> ListVals { get; set; } = new();
        public string FormatChamp { get; set; } = string.Empty;
        public string TailleMin { get; set; } = string.Empty;
        public string TailleMax { get; set; } = string.Empty;
        public string Contrainte { get; set; } = string.Empty;
    }

}
