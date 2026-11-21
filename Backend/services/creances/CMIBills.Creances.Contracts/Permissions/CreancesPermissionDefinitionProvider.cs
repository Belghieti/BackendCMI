using CMIBills.Creances.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Creances.Permissions;

public class CreancesPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(CreancesPermissions.GroupName);

        var billPermission = myGroup.AddPermission(CreancesPermissions.Bills.Default, L("Permission:Bills"));
        billPermission.AddChild(CreancesPermissions.Bills.Create, L("Permission:Create"));
        billPermission.AddChild(CreancesPermissions.Bills.Edit, L("Permission:Edit"));
        billPermission.AddChild(CreancesPermissions.Bills.Delete, L("Permission:Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<CreancesResource>(name);
    }
}