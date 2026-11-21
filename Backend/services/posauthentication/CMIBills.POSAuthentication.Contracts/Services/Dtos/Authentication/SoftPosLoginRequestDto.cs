using System.ComponentModel.DataAnnotations;
using CMIBills.POSAuthentication.Terminals;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Request for the lighter SoftPOS login flow (POST api/posauthentication/terminals/softpos-login).
    /// SoftPOS has no physical terminal and skips the RSA challenge-response used by hardware TPEs:
    /// the terminal is provisioned in the back office with an empty SerialNumber/Imprint and is
    /// "bound" to a device on first login. On success it is issued the SAME posauth session token a
    /// physical terminal receives from complete-auth, so all downstream authorization is identical.
    /// </summary>
    public class SoftPosLoginRequestDto
    {
        /// <summary>
        /// Optional. A SoftPOS device only holds its own device code (SerialNumber); the terminal
        /// reference (ExternalTerminalId) is back-office data the device does not have at login, so it
        /// is NOT required. Kept for backward compatibility only; the terminal is resolved by
        /// SerialNumber and its code is RETURNED in the response.
        /// </summary>
        [StringLength(TerminalConsts.SerialNumberMaxLength)]
        public string? TerminalCode { get; set; }

        /// <summary>
        /// The device code (stable device identifier, e.g. ANDROID_ID) provisioned onto the SoftPOS
        /// terminal by the back office. This is the SOLE login identifier — it is globally unique per
        /// terminal, so it both identifies and authenticates the device.
        /// </summary>
        [Required]
        [StringLength(TerminalConsts.SerialNumberMaxLength)]
        public string SerialNumber { get; set; } = null!;

        /// <summary>
        /// Optional device MAC address, folded into the hardware imprint (mirrors the physical flow).
        /// </summary>
        [StringLength(TerminalConsts.MacAddressMaxLength)]
        public string? MacAddress { get; set; }
    }
}
