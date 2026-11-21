using System.ComponentModel.DataAnnotations;

namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    /// <summary>
    /// D1. The body of the authenticated re-key endpoint: the new public key a replaced or re-imaged
    /// device will sign its challenges with.
    ///
    /// <para>
    /// Deliberately carries NOTHING else. A re-key changes exactly one column, and adding the serial
    /// or the imprint here would recreate at the back office the very thing enrolment was just stopped
    /// from doing anonymously — rewriting a terminal's hardware identity through a side door. The
    /// serial has its own provisioning endpoints and the imprint is derived, never supplied.
    /// </para>
    /// </summary>
    public class RekeyTerminalDto
    {
        /// <summary>
        /// The new RSA public key (PEM). Validated for format and key size before it is stored, so a
        /// malformed key is refused at the back office instead of bricking the terminal at its next
        /// login. Same length bound as <c>TerminalVerificationRequestDto.PublicKey</c>.
        /// </summary>
        [Required]
        [StringLength(2048)]
        public string PublicKey { get; set; } = null!;
    }
}
