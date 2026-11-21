namespace CMIBills.Payment.ActorPaymentModes
{
    public static class ActorPaymentModeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "ActorPaymentMode." : string.Empty);
        }

    }
}