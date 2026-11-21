using Volo.Abp.Reflection;

namespace CMIBills.Creances.Permissions;

public class CreancesPermissions
{
    public const string GroupName = "Creances";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(CreancesPermissions));
    }

    public static class Bills
    {
        public const string Default = GroupName + ".Bills";
        public const string Edit = Default + ".Edit";
        public const string Create = Default + ".Create";
        public const string Delete = Default + ".Delete";
    }
}