namespace CMIBills.MerchantConfiguration.PdvTypes
{
    public static class PdvTypeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "PdvType." : string.Empty);
        }

        public const int CodeMaxLength = 50;
        public const int LabelMaxLength = 100;
    }
}