namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public static class ActorRelationConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "ActorRelation." : string.Empty);
        }

    }
}