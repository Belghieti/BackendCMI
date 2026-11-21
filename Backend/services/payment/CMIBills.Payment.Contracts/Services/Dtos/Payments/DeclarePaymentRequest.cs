using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class DeclarePaymentRequest
    {
        public string? TypeCanal { get; set; }

        /// <summary>
        /// DEPRECATED. The server no longer trusts this value: the operator is derived from the named
        /// terminal's PDV (ADR-006, terminalCode -> PdvId -> PDV.ParentActorId -> Actor.Code) and it is
        /// the derived code that is persisted on the payment and signs the outbound Fatourati call.
        /// The field is still accepted and compared for one release so that mismatches can be counted;
        /// every mismatch is logged with the correlation id.
        /// </summary>
        [Obsolete("Ignored by the server; the operator is derived from the terminal's PDV (ADR-006). " +
                  "Kept for one release for mismatch telemetry only. REMOVED IN RELEASE v1.1.0 (Epic 1 / S1.4).")]
        public string OperatorCode { get; set; }

        /// <summary>
        /// The payment method as the platform's INTERNAL code — <c>1</c> card, <c>2</c> QR/Fatourati, <c>3</c> cash,
        /// <c>4</c> cheque (ADR-002). Translated to the aggregator's <c>paymentMode</c> on the token request and to
        /// Fatourati's <c>modeID</c> on the SOAP envelope, nowhere else.
        /// </summary>
        [RegularExpression(PaymentMethodCodes.Pattern, ErrorMessage = "PaymentMode must be an internal payment-method code: 1 (card), 2 (QR), 3 (cash) or 4 (cheque).")]
        public string PaymentMode { get; set; }
        public string TerminalCode { get; set; }
        public string BillerCode { get; set; }
        public string BillCode { get; set; }
        public string PdvCode { get; set; }
        public List<FormValueDto> FormValues { get; set; } = new();
    }
}
