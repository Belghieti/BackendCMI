namespace CMIBills.MerchantConfiguration.BillGroups
{
    public static class BillGroupConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "BillGroup." : string.Empty);
        }

    }
}