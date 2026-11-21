namespace CMIBills.MerchantConfiguration.ActorRelationTypes
{
    public static class ActorRelationTypeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "ActorRelationType." : string.Empty);
        }

    }
}