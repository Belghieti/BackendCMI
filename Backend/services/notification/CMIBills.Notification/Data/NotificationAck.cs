using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CMIBills.Notification.Data;

[Table("NotificationAcks")]
public class NotificationAck
{
    [Key]
    public string AckId { get; set; } = string.Empty;
    
    [Required]
    [StringLength(50)]
    public string Status { get; set; } = string.Empty;
    
    [Required]
    [StringLength(50)]
    public string MobileStatus { get; set; } = string.Empty;
    
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    [StringLength(10000)]
    public string Message { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? ImageUrl { get; set; }
    
    [StringLength(500)]
    public string? ExternalLink { get; set; }
    
    [Required]
    [StringLength(100)]
    public string UserId { get; set; } = string.Empty;
    
    [StringLength(1000)]
    public string? ErrorMessage { get; set; }
    
    [StringLength(100)]
    public string? ErrorCode { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? UpdatedAt { get; set; }
    
    public DateTime ExpiresAt { get; set; }
    
    public bool IsExpired { get; set; }
    
    // Propriétés de navigation
    public virtual UserNotificationSettings? UserSettings { get; set; }
    
    // Méthodes utilitaires
    public void UpdateStatus(string newStatus, string newMobileStatus, string? errorMessage = null, string? errorCode = null)
    {
        Status = newStatus;
        MobileStatus = newMobileStatus;
        ErrorMessage = errorMessage;
        ErrorCode = errorCode;
        UpdatedAt = DateTime.UtcNow;
        
        // Vérifier l'expiration
        IsExpired = DateTime.UtcNow > ExpiresAt;
    }
    
    public bool IsPending => Status == "pending";
    public bool IsReceived => Status == "received";
    public bool IsFailed => Status == "failed";
    public bool IsExpiredStatus => Status == "expired";
}
