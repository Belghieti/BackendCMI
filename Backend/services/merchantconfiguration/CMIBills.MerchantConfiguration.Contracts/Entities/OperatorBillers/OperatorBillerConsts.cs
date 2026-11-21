namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public static class OperatorBillerConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "OperatorBiller." : string.Empty);
        }

        public const int RelationshipTypeMaxLength = 50;
    }
}