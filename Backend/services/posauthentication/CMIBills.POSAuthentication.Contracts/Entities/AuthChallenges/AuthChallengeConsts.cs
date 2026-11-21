namespace CMIBills.POSAuthentication.AuthChallenges
{
    public static class AuthChallengeConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "AuthChallenge." : string.Empty);
        }

        public const int ChallengeTypeMaxLength = 50;
        public const int StatusMaxLength = 20;
    }
}