using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour la demande d'initiation d'authentification TPE
    /// Utilisé pour le endpoint POST /api/app/terminals/{terminalId}/initiate-auth
    /// </summary>
    public abstract class AuthenticationInitiationRequestDtoBase
    {
        /// <summary>
        /// Empreinte matérielle composite du terminal (Serial + MAC + AndroidID + Build fingerprint)
        /// </summary>
        [Required]
        [StringLength(AuthenticationConsts.HardwareImprintMaxLength)]
        public string HardwareImprint { get; set; } = null!;

        /// <summary>
        /// Type de challenge demandé (RSA_SIGNATURE, BIOMETRIC, etc.)
        /// </summary>
        [Required]
        [StringLength(AuthenticationConsts.ChallengeTypeMaxLength)]
        public string ChallengeType { get; set; } = null!;

        /// <summary>
        /// Clé publique RSA 2048 bits du terminal (format PEM)
        /// </summary>
        [Required]
        [StringLength(AuthenticationConsts.PublicKeyMaxLength)]
        public string PublicKey { get; set; } = null!;

        /// <summary>
        /// Timestamp de la demande (ISO 8601)
        /// </summary>
        [Required]
        public DateTime RequestTimestamp { get; set; }

        /// <summary>
        /// Données additionnelles (optionnel)
        /// </summary>
        public Dictionary<string, string>? AdditionalData { get; set; }
    }

    /// <summary>
    /// DTO concret pour AuthenticationInitiationRequest
    /// </summary>
    public class AuthenticationInitiationRequestDto : AuthenticationInitiationRequestDtoBase
    {
    }
}
 