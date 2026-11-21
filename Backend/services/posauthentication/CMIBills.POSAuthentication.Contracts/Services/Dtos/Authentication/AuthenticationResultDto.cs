using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour le résultat de l'authentification TPE
    /// Retourné par le endpoint POST /api/app/terminals/{terminalId}/complete-auth
    /// </summary>
    public abstract class AuthenticationResultDtoBase : EntityDto<Guid>
    {
        /// <summary>
        /// Succès de l'authentification
        /// </summary>
        [Required]
        public bool Success { get; set; }

        /// <summary>
        /// Token de session JWT (si succès)
        /// </summary>
        public string? SessionToken { get; set; }

        /// <summary>
        /// Date d'expiration du token de session
        /// </summary>
        public DateTime? ExpiresAt { get; set; }

        /// <summary>
        /// Permissions accordées au terminal
        /// </summary>
        public List<string> Permissions { get; set; } = new();

        /// <summary>
        /// Code d'erreur (si échec)
        /// </summary>
        [StringLength(50)]
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Message d'erreur détaillé (si échec)
        /// </summary>
        [StringLength(500)]
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Niveau de confiance de l'authentification (HIGH, MEDIUM, LOW)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string TrustLevel { get; set; } = "MEDIUM";

        /// <summary>
        /// Timestamp de l'authentification
        /// </summary>
        [Required]
        public DateTime AuthenticatedAt { get; set; }

        /// <summary>
        /// ID de session unique
        /// </summary>
        public Guid? SessionId { get; set; }

        /// <summary>
        /// Informations additionnelles sur la session
        /// </summary>
        public Dictionary<string, string>? SessionData { get; set; }

        /// <summary>
        /// Prochaine action recommandée
        /// </summary>
        [StringLength(100)]
        public string? NextAction { get; set; }

        /// <summary>
        /// The terminal reference (Terminal.ExternalTerminalId) the authenticated terminal is registered
        /// as. Returned so a SoftPOS device — which logs in with only its device code — learns its
        /// terminal code from the login response. Null for the physical flow.
        /// </summary>
        [StringLength(50)]
        public string? TerminalCode { get; set; }

        /// <summary>
        /// The PDV (point-of-service) code the terminal belongs to. Returned alongside TerminalCode so
        /// the device knows what it is referenced to. Best-effort (null if it cannot be resolved).
        /// </summary>
        [StringLength(50)]
        public string? PdvCode { get; set; }
    }

    /// <summary>
    /// DTO concret pour AuthenticationResult
    /// </summary>
    public class AuthenticationResultDto : AuthenticationResultDtoBase
    {
    }
}
 