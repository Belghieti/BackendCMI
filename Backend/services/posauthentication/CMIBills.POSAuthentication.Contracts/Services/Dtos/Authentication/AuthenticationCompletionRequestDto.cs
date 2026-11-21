using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour la demande de completion d'authentification TPE
    /// Utilisé pour le endpoint POST /api/app/terminals/{terminalId}/complete-auth
    /// </summary>
    public abstract class AuthenticationCompletionRequestDtoBase
    {
        /// <summary>
        /// ID du challenge à compléter
        /// </summary>
        [Required]
        public Guid ChallengeId { get; set; }

        /// <summary>
        /// Signature RSA du challenge data (Base64)
        /// </summary>
        [Required]
        [StringLength(1024)] // RSA 2048 signature en Base64
        public string Signature { get; set; } = null!;

        /// <summary>
        /// Timestamp de la réponse (ISO 8601)
        /// </summary>
        [Required]
        public DateTime ResponseTimestamp { get; set; }

        /// <summary>
        /// Hash de vérification de l'intégrité
        /// </summary>
        [StringLength(128)]
        public string? IntegrityHash { get; set; }

        /// <summary>
        /// Données additionnelles (biométrie, localisation, etc.)
        /// </summary>
        public Dictionary<string, string>? AdditionalData { get; set; }

        /// <summary>
        /// Version du protocole d'authentification
        /// </summary>
        [StringLength(10)]
        public string ProtocolVersion { get; set; } = "1.0";
    }

    /// <summary>
    /// DTO concret pour AuthenticationCompletionRequest
    /// </summary>
    public class AuthenticationCompletionRequestDto : AuthenticationCompletionRequestDtoBase
    {
    }
}
 