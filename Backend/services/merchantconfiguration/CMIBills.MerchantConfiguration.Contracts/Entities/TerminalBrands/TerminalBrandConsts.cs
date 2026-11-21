namespace CMIBills.MerchantConfiguration.TerminalBrands
{
    public static class TerminalBrandConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "TerminalBrand." : string.Empty);
        }

        public const int NameMaxLength = 100;
        public const int ManufacturerMaxLength = 200;
        public const int CountryMaxLength = 100;
        public const int WebsiteMaxLength = 500;
        public const int SupportEmailMaxLength = 320;
        public const int SupportPhoneMaxLength = 20;
        public const int CertificationLevelMaxLength = 20;
    }
}