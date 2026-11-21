using CMIBills.Notification.Contracts;

namespace CMIBills.Notification.Services;

public interface INotificationAckService
{
    Task<NotificationAckResponseDto> SendNotificationWithAckAsync(SendNotificationWithAckDto request);
    Task<bool> UpdateAckStatusAsync(NotificationAckDto ackUpdate);
    Task<NotificationAckStatusDto?> GetAckStatusAsync(string ackId);
    Task<List<NotificationAckStatusDto>> GetUserAcksAsync(string userId, int skip = 0, int take = 50);
    Task<NotificationAckStatisticsDto> GetAckStatisticsAsync(string? userId = null, DateTime? fromDate = null, DateTime? toDate = null);
    Task<int> CleanupExpiredAcksAsync();
    Task<bool> MarkAckAsExpiredAsync(string ackId);
}
