using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;
using CMIBills.MerchantConfiguration.Consts;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Bills
{
    public class GetBillsWithPaginationRequest : PagedAndSortedResultRequestDto
    {
        /// <summary>
        /// The payment method as the platform's INTERNAL code — <c>1</c> card, <c>2</c> QR/Fatourati, <c>3</c> cash,
        /// <c>4</c> cheque (ADR-002). Translated to Fatourati's <c>modeID</c> only when the SOAP envelope is built;
        /// a code the boundary cannot translate answers 400 <c>PAYMENT_UNSUPPORTED_PAYMENT_METHOD</c>.
        /// </summary>
        [Required]
        [RegularExpression(FatouratiConsts.PaymentMethodCodePattern, ErrorMessage = "PaymentMode must be an internal payment-method code: 1 (card), 2 (QR), 3 (cash) or 4 (cheque).")]
        public required string PaymentMode { get; set; }
        [Required]
        /// <summary>
        /// DEPRECATED. The server no longer trusts this value: the operator is derived from the named
        /// terminal's PDV (ADR-006, terminalCode -> PdvId -> PointsOfServices.ParentActorId -> Actors.Code)
        /// and it is the derived code that goes out as the Fatourati AquereurID and selects the MAC signing
        /// secret. The field is still accepted and compared for one release so that mismatches can be
        /// counted; every mismatch is logged.
        /// </summary>
        [Obsolete("Ignored by the server; the operator is derived from the terminal's PDV (ADR-006). " +
                  "Kept for one release for mismatch telemetry only. REMOVED IN RELEASE v1.1.0 (Epic 1 / S1.4).")]
        public required string OperatorCode { get; set; }
        [Required]
        public required string TerminalCode { get; set; }
        [Required]
        public required string BillerCode { get; set; }
        [Required]
        public string PdvCode { get; set; }

        public string? BillCategory { get; set; }

        public bool IncludeInactive { get; set; } = false;

        public GetBillsWithPaginationRequest()
        {
            MaxResultCount = 20;
            Sorting = "Actor.Name";
        }
    }
}
