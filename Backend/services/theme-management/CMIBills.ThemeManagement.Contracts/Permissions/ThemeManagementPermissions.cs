namespace CMIBills.ThemeManagement.Permissions
{
    public static class ThemeManagementPermissions
    {
        public const string GroupName = "ThemeManagement";

        public static class CreditorThemes
        {
            public const string Default = GroupName + ".CreditorThemes";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
        }
    }
}
