using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// DTO for verifying an existing terminal against PDV and status,
    /// and updating its imprint and public key.
    ///
    /// <para>
    /// MULTI-MERCHANT (S4.1) - this request has TWO shapes, told apart by one thing only:
    /// whether <see cref="HostedTerminals"/> is present.
    /// </para>
    ///
    /// <list type="bullet">
    /// <item>
    /// <b>Absent (null)</b> - the single-terminal shape, unchanged since before multi-merchant
    /// existed and byte-identical to it. <see cref="TerminalCode"/> names one terminal,
    /// <see cref="PdvCode"/> names its merchant, and the two must agree.
    /// </item>
    /// <item>
    /// <b>Present (including empty)</b> - the box shape. The top level describes the HOST, the
    /// array describes the merchants standing on it. A host has no merchant of its own, so
    /// <see cref="PdvCode"/> is neither required nor read here.
    /// </item>
    /// </list>
    /// </summary>
    public class TerminalVerificationRequestDto : IValidatableObject
    {
        /// <summary>
        /// Terminal code (serial number) to identify the terminal.
        /// In the box shape this is the host's code, and it is the fallback identifier: a host
        /// created without an explicit code carries <c>DEV-{serial}</c> (S3.1). Prefer
        /// <see cref="SerialNumber"/>, which is what the box actually knows about itself.
        /// </summary>
        [Required]
        [StringLength(100)]
        public string TerminalCode { get; set; } = null!;

        /// <summary>
        /// PDV code to verify remotely.
        ///
        /// <para>
        /// Required in the single-terminal shape - enforced by <see cref="Validate"/> rather than by
        /// <c>[Required]</c>, because a HOST has no merchant at all and must be able to omit it.
        /// Not read in the box shape: there the merchants are the array entries, each with its own
        /// PDV code.
        /// </para>
        /// </summary>
        [StringLength(100)]
        public string? PdvCode { get; set; }

        /// <summary>
        /// New hardware imprint to set on the terminal
        /// </summary>
        [Required]
        [StringLength(1024)]
        public string Imprint { get; set; } = null!;

        /// <summary>
        /// New public key to set on the terminal
        /// </summary>
        [Required]
        [StringLength(2048)]
        public string PublicKey { get; set; } = null!;

        /// <summary>
        /// MULTI-MERCHANT (S4.1 / D0). Hardware serial of the box, as app2app reports it. When
        /// supplied it IDENTIFIES the terminal being enrolled - the row whose
        /// <c>Terminal.SerialNumber</c> equals it - which is what lets a host enrol at all: a host
        /// has no CMI terminal code of its own, only the hardware identity it owns.
        ///
        /// <para>
        /// Optional, and blank means "identify me by <see cref="TerminalCode"/> as before". It is an
        /// identifier, never a proof: the proof stays <see cref="Imprint"/>, recomputed server-side
        /// from the serial and MAC address already stored on the row (D0).
        /// </para>
        /// </summary>
        [StringLength(100)]
        public string? SerialNumber { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (S4.1). The merchants this box will act for, or null.
        ///
        /// <para>
        /// <b>Null is what keeps the fleet safe.</b> Every terminal in production today sends no such
        /// field, lands in the single-terminal shape and is handled by exactly the code that handled
        /// it before this feature existed.
        /// </para>
        ///
        /// <para>
        /// An EMPTY array is not the same as no array: it is a box explicitly declaring it carries no
        /// merchant yet - provisioned but not sold - and it is accepted.
        /// </para>
        ///
        /// <para>
        /// This is a DECLARATION TO VERIFY, not a binding to write. Each entry is checked against the
        /// row the back office already provisioned; nothing here creates, re-homes or unbinds
        /// anything. An entry missing from a later request therefore does NOT detach that merchant -
        /// detaching is a back-office action (S3.6).
        /// </para>
        /// </summary>
        public List<HostedTerminalReferenceDto>? HostedTerminals { get; set; }

        /// <summary>True when this request is the box shape (S4.1).</summary>
        public bool DeclaresHostedTerminals => HostedTerminals != null;

        /// <summary>
        /// The one rule <c>[Required]</c> cannot express: <see cref="PdvCode"/> is mandatory in the
        /// single-terminal shape and meaningless in the box shape.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!DeclaresHostedTerminals && string.IsNullOrWhiteSpace(PdvCode))
            {
                yield return new ValidationResult(
                    "The PdvCode field is required.",
                    new[] { nameof(PdvCode) });
            }
        }
    }
}
