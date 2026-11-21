using CMIBills.Integration.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Integration.Permissions;

public class IntegrationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        //var myGroup = context.AddGroup(IntegrationPermissions.GroupName);
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<IntegrationResource>(name);
    }
}