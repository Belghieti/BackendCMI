namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public static class UserActorAssignmentConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public const int DEFAULT_ACCESS_TOKEN_TTL_MINUTES = 60;
        public const int DEFAULT_REFRESH_TOKEN_TTL_MINUTES = 10080;

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "UserActorAssignment." : string.Empty);
        }

    }
}