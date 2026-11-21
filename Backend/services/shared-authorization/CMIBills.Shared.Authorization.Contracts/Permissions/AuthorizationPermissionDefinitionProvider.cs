using CMIBills.Shared.Authorization.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Shared.Authorization.Permissions;

public class AuthorizationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(AuthorizationPermissions.GroupName, L("Permission:Authorization"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<AuthorizationResource>(name);
    }
}
