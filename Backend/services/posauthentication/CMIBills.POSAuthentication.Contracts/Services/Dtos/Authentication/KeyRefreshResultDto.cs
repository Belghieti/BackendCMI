using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour le résultat du rafraîchissement des clés RSA
    /// Retourné par le endpoint POST /api/app/terminals/{terminalId}/refresh-keys
    /// </summary>
    public abstract class KeyRefreshResultDtoBase : EntityDto<Guid>
    {
        /// <summary>
        /// Succès du rafraîchissement
        /// </summary>
        [Required]
        public bool Success { get; set; }

        /// <summary>
        /// ID de la nouvelle clé (si succès)
        /// </summary>
        public Guid? NewKeyId { get; set; }

        /// <summary>
        /// Date de début de validité de la nouvelle clé
        /// </summary>
        public DateTime? ValidFrom { get; set; }

        /// <summary>
        /// Date de fin de validité de la nouvelle clé
        /// </summary>
        public DateTime? ValidUntil { get; set; }

        /// <summary>
        /// Message d'erreur (si échec)
        /// </summary>
        [StringLength(500)]
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Code d'erreur spécifique
        /// </summary>
        [StringLength(50)]
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Timestamp du rafraîchissement
        /// </summary>
        [Required]
        public DateTime RefreshedAt { get; set; }

        /// <summary>
        /// Période de grâce pour l'ancienne clé (en minutes)
        /// </summary>
        public int? GracePeriodMinutes { get; set; }

        /// <summary>
        /// Date d'expiration de l'ancienne clé
        /// </summary>
        public DateTime? OldKeyExpiresAt { get; set; }

        /// <summary>
        /// Informations de la nouvelle clé
        /// </summary>
        public KeyInfoDto? NewKeyInfo { get; set; }

        /// <summary>
        /// Prochaine rotation recommandée
        /// </summary>
        public DateTime? NextRotationRecommended { get; set; }

        /// <summary>
        /// Données de validation
        /// </summary>
        public Dictionary<string, string>? ValidationData { get; set; }
    }

    /// <summary>
    /// DTO concret pour KeyRefreshResult
    /// </summary>
    public class KeyRefreshResultDto : KeyRefreshResultDtoBase
    {
    }

    /// <summary>
    /// DTO pour les informations de clé cryptographique
    /// </summary>
    public class KeyInfoDto
    {
        /// <summary>
        /// ID unique de la clé
        /// </summary>
        [Required]
        public Guid KeyId { get; set; }

        /// <summary>
        /// Empreinte SHA-256 de la clé publique
        /// </summary>
        [Required]
        [StringLength(64)]
        public string PublicKeyFingerprint { get; set; } = null!;

        /// <summary>
        /// Algorithme cryptographique
        /// </summary>
        [Required]
        [StringLength(20)]
        public string Algorithm { get; set; } = null!;

        /// <summary>
        /// Taille de la clé en bits
        /// </summary>
        [Required]
        public int KeySize { get; set; }

        /// <summary>
        /// Statut de la clé (ACTIVE, PENDING, EXPIRED, REVOKED)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = null!;

        /// <summary>
        /// Date de création
        /// </summary>
        [Required]
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Date d'activation
        /// </summary>
        public DateTime? ActivatedAt { get; set; }

        /// <summary>
        /// Usage prévu de la clé
        /// </summary>
        [StringLength(50)]
        public string? KeyUsage { get; set; }

        /// <summary>
        /// Niveau de sécurité
        /// </summary>
        [StringLength(20)]
        public string? SecurityLevel { get; set; }
    }
}
 