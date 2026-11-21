namespace CMIBills.MerchantConfiguration.FormLines
{
    public static class FormLineConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "FormLine." : string.Empty);
        }

    }
}