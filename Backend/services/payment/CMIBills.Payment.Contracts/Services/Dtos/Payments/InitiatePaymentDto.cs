using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{

    public class InitiatePaymentDto
    {
        public string MerchantCode { get; set; } = null!;   // marchand
        public string Store { get; set; } = null!;          // magasin/agence
        public string PdvCode { get; set; } = null!;        // Point de vente du TPE
        public string TerminalId { get; set; } = null!;     // Code logique/identifiant du terminal
        public string CashierId { get; set; } = null!;      // numéro de caisse
        public string TokenRef { get; set; } = null!;       // Le token de paiement
        public string QrCode { get; set; } = null!;         // Le qrcode du token
        public decimal TotalAmount { get; set; }            // Montant du token
        public string Currency { get; set; } = null!;       // Devise
        public string SerialNumber { get; set; } = null!;   // Numéro de série
        public string? PaymentMethod { get; set; } = null!;  // Méthode de paiement
        public string PaymentMode { get; set; } = null!;    // Mode de paiement
        public string OrderId { get; set; } = null!;        // Numéro de commande
        public string CreancierId { get; set; } = null!;    // Le code du créancier
        public string CreanceId { get; set; } = null!;      // Le code de la créance
    }
}
