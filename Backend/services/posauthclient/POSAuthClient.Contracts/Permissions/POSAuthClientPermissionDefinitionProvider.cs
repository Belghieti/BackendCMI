using POSAuthClient.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace POSAuthClient.Permissions;

public class POSAuthClientPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(POSAuthClientPermissions.GroupName, L("Permission:POSAuthClient"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<POSAuthClientResource>(name);
    }
}
