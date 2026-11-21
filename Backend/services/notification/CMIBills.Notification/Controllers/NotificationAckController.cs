using CMIBills.Notification.Contracts;
using CMIBills.Notification.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Volo.Abp;

namespace CMIBills.Notification.Controllers;

// De-exposed in Phase 1: this controller is dead code (INotificationAckService has no registered
// implementation -> every route currently 500s). [RemoteService(false)] alone does NOT drop routes
// for an explicitly-declared MVC controller, so [NonController] is added to fully remove it from
// MVC controller discovery (all routes -> 404). Restore + gate is out of Phase-1 scope.
[NonController]
[RemoteService(false)]
[ApiController]
[Route("api/[controller]")]
public class NotificationAckController : ControllerBase
{
    private readonly INotificationAckService _ackService;
    private readonly ILogger<NotificationAckController> _logger;

    public NotificationAckController(
        INotificationAckService ackService,
        ILogger<NotificationAckController> logger)
    {
        _ackService = ackService;
        _logger = logger;
    }

    /// <summary>
    /// Envoie une notification avec accusé de réception
    /// </summary>
    [HttpPost("send/text/with-ack")]
    public async Task<ActionResult<NotificationAckResponseDto>> SendNotificationWithAck(
        [FromBody] SendNotificationWithAckDto request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Envoi de notification avec ACK pour l'utilisateur {UserId}", request.UserId);

            var response = await _ackService.SendNotificationWithAckAsync(request);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de la notification avec ACK pour l'utilisateur {UserId}", request.UserId);
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Met à jour le statut d'un accusé de réception (appelé par le mobile)
    /// </summary>
    [HttpPost("ack")]
    public async Task<ActionResult> UpdateAckStatus([FromBody] NotificationAckDto ackUpdate)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            _logger.LogInformation("Mise à jour du statut ACK {AckId} -> {Status}", ackUpdate.AckId, ackUpdate.Status);

            var success = await _ackService.UpdateAckStatusAsync(ackUpdate);

            if (!success)
            {
                return NotFound(new { error = "ACK non trouvé ou expiré" });
            }

            return Ok(new { message = "Statut ACK mis à jour avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du statut ACK {AckId}", ackUpdate.AckId);
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupère le statut d'un accusé de réception
    /// </summary>
    [HttpGet("ack/status/{ackId}")]
    public async Task<ActionResult<NotificationAckStatusDto>> GetAckStatus(string ackId)
    {
        try
        {
            if (string.IsNullOrEmpty(ackId))
            {
                return BadRequest(new { error = "AckId est requis" });
            }

            _logger.LogInformation("Récupération du statut ACK {AckId}", ackId);

            var ackStatus = await _ackService.GetAckStatusAsync(ackId);

            if (ackStatus == null)
            {
                return NotFound(new { error = "ACK non trouvé" });
            }

            return Ok(ackStatus);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du statut ACK {AckId}", ackId);
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupère tous les accusés de réception d'un utilisateur
    /// </summary>
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<List<NotificationAckStatusDto>>> GetUserAcks(
        string userId, 
        [FromQuery] int skip = 0, 
        [FromQuery] int take = 50)
    {
        try
        {
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(new { error = "UserId est requis" });
            }

            if (take > 100)
            {
                take = 100; // Limiter la pagination
            }

            _logger.LogInformation("Récupération des ACKs pour l'utilisateur {UserId} (skip: {Skip}, take: {Take})", userId, skip, take);

            var acks = await _ackService.GetUserAcksAsync(userId, skip, take);

            return Ok(acks);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des ACKs pour l'utilisateur {UserId}", userId);
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupère les statistiques des accusés de réception
    /// </summary>
    [HttpGet("statistics")]
    public async Task<ActionResult<NotificationAckStatisticsDto>> GetAckStatistics(
        [FromQuery] string? userId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            _logger.LogInformation("Récupération des statistiques ACK (userId: {UserId}, from: {FromDate}, to: {ToDate})", 
                userId, fromDate, toDate);

            var statistics = await _ackService.GetAckStatisticsAsync(userId, fromDate, toDate);

            return Ok(statistics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques ACK");
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Nettoie les accusés de réception expirés
    /// </summary>
    [HttpPost("cleanup/expired")]
    public async Task<ActionResult> CleanupExpiredAcks()
    {
        try
        {
            _logger.LogInformation("Démarrage du nettoyage des ACKs expirés");

            var count = await _ackService.CleanupExpiredAcksAsync();

            return Ok(new { message = $"Nettoyage terminé. {count} ACKs marqués comme expirés." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des ACKs expirés");
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Marque manuellement un accusé de réception comme expiré
    /// </summary>
    [HttpPost("ack/{ackId}/expire")]
    public async Task<ActionResult> MarkAckAsExpired(string ackId)
    {
        try
        {
            if (string.IsNullOrEmpty(ackId))
            {
                return BadRequest(new { error = "AckId est requis" });
            }

            _logger.LogInformation("Marquage manuel de l'ACK {AckId} comme expiré", ackId);

            var success = await _ackService.MarkAckAsExpiredAsync(ackId);

            if (!success)
            {
                return NotFound(new { error = "ACK non trouvé" });
            }

            return Ok(new { message = "ACK marqué comme expiré avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage manuel de l'ACK {AckId} comme expiré", ackId);
            return StatusCode(500, new { error = "Erreur interne du serveur" });
        }
    }
}
