namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public static class ActorTypeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "ActorType." : string.Empty);
        }

        public const int CodeMaxLength = 50;
        public const int LabelMaxLength = 100;
    }
}