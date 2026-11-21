namespace CMIBills.AuthServer.Services
{
    /// <summary>
    /// Scoped context for tracking client type during the current HTTP request.
    /// This allows login endpoints to signal which client type they are handling,
    /// so that claims factories can include the clientType claim in the JWT.
    /// Registered as Scoped in CMIBillsAuthServerModule to ensure the value persists
    /// throughout the request lifecycle.
    /// </summary>
    public class ClientTypeContext : IClientTypeContext
    {
        /// <summary>
        /// Gets or sets the current client type.
        /// Default is "ClassicPOS" (safe default - requires both user and terminal auth).
        /// </summary>
        public string CurrentClientType { get; set; } = "ClassicPOS";
    }
}
