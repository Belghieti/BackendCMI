namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public static class TerminalTypeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "TerminalType." : string.Empty);
        }

        public const int NameMaxLength = 100;
        public const int CategoryMaxLength = 50;
    }
}