using Volo.Abp.Reflection;

namespace KeycloakAdapter.Permissions;

public class KeycloakAdapterPermissions
{
    public const string GroupName = "KeycloakAdapter";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(KeycloakAdapterPermissions));
    }
}
