using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus
{
    public class TransactionStatusResponseDto
    {
        /// <summary>
        /// Transaction status: AUTORISEE, EN ATTENTE DE PAIEMENT, REGLEE, ANNULEE
        /// </summary>
        public string Statut { get; set; }

        /// <summary>
        /// Status date in format yyyyMMddhhmmss
        /// </summary>
        public string DateStatut { get; set; }

        /// <summary>
        /// Reconciliation code in format yyyyMMdd
        /// </summary>
        public string CodeReconciliation { get; set; }

        /// <summary>
        /// Creditor settlement reference
        /// </summary>
        public string RefReglement { get; set; }

        /// <summary>
        /// Total amount including tax
        /// </summary>
        public decimal MontantTotalTTC { get; set; }

        /// <summary>
        /// Fatourati transaction reference (12 characters)
        /// </summary>
        public string RefTxFatourati { get; set; }

        /// <summary>
        /// Payment system transaction reference (max 50 characters)
        /// </summary>
        public string RefTxSysPmt { get; set; }
    }
}
