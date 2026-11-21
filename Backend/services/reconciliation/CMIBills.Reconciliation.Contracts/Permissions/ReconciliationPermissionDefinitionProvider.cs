using CMIBills.Reconciliation.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Reconciliation.Permissions;

public class ReconciliationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        //var myGroup = context.AddGroup(ReconciliationPermissions.GroupName);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<ReconciliationResource>(name);
    }
}