using Volo.Abp.Reflection;

namespace POSAuthClient.Permissions;

public class POSAuthClientPermissions
{
    public const string GroupName = "POSAuthClient";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(POSAuthClientPermissions));
    }
}
