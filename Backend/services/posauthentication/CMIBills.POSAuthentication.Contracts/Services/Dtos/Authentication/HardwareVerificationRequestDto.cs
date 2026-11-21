using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// DTO pour la demande de vérification matérielle
    /// Utilisé pour le endpoint POST /api/app/terminals/{terminalId}/verify-hardware
    /// </summary>
    public abstract class HardwareVerificationRequestDtoBase
    {
        /// <summary>
        /// Empreinte matérielle actuelle du terminal
        /// </summary>
        [Required]
        [StringLength(512)]
        public string CurrentImprint { get; set; } = null!;

        /// <summary>
        /// Caractéristiques détaillées du device
        /// </summary>
        [Required]
        public DeviceCharacteristicsDto DeviceCharacteristics { get; set; } = null!;

        /// <summary>
        /// Niveau de vérification demandé (BASIC, STANDARD, STRICT)
        /// </summary>
        [Required]
        [StringLength(20)]
        public string VerificationLevel { get; set; } = "STANDARD";

        /// <summary>
        /// Timestamp de la vérification
        /// </summary>
        [Required]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Contexte de vérification (STARTUP, PERIODIC, SUSPICIOUS)
        /// </summary>
        [StringLength(50)]
        public string? VerificationContext { get; set; }
    }

    /// <summary>
    /// DTO concret pour HardwareVerificationRequest
    /// </summary>
    public class HardwareVerificationRequestDto : HardwareVerificationRequestDtoBase
    {
    }

    /// <summary>
    /// DTO pour les caractéristiques détaillées du device
    /// </summary>
    public class DeviceCharacteristicsDto
    {
        /// <summary>
        /// Numéro de série du processeur/device
        /// </summary>
        [Required]
        [StringLength(100)]
        public string SerialNumber { get; set; } = null!;

        /// <summary>
        /// Adresse MAC primaire
        /// </summary>
        [StringLength(17)]
        public string? MacAddress { get; set; }

        /// <summary>
        /// Android ID unique
        /// </summary>
        [Required]
        [StringLength(64)]
        public string AndroidId { get; set; } = null!;

        /// <summary>
        /// Build fingerprint Android
        /// </summary>
        [Required]
        [StringLength(255)]
        public string BuildFingerprint { get; set; } = null!;

        /// <summary>
        /// IMEI (si disponible)
        /// </summary>
        [StringLength(15)]
        public string? Imei { get; set; }

        /// <summary>
        /// Fabricant du device
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Manufacturer { get; set; } = null!;

        /// <summary>
        /// Modèle du device
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Model { get; set; } = null!;

        /// <summary>
        /// Version Android
        /// </summary>
        [Required]
        [StringLength(20)]
        public string AndroidVersion { get; set; } = null!;

        /// <summary>
        /// Niveau de patch de sécurité
        /// </summary>
        [StringLength(20)]
        public string? SecurityPatchLevel { get; set; }

        /// <summary>
        /// Statut root/jailbreak
        /// </summary>
        public bool IsRooted { get; set; }

        /// <summary>
        /// Exécution sur émulateur
        /// </summary>
        public bool IsEmulator { get; set; }

        /// <summary>
        /// Niveau API Android
        /// </summary>
        public int ApiLevel { get; set; }

        /// <summary>
        /// Caractéristiques hardware additionnelles
        /// </summary>
        public Dictionary<string, string>? AdditionalCharacteristics { get; set; }
    }
}
 