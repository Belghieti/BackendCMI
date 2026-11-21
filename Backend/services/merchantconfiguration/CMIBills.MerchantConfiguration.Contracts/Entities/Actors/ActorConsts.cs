namespace CMIBills.MerchantConfiguration.Actors
{
    public static class ActorConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Actor." : string.Empty);
        }

        public const int NameMaxLength = 255;
        public const int CodeMaxLength = 100;
    }
}