namespace CMIBills.POSAuthentication.Terminals
{
    public static class TerminalConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Terminal." : string.Empty);
        }

        public const int SerialNumberMaxLength = 100;
        public const int MacAddressMaxLength = 17;
        public const int IpAddressMaxLength = 45;
        public const int ConfigurationHashMaxLength = 64;

        public const string ActorTypeTerminal = "TERMINAL";

        /// <summary>
        /// MULTI-MERCHANT (S3.1). The prefix of the <c>ExternalTerminalId</c> a Host is given when the
        /// caller supplies none: <c>DEV-{serial}</c>.
        ///
        /// <para>
        /// A host has no CMI terminal code of its own — it never settles anything, so CMI never issues
        /// it one; the hosted rows carry the real codes. It still needs a unique, non-empty code,
        /// because every id-keyed read and both unique indexes assume one, so it is derived from the
        /// only identity a box does have: its serial number. The prefix keeps a synthesised device
        /// code visibly distinct from a code CMI issued.
        /// </para>
        /// </summary>
        public const string HostExternalTerminalIdPrefix = "DEV-";
    }
}