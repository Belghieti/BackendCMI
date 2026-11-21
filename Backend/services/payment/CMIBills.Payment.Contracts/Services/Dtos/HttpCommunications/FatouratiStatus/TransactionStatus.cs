using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus
{
    public static class TransactionStatus
    {
        /// <summary>
        /// Status not recognized by creditor
        /// </summary>
        public const string AUTORISEE = "AUTORISEE";

        /// <summary>
        /// Payment request not yet received from channel
        /// </summary>
        public const string EN_ATTENTE_DE_PAIEMENT = "EN ATTENTE DE PAIEMENT";

        /// <summary>
        /// Transaction paid
        /// </summary>
        public const string REGLEE = "REGLEE";

        /// <summary>
        /// Transaction cancelled
        /// </summary>
        public const string ANNULEE = "ANNULEE";
    }
}
