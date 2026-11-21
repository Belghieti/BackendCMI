namespace CMIBills.Payment.PaymentMethods
{
    public static class PaymentMethodConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "PaymentMethod." : string.Empty);
        }

        public const int NameMaxLength = 100;
        public const int CodeMaxLength = 50;
        public const int ProviderMaxLength = 200;
        public const int ApiEndpointMaxLength = 500;
        public const int IconUrlMaxLength = 500;
    }
}