using CMIBills.Notification.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace CMIBills.Notification.Permissions;

public class NotificationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(NotificationPermissions.GroupName, L("Permission:Notification"));

        myGroup.AddPermission(NotificationPermissions.Send, L("Permission:Notification.Send"));
        myGroup.AddPermission(NotificationPermissions.Settings, L("Permission:Notification.Settings"));
        myGroup.AddPermission(NotificationPermissions.Admin, L("Permission:Notification.Admin"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<NotificationResource>(name);
    }
}