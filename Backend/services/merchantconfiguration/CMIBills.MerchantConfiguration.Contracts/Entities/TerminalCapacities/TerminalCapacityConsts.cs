namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public static class TerminalCapacityConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "TerminalCapacity." : string.Empty);
        }

        public const int NameMaxLength = 100;
        public const int CapacityTypeMaxLength = 50;
        public const int UnitMaxLength = 20;
        public const int MeasurementMethodMaxLength = 100;
    }
}