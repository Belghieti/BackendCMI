using System.ComponentModel.DataAnnotations;

namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// MULTI-MERCHANT (S4.1). One merchant the enrolling box declares it will act for: the pair
    /// <c>(TerminalCode, PdvCode)</c> and nothing else.
    ///
    /// <para>
    /// Deliberately NOT a create request. Every field a hosted row has - its host, its merchant, its
    /// inherited terminal type - is decided in the back office when the row is provisioned (S3.1 /
    /// S3.6). Enrolment only <b>verifies</b> that what the box says matches what the back office
    /// already recorded, which is why this DTO carries no imprint, no serial, no public key and no
    /// host id: a box that could send those could re-home a merchant by enrolling.
    /// </para>
    ///
    /// <para>
    /// Both fields are the codes the box already knows - the CMI terminal code it prints on a receipt
    /// and the PDV code it settles under - so the box needs no server-side identifier to build one.
    /// </para>
    /// </summary>
    public class HostedTerminalReferenceDto
    {
        /// <summary>
        /// CMI terminal code of the hosted row (<c>Terminal.ExternalTerminalId</c>).
        /// </summary>
        [Required]
        [StringLength(100)]
        public string TerminalCode { get; set; } = null!;

        /// <summary>
        /// PDV code of the merchant that row bills for. Resolved over gRPC and checked against the
        /// row's stored <c>PdvId</c>; the box does not get to choose the merchant here.
        /// </summary>
        [Required]
        [StringLength(100)]
        public string PdvCode { get; set; } = null!;
    }
}
