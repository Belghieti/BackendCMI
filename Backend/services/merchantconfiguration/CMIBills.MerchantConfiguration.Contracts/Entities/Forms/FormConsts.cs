namespace CMIBills.MerchantConfiguration.Forms
{
    public static class FormConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Form." : string.Empty);
        }

    }
}