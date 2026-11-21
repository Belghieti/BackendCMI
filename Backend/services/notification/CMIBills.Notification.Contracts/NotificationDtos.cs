using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace CMIBills.Notification.Contracts;

public class NotificationDto : AuditedEntityDto<Guid>
{
    public required string Title { get; set; }
    public required string Message { get; set; }
    public required string UserId { get; set; }
    public required string NtfyUri { get; set; }
    public bool IsActive { get; set; }
    public NotificationType Type { get; set; }
    public string? ImageUrl { get; set; }
    public string? ExternalLink { get; set; }
    public bool IsDeferred { get; set; }
}

public enum NotificationType
{
    Text = 1,
    Image = 2,
    Link = 3,
    Deferred = 4
}

public class CreateNotificationDto
{
    [Required]
    [StringLength(200)]
    public required string Title { get; set; }

    [Required]
    [StringLength(10000)]
    public required string Message { get; set; }
    
    public NotificationType Type { get; set; } = NotificationType.Text;
    
    [StringLength(500)]
    public string? ImageUrl { get; set; }
    
    [StringLength(500)]
    public string? ExternalLink { get; set; }
    
    public bool IsDeferred { get; set; } = false;
}

public class SendNotificationDto
{
    [Required]
    public required string UserId { get; set; }

    [Required]
    [StringLength(200)]
    public required string Title { get; set; }

    [Required]
    [StringLength(10000)]
    public required string Message { get; set; }
    
    public NotificationType Type { get; set; } = NotificationType.Text;
    
    [StringLength(500)]
    public string? ImageUrl { get; set; }
    
    [StringLength(500)]
    public string? ExternalLink { get; set; }
    
    public bool IsDeferred { get; set; } = false;
}

public class UserNotificationSettingsDto : AuditedEntityDto<Guid>
{
    public required string UserId { get; set; }
    public required string NtfyUri { get; set; }
    public bool IsActive { get; set; }
}

public class CreateUserNotificationSettingsDto
{
    [Required]
    [StringLength(128)]
    public required string UserId { get; set; }

    [Required]
    [StringLength(500)]
    public required string NtfyUri { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateUserNotificationSettingsDto
{
    [Required]
    [StringLength(128)]
    public required string UserId { get; set; }

    [Required]
    [StringLength(500)]
    public required string NtfyUri { get; set; }

    public bool IsActive { get; set; }
}

public class GetUserNotificationSettingsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
} 