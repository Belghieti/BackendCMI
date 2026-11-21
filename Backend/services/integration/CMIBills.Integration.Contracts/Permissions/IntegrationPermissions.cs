using Volo.Abp.Reflection;

namespace CMIBills.Integration.Permissions;

public class IntegrationPermissions
{
    public const string GroupName = "Integration";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(IntegrationPermissions));
    }
}