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
    public class GetFatouratiImpayesRequest
    {
        public string? TypeCanal { get; set; } // 1 char (1=GAB, 2=Mobile, 3=Internet, 4=Agence)
        /// <summary>
        /// DEPRECATED. The server no longer trusts this value: the operator is derived from the named
        /// terminal's PDV (ADR-006, terminalCode -> PdvId -> PDV.ParentActorId -> Actor.Code) and it is
        /// the derived code that goes out as the Fatourati AquereurID and selects the MAC signing secret.
        /// The field is still accepted and compared for one release so that mismatches can be counted;
        /// every mismatch is logged with the correlation id.
        /// </summary>
        [Required]
        [Obsolete("Ignored by the server; the operator is derived from the terminal's PDV (ADR-006). " +
                  "Kept for one release for mismatch telemetry only. REMOVED IN RELEASE v1.1.0 (Epic 1 / S1.4).")]
        public string OperatorCode { get; set; } // 1-3 chars (operator/bank ID)

        /// <summary>
        /// The payment method as the platform's INTERNAL code — <c>1</c> card, <c>2</c> QR/Fatourati, <c>3</c> cash,
        /// <c>4</c> cheque (ADR-002). It is translated to Fatourati's own <c>modeID</c> only when the SOAP envelope
        /// is built. <c>2</c> is refused on this endpoint with <c>PAYMENT_UNSUPPORTED_PAYMENT_METHOD</c>: the
        /// platform never consults Fatourati for a QR payment.
        /// </summary>
        [Required]
        [RegularExpression(PaymentMethodCodes.Pattern, ErrorMessage = "PaymentMode must be an internal payment-method code: 1 (card), 2 (QR), 3 (cash) or 4 (cheque).")]
        public string PaymentMode { get; set; }
        [Required]
        public string TerminalCode { get; set; } // 1-20 chars (terminal/agency ID)
        [Required]
        public string BillerCode { get; set; } // 4-char creditor ID
        [Required]
        public string BillCode { get; set; } // 2-char debt ID
        [Required]
        public List<CreancierVal> CreancierVals { get; set; }
        [Required]
        public string PdvCode { get; set; }

        public string? RefTxSysPmt { get; set; } // 12-char payment system reference
        public string? RefTxFatourati { get; set; } // 12-char Fatourati reference
        public string? Outlet { get; set; } // 15-char acceptor ID
        public List<Param>? Params { get; set; } = new(); // Additional params

    }
}
