using System.ComponentModel.DataAnnotations;

namespace CMIBills.Notification.Contracts;

public class SendNotificationWithAckDto
{
    [Required]
    public required string UserId { get; set; }
    
    [Required]
    [StringLength(200)]
    public required string Title { get; set; }
    
    [Required]
    [StringLength(10000)]
    public required string Message { get; set; }
    
    [StringLength(500)]
    public string? ImageUrl { get; set; }
    
    [StringLength(500)]
    public string? ExternalLink { get; set; }
    
    public int ExpirationMinutes { get; set; } = 30; // Délai d'expiration par défaut
}

public class NotificationAckResponseDto
{
    public required string AckId { get; set; }
    public required string Status { get; set; }
    public required string MobileStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class NotificationAckDto
{
    [Required]
    public required string AckId { get; set; }
    
    [Required]
    public required string Status { get; set; }
    
    [StringLength(1000)]
    public string? ErrorMessage { get; set; }
    
    [StringLength(100)]
    public string? ErrorCode { get; set; }
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class NotificationAckStatusDto
{
    public required string AckId { get; set; }
    public required string Status { get; set; }
    public required string MobileStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
    public bool IsExpired { get; set; }
}

public class NotificationAckStatisticsDto
{
    public int TotalSent { get; set; }
    public int TotalReceived { get; set; }
    public int TotalFailed { get; set; }
    public int TotalExpired { get; set; }
    public double SuccessRate { get; set; }
    public double FailureRate { get; set; }
    public double ExpirationRate { get; set; }
    public List<string> ErrorCodes { get; set; } = new();
    public Dictionary<string, int> StatusBreakdown { get; set; } = new();
}
