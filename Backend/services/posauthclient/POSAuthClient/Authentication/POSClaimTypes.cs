namespace CMIBills.Authentication.POS.Authentication
{
    public static class POSClaimTypes
    {
        public const string TerminalId = "terminal_id";
        public const string SessionId = "session_id";
        public const string SessionToken = "session_token";
        public const string ExpiresAt = "expires_at";
        public const string AuthenticatedAt = "authenticated_at";
        public const string TrustLevel = "trust_level";
        public const string Permission = "permission";

        /// <summary>
        /// Client type carried by the terminal/session token (e.g. "SoftPOS", "ClassicPOS").
        /// Surfaced into the merged principal so the app-layer enforcer can read it on
        /// terminal-only requests. Matches the "clientType" claim key the enforcer/rules use.
        /// </summary>
        public const string ClientType = ClientTypeClaimReader.ClientTypeClaim;
    }
}
