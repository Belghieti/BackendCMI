using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour le résultat de vérification matérielle
    /// Retourné par le endpoint POST /api/app/terminals/{terminalId}/verify-hardware
    /// </summary>
    public abstract class HardwareVerificationResultDtoBase : EntityDto<Guid>
    {
        /// <summary>
        /// Résultat de la vérification (true = hardware conforme)
        /// </summary>
        [Required]
        public bool Verified { get; set; }

        /// <summary>
        /// Niveau de confiance (HIGH, MEDIUM, LOW, CRITICAL)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string TrustLevel { get; set; } = "MEDIUM";

        /// <summary>
        /// Liste des discrepancies détectées
        /// </summary>
        public List<string> Discrepancies { get; set; } = new();

        /// <summary>
        /// Actions recommandées
        /// </summary>
        public List<string> RecommendedActions { get; set; } = new();

        /// <summary>
        /// Timestamp de la vérification
        /// </summary>
        [Required]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Score de sécurité (0-100)
        /// </summary>
        [Range(0, 100)]
        public int SecurityScore { get; set; }

        /// <summary>
        /// Détails de l'analyse de sécurité
        /// </summary>
        public SecurityAnalysisDto? SecurityAnalysis { get; set; }

        /// <summary>
        /// Prochaine vérification recommandée
        /// </summary>
        public DateTime? NextVerificationRecommended { get; set; }

        /// <summary>
        /// Raison principale de l'échec (si vérifié = false)
        /// </summary>
        [StringLength(200)]
        public string? FailureReason { get; set; }

        /// <summary>
        /// Données de diagnostic
        /// </summary>
        public Dictionary<string, string>? DiagnosticData { get; set; }
    }

    /// <summary>
    /// DTO concret pour HardwareVerificationResult
    /// </summary>
    public class HardwareVerificationResultDto : HardwareVerificationResultDtoBase
    {
    }

    /// <summary>
    /// DTO pour l'analyse de sécurité détaillée
    /// </summary>
    public class SecurityAnalysisDto
    {
        /// <summary>
        /// Statut de l'intégrité du device
        /// </summary>
        [Required]
        [StringLength(20)]
        public string IntegrityStatus { get; set; } = "UNKNOWN";

        /// <summary>
        /// Détection de tampering
        /// </summary>
        public bool TamperingDetected { get; set; }

        /// <summary>
        /// Niveau de risque (LOW, MEDIUM, HIGH, CRITICAL)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string RiskLevel { get; set; } = "MEDIUM";

        /// <summary>
        /// Indicateurs de compromission
        /// </summary>
        public List<string> CompromiseIndicators { get; set; } = new();

        /// <summary>
        /// Statut du bootloader
        /// </summary>
        [StringLength(20)]
        public string? BootloaderStatus { get; set; }

        /// <summary>
        /// Vérification de signature système
        /// </summary>
        public bool SystemSignatureValid { get; set; }

        /// <summary>
        /// Applications suspectes détectées
        /// </summary>
        public List<string> SuspiciousApps { get; set; } = new();
    }
}
 