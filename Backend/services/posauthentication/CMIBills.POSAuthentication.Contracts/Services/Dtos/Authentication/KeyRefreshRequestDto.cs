using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour la demande de rafraîchissement des clés RSA
    /// Utilisé pour le endpoint POST /api/app/terminals/{terminalId}/refresh-keys
    /// </summary>
    public abstract class KeyRefreshRequestDtoBase
    {
        /// <summary>
        /// Clé publique RSA actuelle (format PEM)
        /// </summary>
        [Required]
        [StringLength(2048)]
        public string CurrentPublicKey { get; set; } = null!;

        /// <summary>
        /// Nouvelle clé publique RSA (format PEM)
        /// </summary>
        [Required]
        [StringLength(2048)]
        public string NewPublicKey { get; set; } = null!;

        /// <summary>
        /// Raison du changement de clé (ROTATION, COMPROMISED, EXPIRED, SECURITY_UPGRADE)
        /// </summary>
        [Required]
        [StringLength(50)]
        public string KeyChangeReason { get; set; } = null!;

        /// <summary>
        /// Signature de la nouvelle clé avec l'ancienne clé privée
        /// </summary>
        [Required]
        [StringLength(1024)]
        public string Signature { get; set; } = null!;

        /// <summary>
        /// Timestamp de la demande
        /// </summary>
        [Required]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Challenge optionnel pour validation supplémentaire
        /// </summary>
        [StringLength(512)]
        public string? ValidationChallenge { get; set; }

        /// <summary>
        /// Métadonnées de la clé
        /// </summary>
        public KeyMetadataDto? KeyMetadata { get; set; }
    }

    /// <summary>
    /// DTO concret pour KeyRefreshRequest
    /// </summary>
    public class KeyRefreshRequestDto : KeyRefreshRequestDtoBase
    {
    }

    /// <summary>
    /// DTO pour les métadonnées de clé cryptographique
    /// </summary>
    public class KeyMetadataDto
    {
        /// <summary>
        /// Algorithme cryptographique (RSA-2048, RSA-4096)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string Algorithm { get; set; } = "RSA-2048";

        /// <summary>
        /// Taille de la clé en bits
        /// </summary>
        [Range(2048, 8192)]
        public int KeySize { get; set; } = 2048;

        /// <summary>
        /// Format de la clé (PEM, DER)
        /// </summary>
        [StringLength(10)]
        public string Format { get; set; } = "PEM";

        /// <summary>
        /// Date de génération de la clé
        /// </summary>
        [Required]
        public DateTime GeneratedAt { get; set; }

        /// <summary>
        /// Empreinte SHA-256 de la clé publique
        /// </summary>
        [StringLength(64)]
        public string? PublicKeyFingerprint { get; set; }

        /// <summary>
        /// Utilisation prévue de la clé (AUTHENTICATION, SIGNING, ENCRYPTION)
        /// </summary>
        [Required]
        [StringLength(50)]
        public string KeyUsage { get; set; } = "AUTHENTICATION";

        /// <summary>
        /// Niveau de sécurité du stockage (HARDWARE, SOFTWARE, TEE)
        /// </summary>
        [StringLength(20)]
        public string? StorageLevel { get; set; }
    }
}
 