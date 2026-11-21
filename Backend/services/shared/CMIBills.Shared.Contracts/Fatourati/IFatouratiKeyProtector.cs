namespace CMIBills.Shared.Fatourati
{
    /// <summary>
    /// Symmetric encryption wrapper used to protect Fatourati secret keys
    /// at rest and during transport between services.
    /// </summary>
    public interface IFatouratiKeyProtector
    {
        /// <summary>Encrypt a plain secret. Returns an opaque protected blob.</summary>
        string Protect(string plainSecret);

        /// <summary>Decrypt a protected blob back to the plain secret.</summary>
        string Unprotect(string encryptedSecret);
    }
}
