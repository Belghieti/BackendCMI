using System.ComponentModel.DataAnnotations;

namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    /// <summary>
    /// The body of the authenticated public-key RESET: the key currently on file, echoed back as a
    /// confirmation of which terminal is being unbound.
    ///
    /// <para>
    /// It is an interlock, not a credential. A public key is public — the back office can read it off
    /// the row it is about to clear — so this proves nothing about who is calling. What it does prove
    /// is that the caller is looking at the terminal they think they are: reset is destructive (the
    /// device cannot log in again until it re-enrols), and a mistyped id would otherwise silently
    /// unbind a working terminal somewhere else in the fleet. Authorization is the
    /// <c>Terminals.Edit</c> permission and the actor-scope check on the endpoint; this is the
    /// "type the name to confirm" step.
    /// </para>
    /// </summary>
    public class ResetTerminalPublicKeyDto
    {
        /// <summary>
        /// The public key currently stored for this terminal. Compared with the same normalisation
        /// enrolment uses, so PEM armour, line endings and wrapping do not matter — only the key
        /// material does.
        /// </summary>
        [Required]
        [StringLength(2048)]
        public string CurrentPublicKey { get; set; } = null!;
    }
}
