//using CMIBills.Notification.Contracts;
//using CMIBills.Notification.Data;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.Extensions.Logging;
//using System.Security.Cryptography;
//using System.Text;

//namespace CMIBills.Notification.Services;

//public class NotificationAckService : INotificationAckService
//{
//    private readonly NotificationDbContext _dbContext;
//    private readonly INotificationSender _notificationSender;
//    private readonly ILogger<NotificationAckService> _logger;

//    public NotificationAckService(
//        NotificationDbContext dbContext,
//        INotificationSender notificationSender,
//        ILogger<NotificationAckService> logger)
//    {
//        _dbContext = dbContext;
//        _notificationSender = notificationSender;
//        _logger = logger;
//    }

//    public async Task<NotificationAckResponseDto> SendNotificationWithAckAsync(SendNotificationWithAckDto request)
//    {
//        try
//        {
//            // Générer un ID unique pour l'ACK
//            var ackId = GenerateAckId();
//            var expiresAt = DateTime.UtcNow.AddMinutes(request.ExpirationMinutes);

//            // Créer l'entité ACK
//            var notificationAck = new NotificationAck
//            {
//                AckId = ackId,
//                Status = "pending",
//                MobileStatus = "pending",
//                Title = request.Title,
//                Message = request.Message,
//                ImageUrl = request.ImageUrl,
//                ExternalLink = request.ExternalLink,
//                UserId = request.UserId,
//                CreatedAt = DateTime.UtcNow,
//                ExpiresAt = expiresAt,
//                IsExpired = false
//            };

//            // Sauvegarder en base
//            _dbContext.NotificationAcks.Add(notificationAck);
//            await _dbContext.SaveChangesAsync();

//            _logger.LogInformation("ACK créé avec succès: {AckId} pour l'utilisateur {UserId}", ackId, request.UserId);

//            // Récupérer l'URI ntfy de l'utilisateur
//            var userSettings = await _dbContext.UserNotificationSettings
//                .FirstOrDefaultAsync(u => u.UserId == request.UserId && u.IsActive);

//            if (userSettings == null)
//            {
//                _logger.LogWarning("Aucun paramètre de notification actif trouvé pour l'utilisateur {UserId}", request.UserId);
//                notificationAck.UpdateStatus("failed", "failed", "Utilisateur non configuré", "USER_NOT_CONFIGURED");
//                await _dbContext.SaveChangesAsync();
                
//                return new NotificationAckResponseDto
//                {
//                    AckId = ackId,
//                    Status = "failed",
//                    MobileStatus = "failed",
//                    CreatedAt = notificationAck.CreatedAt,
//                    ExpiresAt = expiresAt
//                };
//            }

//            // Envoyer la notification via ntfy
//            var notificationSent = await _notificationSender.SendNotificationAsync(
//                userSettings.NtfyUri,
//                request.Title,
//                request.Message,
//                NotificationType.Text,
//                request.ImageUrl,
//                request.ExternalLink
//            );

//            if (!notificationSent)
//            {
//                _logger.LogError("Échec de l'envoi de la notification via ntfy pour l'ACK {AckId}", ackId);
//                notificationAck.UpdateStatus("failed", "failed", "Échec de l'envoi via ntfy", "NTFY_SEND_FAILED");
//                await _dbContext.SaveChangesAsync();
//            }

//            return new NotificationAckResponseDto
//            {
//                AckId = ackId,
//                Status = notificationAck.Status,
//                MobileStatus = notificationAck.MobileStatus,
//                CreatedAt = notificationAck.CreatedAt,
//                ExpiresAt = expiresAt
//            };
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors de l'envoi de la notification avec ACK pour l'utilisateur {UserId}", request.UserId);
//            throw;
//        }
//    }

//    public async Task<bool> UpdateAckStatusAsync(NotificationAckDto ackUpdate)
//    {
//        try
//        {
//            var ack = await _dbContext.NotificationAcks
//                .FirstOrDefaultAsync(a => a.AckId == ackUpdate.AckId);

//            if (ack == null)
//            {
//                _logger.LogWarning("ACK non trouvé: {AckId}", ackUpdate.AckId);
//                return false;
//            }

//            // Vérifier si l'ACK n'est pas expiré
//            if (ack.IsExpired)
//            {
//                _logger.LogWarning("Tentative de mise à jour d'un ACK expiré: {AckId}", ackUpdate.AckId);
//                return false;
//            }

//            // Mettre à jour le statut
//            ack.UpdateStatus(
//                ackUpdate.Status,
//                ackUpdate.Status, // MobileStatus = Status pour simplifier
//                ackUpdate.ErrorMessage,
//                ackUpdate.ErrorCode
//            );

//            await _dbContext.SaveChangesAsync();

//            _logger.LogInformation("Statut ACK mis à jour: {AckId} -> {Status}", ackUpdate.AckId, ackUpdate.Status);
//            return true;
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors de la mise à jour du statut ACK {AckId}", ackUpdate.AckId);
//            return false;
//        }
//    }

//    public async Task<NotificationAckStatusDto?> GetAckStatusAsync(string ackId)
//    {
//        try
//        {
//            var ack = await _dbContext.NotificationAcks
//                .FirstOrDefaultAsync(a => a.AckId == ackId);

//            if (ack == null)
//                return null;

