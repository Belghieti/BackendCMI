using CMIBills.POSAuthentication.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.POSAuthentication.Permissions;

public class POSAuthenticationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(POSAuthenticationPermissions.GroupName);

        var authChallengePermission = myGroup.AddPermission(POSAuthenticationPermissions.AuthChallenges.Default, L("Permission:AuthChallenges"));
        authChallengePermission.AddChild(POSAuthenticationPermissions.AuthChallenges.Create, L("Permission:Create"));
        authChallengePermission.AddChild(POSAuthenticationPermissions.AuthChallenges.Edit, L("Permission:Edit"));
        authChallengePermission.AddChild(POSAuthenticationPermissions.AuthChallenges.Delete, L("Permission:Delete"));

        var terminalPermission = myGroup.AddPermission(POSAuthenticationPermissions.Terminals.Default, L("Permission:Terminals"));
        terminalPermission.AddChild(POSAuthenticationPermissions.Terminals.Create, L("Permission:Create"));
        terminalPermission.AddChild(POSAuthenticationPermissions.Terminals.Edit, L("Permission:Edit"));
        terminalPermission.AddChild(POSAuthenticationPermissions.Terminals.Delete, L("Permission:Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<POSAuthenticationResource>(name);
    }
}