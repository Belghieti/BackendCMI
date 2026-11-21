namespace CMIBills.Payment.PaymentModes
{
    public static class PaymentModeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "PaymentMode." : string.Empty);
        }

    }
}