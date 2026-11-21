namespace CMIBills.AuthServer.Services
{
    /// <summary>
    /// Provides context for tracking the current client type during authentication.
    /// Used to set clientType claim in JWT based on which login endpoint is called.
    /// </summary>
    public interface IClientTypeContext
    {
        /// <summary>
        /// The client type for the current authentication request.
        /// Values: "SoftPOS", "ClassicPOS", "WebGateway", etc.
        /// Default: "ClassicPOS" (safe default for legacy clients)
        /// </summary>
        string CurrentClientType { get; set; }
    }
}
