using KeycloakAdapter.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace KeycloakAdapter.Permissions;

public class KeycloakAdapterPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(KeycloakAdapterPermissions.GroupName, L("Permission:KeycloakAdapter"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<KeycloakAdapterResource>(name);
    }
}
