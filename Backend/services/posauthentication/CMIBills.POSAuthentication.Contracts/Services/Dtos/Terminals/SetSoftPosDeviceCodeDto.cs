using System.ComponentModel.DataAnnotations;
using CMIBills.POSAuthentication.Terminals;

namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    /// <summary>
    /// Authenticated back-office request to provision/change the device code (Android ANDROID_ID) of a
    /// SoftPOS terminal. The value is stored as the terminal SerialNumber and is what the anonymous
    /// SoftPOS login flow later matches against (login never writes it).
    /// </summary>
    public class SetSoftPosDeviceCodeDto
    {
        /// <summary>The device code (ANDROID_ID) to register as the SoftPOS terminal's SerialNumber.</summary>
        [Required]
        [StringLength(TerminalConsts.SerialNumberMaxLength)]
        public string SerialNumber { get; set; } = null!;
    }
}
