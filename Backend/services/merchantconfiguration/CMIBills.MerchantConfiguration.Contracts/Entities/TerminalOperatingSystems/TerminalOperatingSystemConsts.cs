namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public static class TerminalOperatingSystemConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "TerminalOperatingSystem." : string.Empty);
        }

        public const int NameMaxLength = 100;
        public const int VersionMaxLength = 50;
        public const int VendorMaxLength = 200;
        public const int ArchitectureMaxLength = 20;
        public const int SecurityLevelMaxLength = 20;
        public const int UpdateFrequencyMaxLength = 20;
        public const int LicenseTypeMaxLength = 20;
    }
}