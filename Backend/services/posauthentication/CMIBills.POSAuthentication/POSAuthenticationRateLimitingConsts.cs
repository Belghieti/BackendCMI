namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Rate-limiting policy names for the POSAuthentication service.
    /// </summary>
    public static class POSAuthenticationRateLimitingConsts
    {
        /// <summary>
        /// Per-source-IP fixed-window limiter for the anonymous SoftPOS login endpoint. Complements the
        /// per-terminal failed-attempt lockout enforced in <c>SoftPosLoginService</c>.
        /// </summary>
        public const string SoftPosLoginPolicy = "SoftPosLogin";
    }
}
