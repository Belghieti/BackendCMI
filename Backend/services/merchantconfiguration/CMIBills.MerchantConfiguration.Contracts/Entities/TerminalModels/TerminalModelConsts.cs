namespace CMIBills.MerchantConfiguration.TerminalModels
{
    public static class TerminalModelConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "TerminalModel." : string.Empty);
        }

        public const int ModelNameMaxLength = 100;
        public const int ModelNumberMaxLength = 100;
        public const int DimensionsMaxLength = 50;
        public const int DisplaySizeMaxLength = 20;
        public const int DisplayTypeMaxLength = 20;
        public const int KeypadTypeMaxLength = 20;
        public const int OperatingTemperatureMaxLength = 30;
        public const int StorageTemperatureMaxLength = 30;
        public const int HumidityMaxLength = 30;
    }
}