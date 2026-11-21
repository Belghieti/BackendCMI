using CMIBills.Shared.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Shared.Permissions;

public class SharedPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(SharedPermissions.GroupName, L("Permission:Shared"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SharedResource>(name);
    }
}
