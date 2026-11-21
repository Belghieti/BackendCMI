namespace CMIBills.MerchantConfiguration.MenuLines
{
    public static class MenuLineConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "MenuLine." : string.Empty);
        }

    }
}