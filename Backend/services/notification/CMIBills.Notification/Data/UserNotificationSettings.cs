using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace CMIBills.Notification.Data;

public class UserNotificationSettings : AuditedEntity<Guid>
{
    public string UserId { get; set; } = string.Empty;
    public string NtfyUri { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    protected UserNotificationSettings()
    {
    }

    public UserNotificationSettings(Guid id, string userId, string ntfyUri, bool isActive = true)
    {
        Id = id;
        UserId = userId;
        NtfyUri = ntfyUri;
        IsActive = isActive;
    }
} 