//            return new NotificationAckStatusDto
//            {
//                AckId = ack.AckId,
//                Status = ack.Status,
//                MobileStatus = ack.MobileStatus,
//                CreatedAt = ack.CreatedAt,
//                UpdatedAt = ack.UpdatedAt,
//                ExpiresAt = ack.ExpiresAt,
//                ErrorMessage = ack.ErrorMessage,
//                ErrorCode = ack.ErrorCode,
//                IsExpired = ack.IsExpired
//            };
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors de la récupération du statut ACK {AckId}", ackId);
//            return null;
//        }
//    }

//    public async Task<List<NotificationAckStatusDto>> GetUserAcksAsync(string userId, int skip = 0, int take = 50)
//    {
//        try
//        {
//            var acks = await _dbContext.NotificationAcks
//                .Where(a => a.UserId == userId)
//                .OrderByDescending(a => a.CreatedAt)
//                .Skip(skip)
//                .Take(take)
//                .ToListAsync();

//            return acks.Select(a => new NotificationAckStatusDto
//            {
//                AckId = a.AckId,
//                Status = a.Status,
//                MobileStatus = a.MobileStatus,
//                CreatedAt = a.CreatedAt,
//                UpdatedAt = a.UpdatedAt,
//                ExpiresAt = a.ExpiresAt,
//                ErrorMessage = a.ErrorMessage,
//                ErrorCode = a.ErrorCode,
//                IsExpired = a.IsExpired
//            }).ToList();
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors de la récupération des ACKs pour l'utilisateur {UserId}", userId);
//            return new List<NotificationAckStatusDto>();
//        }
//    }

//    public async Task<NotificationAckStatisticsDto> GetAckStatisticsAsync(string? userId = null, DateTime? fromDate = null, DateTime? toDate = null)
//    {
//        try
//        {
//            var query = _dbContext.NotificationAcks.AsQueryable();

//            if (!string.IsNullOrEmpty(userId))
//                query = query.Where(a => a.UserId == userId);

//            if (fromDate.HasValue)
//                query = query.Where(a => a.CreatedAt >= fromDate.Value);

//            if (toDate.HasValue)
//                query = query.Where(a => a.CreatedAt <= toDate.Value);

//            var totalSent = await query.CountAsync();
//            var totalReceived = await query.CountAsync(a => a.Status == "received");
//            var totalFailed = await query.CountAsync(a => a.Status == "failed");
//            var totalExpired = await query.CountAsync(a => a.Status == "expired");

//            var statusBreakdown = await query
//                .GroupBy(a => a.Status)
//                .Select(g => new { Status = g.Key, Count = g.Count() })
//                .ToDictionaryAsync(x => x.Status, x => x.Count);

//            var errorCodes = await query
//                .Where(a => !string.IsNullOrEmpty(a.ErrorCode))
//                .Select(a => a.ErrorCode!)
//                .Distinct()
//                .ToListAsync();

//            var successRate = totalSent > 0 ? (double)totalReceived / totalSent * 100 : 0;
//            var failureRate = totalSent > 0 ? (double)totalFailed / totalSent * 100 : 0;
//            var expirationRate = totalSent > 0 ? (double)totalExpired / totalSent * 100 : 0;

//            return new NotificationAckStatisticsDto
//            {
//                TotalSent = totalSent,
//                TotalReceived = totalReceived,
//                TotalFailed = totalFailed,
//                TotalExpired = totalExpired,
//                SuccessRate = Math.Round(successRate, 2),
//                FailureRate = Math.Round(failureRate, 2),
//                ExpirationRate = Math.Round(expirationRate, 2),
//                ErrorCodes = errorCodes,
//                StatusBreakdown = statusBreakdown
//            };
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors du calcul des statistiques ACK");
//            return new NotificationAckStatisticsDto();
//        }
//    }

//    public async Task<int> CleanupExpiredAcksAsync()
//    {
//        try
//        {
//            var expiredAcks = await _dbContext.NotificationAcks
//                .Where(a => a.ExpiresAt < DateTime.UtcNow && !a.IsExpired)
//                .ToListAsync();

//            foreach (var ack in expiredAcks)
//            {
//                ack.UpdateStatus("expired", "expired", "ACK expiré automatiquement", "AUTO_EXPIRED");
//            }

//            var count = expiredAcks.Count;
//            if (count > 0)
//            {
//                await _dbContext.SaveChangesAsync();
//                _logger.LogInformation("{Count} ACKs marqués comme expirés lors du nettoyage", count);
//            }

//            return count;
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors du nettoyage des ACKs expirés");
//            return 0;
//        }
//    }

//    public async Task<bool> MarkAckAsExpiredAsync(string ackId)
//    {
//        try
//        {
//            var ack = await _dbContext.NotificationAcks
//                .FirstOrDefaultAsync(a => a.AckId == ackId);

//            if (ack == null)
//                return false;

//            ack.UpdateStatus("expired", "expired", "ACK marqué comme expiré manuellement", "MANUAL_EXPIRED");
//            await _dbContext.SaveChangesAsync();

//            _logger.LogInformation("ACK {AckId} marqué comme expiré manuellement", ackId);
//            return true;
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Erreur lors du marquage manuel de l'ACK {AckId} comme expiré", ackId);
//            return false;
//        }
//    }

//    private string GenerateAckId()
//    {
//        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
//        var randomBytes = new byte[8];
//        using (var rng = RandomNumberGenerator.Create())
//        {
//            rng.GetBytes(randomBytes);
//        }
//        var randomHex = Convert.ToHexString(randomBytes).ToLower();
//        return $"ack_{timestamp}_{randomHex}";
//    }
//}
