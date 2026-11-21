using Volo.Abp.Reflection;

namespace CMIBills.Notification.Permissions;

public class NotificationPermissions
{
    public const string GroupName = "Notification";

    /// <summary>Permission to send notifications (also satisfied by the internal service API key).</summary>
    public const string Send = GroupName + ".Send";

    /// <summary>Permission to manage user notification settings / URI registration.</summary>
    public const string Settings = GroupName + ".Settings";

    /// <summary>Permission for administrative/diagnostic notification operations.</summary>
    public const string Admin = GroupName + ".Admin";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(NotificationPermissions));
    }
}