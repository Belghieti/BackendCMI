namespace CMIBills.MerchantConfiguration.Bills
{
    public static class BillConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Bill." : string.Empty);
        }

    }
}