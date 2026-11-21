using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour le résultat d'initiation d'authentification
    /// Retourné par le endpoint POST /api/app/terminals/{terminalId}/initiate-auth
    /// </summary>
    public abstract class AuthenticationInitiationResultDtoBase : EntityDto<Guid>
    {
        /// <summary>
        /// ID unique du challenge généré
        /// </summary>
        public Guid ChallengeId { get; set; }

        /// <summary>
        /// Données du challenge à signer par le terminal (Base64)
        /// </summary>
        [Required]
        public string ChallengeData { get; set; } = null!;

        /// <summary>
        /// Type de challenge généré
        /// </summary>
        [Required]
        [StringLength(50)]
        public string ChallengeType { get; set; } = null!;

        /// <summary>
        /// Date d'expiration du challenge (recommandé: 5 minutes)
        /// </summary>
        [Required]
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Timestamp de création du challenge
        /// </summary>
        [Required]
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Niveau de sécurité requis (HIGH, MEDIUM, LOW)
        /// </summary>
        [StringLength(20)]
        public string SecurityLevel { get; set; } = "HIGH";

        /// <summary>
        /// Instructions spécifiques pour le terminal
        /// </summary>
        public string? Instructions { get; set; }
    }

    /// <summary>
    /// DTO concret pour AuthenticationInitiationResult
    /// </summary>
    public class AuthenticationInitiationResultDto : AuthenticationInitiationResultDtoBase
    {
    }
}
 