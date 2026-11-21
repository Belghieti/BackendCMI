namespace CMIBills.MerchantConfiguration.Operators
{
    public static class OperatorConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Operator." : string.Empty);
        }

        public const int ContactEmailMaxLength = 320;
        public const int ContactPhoneMaxLength = 20;
        public const int GovernmentLicenseMaxLength = 100;
        public const int RegulatoryBodyMaxLength = 200;
        public const int OperatingLicenseMaxLength = 100;
        public const int CompanySizeMaxLength = 50;
        public const int IndustryMaxLength = 100;
        public const int WebsiteMaxLength = 500;
        public const int MerchantCodeMaxLength = 6;
    }
}