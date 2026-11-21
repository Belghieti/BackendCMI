namespace CMIBills.MerchantConfiguration.OperatorTypes
{
    public static class OperatorTypeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "OperatorType." : string.Empty);
        }

        public const int CodeMaxLength = 50;
        public const int LabelMaxLength = 100;
    }
}