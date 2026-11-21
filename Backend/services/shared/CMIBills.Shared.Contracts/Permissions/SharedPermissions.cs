using Volo.Abp.Reflection;

namespace CMIBills.Shared.Permissions;

public class SharedPermissions
{
    public const string GroupName = "Shared";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(SharedPermissions));
    }
}
