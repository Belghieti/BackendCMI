namespace CMIBills.Payment.Refunds
{
    public static class RefundConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Refund." : string.Empty);
        }

    }
}