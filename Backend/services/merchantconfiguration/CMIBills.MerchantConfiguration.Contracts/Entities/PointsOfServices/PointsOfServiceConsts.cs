namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public static class PointsOfServiceConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "PointsOfService." : string.Empty);
        }

        /// <summary>
        /// Acquirer-issued SoftPOS merchant code. 50 leaves room well past any code CMI issues while
        /// staying far inside Oracle's NVARCHAR2 limits, which is what the release line runs on.
        /// </summary>
        public const int SoftPosMerchantCodeMaxLength = 50;

        public const int OperatingHoursMaxLength = 100;
        public const int TimezoneMaxLength = 50;
        public const int MaintenanceScheduleMaxLength = 200;
    }
}