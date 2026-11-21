using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace CMIBills.MerchantConfiguration.Services.Fatourati.Dtos
{

    public class GetBillersResponse
    {
        public string DateServeur { get; set; }
        public string CodeRetour { get; set; } // 3-digit return code
        public string Msg { get; set; } // 50-char message
        public List<ListeCreancier> ListeCreanciers { get; set; } = new();
        public int NbreCreanciers { get; set; }
        public string MAC { get; set; }
    }

    public class Param
    {
        public string Libelle { get; set; }
        public string NomChamp { get; set; }
        public string ValeurChamp { get; set; }
    }

    public class ListeCreancier
    {
        public string NomCreancier { get; set; }
        public string CodeCreancier { get; set; }
        public string DescriptionCreancier { get; set; }
        public string LogoPath { get; set; }
        public string SiteWeb { get; set; }
        public List<Param> Params { get; set; }
    }
}

