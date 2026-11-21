namespace CMIBills.MerchantConfiguration.Billers
{
    public static class BillerConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Biller." : string.Empty);
        }

        public const int BusinessTypeMaxLength = 50;
        public const int VatNumberMaxLength = 50;
        public const int BankAccountNumberMaxLength = 100;
        public const int BankNameMaxLength = 200;
        public const int IbanMaxLength = 34;
        public const int SwiftMaxLength = 11;
        public const int RiskLevelMaxLength = 20;
        public const int KycStatusMaxLength = 20;
        public const int FatouratiIdMaxLength = 100;
    }
}