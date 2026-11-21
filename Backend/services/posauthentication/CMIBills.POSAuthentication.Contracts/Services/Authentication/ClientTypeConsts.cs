namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Canonical client-type values baked into the posauth session token as the "clientType" claim.
    /// These MUST match the rule keys in the POSAuthClient ConditionalAuthorization options
    /// (payment/merchantconfiguration appsettings) and the values the app-layer enforcer keys on.
    /// </summary>
    public static class ClientTypeConsts
    {
        /// <summary>The JWT claim key carrying the client type in the session token.</summary>
        public const string ClaimName = "clientType";

        /// <summary>Software POS on a mobile device (lighter enrollment, no physical terminal).</summary>
        public const string SoftPos = "SoftPOS";

        /// <summary>Physical hardware terminal (classic TPE) authenticated via the RSA challenge flow.</summary>
        public const string ClassicPos = "ClassicPOS";
    }
}
