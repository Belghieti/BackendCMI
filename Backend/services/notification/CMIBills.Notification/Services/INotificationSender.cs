using System.Threading.Tasks;
using CMIBills.Notification.Contracts;

namespace CMIBills.Notification.Services;

public interface INotificationSender
{
    Task<bool> SendNotificationAsync(string ntfyUri, string title, string message);
    Task<bool> SendNotificationAsync(string ntfyUri, string title, string message, 
        NotificationType type, string? imageUrl = null, string? externalLink = null);
    Task<bool> SendNotificationToUserAsync(string userId, string title, string message);
    Task<bool> SendNotificationToUserAsync(string userId, string title, string message, 
        NotificationType type, string? imageUrl = null, string? externalLink = null);
} 