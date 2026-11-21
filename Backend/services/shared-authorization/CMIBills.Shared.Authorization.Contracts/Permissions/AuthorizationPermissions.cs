using Volo.Abp.Reflection;

namespace CMIBills.Shared.Authorization.Permissions;

public class AuthorizationPermissions
{
    public const string GroupName = "Authorization";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(AuthorizationPermissions));
    }
}
