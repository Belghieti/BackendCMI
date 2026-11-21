namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Business-exception codes for the SoftPOS login flow. Values follow the existing
    /// "POSAuth:*" convention and have matching localization entries in the POSAuthentication resource.
    /// </summary>
    public static class SoftPosLoginErrorCodes
    {
        // D6. TerminalNotFound ("POSAuth:SoftPos:TerminalNotFound") and NotActivated
        // ("POSAuth:SoftPos:NotActivated") used to live here and are GONE, along with their
        // localization entries.
        //
        // Neither was reachable any more. Once login became resolve-BY-device-code, "no terminal
        // carries this code" and "the code is wrong" collapsed into the same branch - which is
        // precisely what stops the endpoint being an enumeration oracle - and both now answer
        // DeviceMismatch. A terminal with no provisioned device code is likewise not a state that can
        // be reported: it is simply unmatchable by any non-empty code, and the empty code is refused
        // by Check.NotNullOrWhiteSpace before any lookup.
        //
        // Deleted rather than [Obsolete]-marked: they are not part of a published contract. Nothing
        // outside this service names either constant or either string - not the three apps that
        // reference these Contracts, not POSAuthClient - and a switch on a code no path can raise is a
        // branch that reads as live and can never run.

        /// <summary>The terminal exists but is NOT a SoftPOS (a physical terminal cannot use this flow).</summary>
        public const string NotSoftPos = "POSAuth:SoftPos:NotSoftPosTerminal";

        /// <summary>The presented device code does not match the provisioned device.</summary>
        public const string DeviceMismatch = "POSAuth:SoftPos:DeviceMismatch";

        /// <summary>
        /// The terminal matched but its companion Actor (MerchantConfiguration source of truth for
        /// "terminal enabled") is disabled. Fail-closed: a disabled terminal must not obtain a session.
        /// </summary>
        public const string TerminalNotActive = "POSAuth:SoftPos:TerminalNotActive";

        /// <summary>Too many failed login attempts for this terminal; temporarily locked out.</summary>
        public const string LockedOut = "POSAuth:SoftPos:LockedOut";
    }
}
