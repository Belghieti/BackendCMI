namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public static class ActorMenuLineConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "ActorMenuLine." : string.Empty);
        }
    }
}
