namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public static class FatouratiSystemKeyConsts
    {
        private const string DefaultSorting = "{0}AquereurID, {0}TypeCanal, {0}ModeID";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "FatouratiSystemKey." : string.Empty);
        }

        public const int AquereurIDMaxLength = 8;
        public const int TypeCanalMaxLength = 4;
        public const int ModeIDMaxLength = 4;
        public const int LabelMaxLength = 128;
        public const int EncryptedSecretKeyMaxLength = 2048;

        public const string DataProtectionPurpose = "CMIBills.Fatourati.SystemKey.v1";
    }
}
