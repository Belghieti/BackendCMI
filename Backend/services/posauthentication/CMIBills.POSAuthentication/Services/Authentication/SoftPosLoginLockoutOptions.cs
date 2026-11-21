namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Deployment-time controls for the SoftPOS login lockouts.
    ///
    /// Bound from configuration section "SoftPosLoginLockout" (see CMIBillsPOSAuthenticationModule).
    /// </summary>
    public class SoftPosLoginLockoutOptions
    {
        /// <summary>
        /// Whether a breach of the aggregate per-origin failure counter REFUSES the login, as opposed
        /// to only raising a security event and letting the per-device lockout decide.
        ///
        /// DEFAULT FALSE, AND THE DEFAULT IS THE SAFE ONE. Read this before changing it.
        ///
        /// The counter is keyed on <c>Connection.RemoteIpAddress</c>. That is only a per-attacker
        /// partition if this service actually sees the client's address. Today it does not:
        /// POSAuthentication configures no forwarded-headers middleware, and WebGateway is the sole
        /// ingress with a /api/posauthentication/{**catch-all} route, so for every external caller
        /// RemoteIpAddress is the GATEWAY's address. The "per-origin" counter is therefore one global
        /// counter, and enforcing on it would mean any anonymous caller could post fifty bad bodies to
        /// the anonymous softpos-login endpoint and lock out every SoftPOS terminal in the fleet — a
        /// denial of service strictly worse than the code-space walk the counter exists to catch.
        ///
        /// Turn this on ONLY once the address this service sees is genuinely per-client — i.e. after
        /// ForwardedHeadersOptions is configured here with an explicit KnownProxies/KnownNetworks list
        /// (an unrestricted forwarded-headers setup is worse than none: X-Forwarded-For then becomes
        /// attacker-chosen, and a value the attacker chooses can be varied per request to evade the
        /// counter, or aimed at someone else's address to lock THEM out).
        ///
        /// While it is off, the burst is still counted and still logged as
        /// SOFTPOS_ORIGIN_FAILURE_BURST, so the walk is observable and alertable without being
        /// weaponisable.
        /// </summary>
        public bool EnforceOriginLockout { get; set; } = false;
    }
}
