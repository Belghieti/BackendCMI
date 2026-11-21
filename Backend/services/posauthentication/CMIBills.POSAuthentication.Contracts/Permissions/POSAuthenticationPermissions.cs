using Volo.Abp.Reflection;

namespace CMIBills.POSAuthentication.Permissions;

public class POSAuthenticationPermissions
{
    public const string GroupName = "POSAuthentication";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(POSAuthenticationPermissions));
    }

    public static class AuthChallenges
    {
        public const string Default = GroupName + ".AuthChallenges";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }

    public static class Terminals
    {
        public const string Default = GroupName + ".Terminals";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }
}