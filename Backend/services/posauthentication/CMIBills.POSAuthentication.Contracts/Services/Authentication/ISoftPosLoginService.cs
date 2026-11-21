using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Core logic for the lighter SoftPOS login flow. Verifies the terminal exists and is a SoftPOS,
    /// binds the device on first login, and issues the same posauth session token a physical terminal
    /// receives from complete-auth (with clientType=SoftPOS). It deliberately SKIPS the RSA
    /// challenge-response used by hardware terminals. Fail-closed on every anomaly.
    /// </summary>
    public interface ISoftPosLoginService
    {
        /// <summary>
        /// Authenticate a SoftPOS terminal and issue a session token.
        /// Throws <see cref="Volo.Abp.BusinessException"/> (fail-closed) when the terminal is unknown,
        /// not a SoftPOS, or already bound to a different device.
        /// </summary>
        Task<AuthenticationResultDto> LoginAsync(SoftPosLoginRequestDto input);
    }
}
