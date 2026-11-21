using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class UpdatePaymentStatusDto
    {
        public string PaymentRef { get; set; }
        public bool IsSuccess { get; set; }
        public string? FailureReason { get; set; } 
        public string DateServeur { get; set; }
        // Optional: nullable so MVC doesn't require them. When empty/null they default
        // to "000000" (from config) in PaymentProcessingService.ApplyAuthorizationDefaults.
        public string? CodeAutorisation { get; set; }
        public string CanalId { get; set; }
        public decimal MontantTotalTTC { get; set; }
        public string? EmpreintPaiement { get; set; }
        public string? TicketPorteur { get; set; }
        public string? TicketCommercant { get; set; }
        public string? NumAutorisationPwcd { get; set; }

        /// <summary>
        /// 0 = Badge commerçant non exigé (annulation système/auto)
        /// 1 = Badge commerçant exigé (annulation manuelle)
        /// </summary>
        public string? MerchantBadge { get; set; }

        /// <summary>
        /// Les quatre derniers chiffres de la carte de paiement.
        /// Obligatoire si merchantBadge = 0.
        /// </summary>
        public string? Last4Digits { get; set; }
    }
}
