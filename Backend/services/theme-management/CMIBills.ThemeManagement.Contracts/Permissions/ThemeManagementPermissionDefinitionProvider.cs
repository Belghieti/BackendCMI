using CMIBills.ThemeManagement.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.ThemeManagement.Permissions;

public class ThemeManagementPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var themeManagementGroup = context.AddGroup(ThemeManagementPermissions.GroupName, L("Permission:ThemeManagement"));

        var creditorThemesPermission = themeManagementGroup.AddPermission(
            ThemeManagementPermissions.CreditorThemes.Default,
            L("Permission:CreditorThemes")
        );

        creditorThemesPermission.AddChild(
            ThemeManagementPermissions.CreditorThemes.Create,
            L("Permission:CreditorThemes.Create")
        );

        creditorThemesPermission.AddChild(
            ThemeManagementPermissions.CreditorThemes.Edit,
            L("Permission:CreditorThemes.Edit")
        );

        creditorThemesPermission.AddChild(
            ThemeManagementPermissions.CreditorThemes.Delete,
            L("Permission:CreditorThemes.Delete")
        );
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<ThemeManagementResource>(name);
    }
}