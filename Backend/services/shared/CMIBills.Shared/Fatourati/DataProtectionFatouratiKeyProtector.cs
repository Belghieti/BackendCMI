using Microsoft.AspNetCore.DataProtection;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Shared.Fatourati
{
    /// <summary>
    /// ASP.NET Core Data Protection based implementation of
    /// <see cref="IFatouratiKeyProtector"/>. Uses the host's
    /// <see cref="IDataProtectionProvider"/> (typically backed by Redis in CMIBills)
    /// to encrypt/decrypt Fatourati secret keys.
    ///
    /// DEPRECATED: superseded by <see cref="AesGcmFatouratiKeyProtector"/> (stable config-provided
    /// key, no Redis/DP-ring dependency). Kept for reference/fallback only. The
    /// <c>ISingletonDependency</c> marker is intentionally removed so ABP does NOT auto-register it
    /// (the AES protector is the active <see cref="IFatouratiKeyProtector"/>).
    /// </summary>
    public class DataProtectionFatouratiKeyProtector : IFatouratiKeyProtector /*, ISingletonDependency*/
    {
        // Purpose string is intentionally inlined here to avoid a Shared -> MerchantConfiguration.Contracts coupling.
        // MUST match CMIBills.MerchantConfiguration.FatouratiSystemKeys.FatouratiSystemKeyConsts.DataProtectionPurpose.
        private const string ProtectorPurpose = "CMIBills.Fatourati.SystemKey.v1";

        private readonly IDataProtector _protector;

        public DataProtectionFatouratiKeyProtector(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector(ProtectorPurpose);
        }

        public string Protect(string plainSecret)
        {
            return _protector.Protect(plainSecret);
        }

        public string Unprotect(string encryptedSecret)
        {
            return _protector.Unprotect(encryptedSecret);
        }
    }
}
