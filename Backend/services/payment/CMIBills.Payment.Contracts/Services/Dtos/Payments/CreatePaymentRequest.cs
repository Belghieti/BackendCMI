using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class CreatePaymentRequest
    {
        [Required]
        public string TypeCanal { get; set; } 
        /// <summary>
        /// DEPRECATED. The server no longer trusts this value: the operator is derived from the named
        /// terminal's PDV (ADR-006, terminalCode -> PdvId -> PDV.ParentActorId -> Actor.Code) and it is
        /// the derived code that is persisted on the payment and signs the outbound Fatourati call.
        /// The field is still accepted and compared for one release so that mismatches can be counted;
        /// every mismatch is logged with the correlation id.
        /// </summary>
        [Required]
        [Obsolete("Ignored by the server; the operator is derived from the terminal's PDV (ADR-006). " +
                  "Kept for one release for mismatch telemetry only. REMOVED IN RELEASE v1.1.0 (Epic 1 / S1.4).")]
        public string OperatorCode { get; set; }

        /// <summary>
        /// The payment method as the platform's INTERNAL code — <c>1</c> card, <c>2</c> QR/Fatourati, <c>3</c> cash,
        /// <c>4</c> cheque (ADR-002). Stored as-is on the payment; translated to Fatourati's <c>modeID</c> only
        /// when a SOAP envelope is built.
        /// </summary>
        [Required]
        [RegularExpression(PaymentMethodCodes.Pattern, ErrorMessage = "PaymentMode must be an internal payment-method code: 1 (card), 2 (QR), 3 (cash) or 4 (cheque).")]
        public string PaymentMode { get; set; }
        [Required]
        public string TerminalCode { get; set; }
        [Required]
        public string BillerCode { get; set; } 
        [Required]
        public string BillCode { get; set; }
        [Required]
        public List<ImpayeParam> Articles { get; set; }
        [Required]
        public string PdvCode { get; set; }
        public string? RefTxSysPmt { get; set; } 
        [Required]
        public string RefTxFatourati { get; set; } 
        [Required]
        public decimal TotalAmountTTC { get; set; }
        public string? Outlet { get; set; }
        public string? CodeDevise { get; set; }
        public string? TokenRef { get; set; }
        public string? OrderId { get; set; }
        public List<Param>? Params { get; set; } = new(); // Additional params
        public string? PaymentType { get; set; } = "Extractive";
        public bool? IsTotal { get; set; } = true;
    }
}
