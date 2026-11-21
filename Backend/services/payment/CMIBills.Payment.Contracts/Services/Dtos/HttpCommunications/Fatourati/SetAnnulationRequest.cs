using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati
{
    public class SetAnnulationRequest: SetConfirmationRequest
    {
        /// <summary>
        /// 0 = Badge commerçant non exigé (annulation système/auto)
        /// 1 = Badge commerçant exigé (annulation manuelle)
        /// </summary>
        public string MerchantBadge { get; set; } = "1";

        /// <summary>
        /// Les quatre derniers chiffres de la carte de paiement.
        /// Obligatoire si merchantBadge = 0.
        /// Si renseigné, l'application monétique n'exige ni la présentation de la carte
        /// ni la saisie des quatre derniers chiffres.
        /// </summary>
        public string? Last4Digits { get; set; }
    }
}
