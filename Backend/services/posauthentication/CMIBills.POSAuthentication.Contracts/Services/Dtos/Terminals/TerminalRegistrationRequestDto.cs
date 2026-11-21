using System.ComponentModel.DataAnnotations;

namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// DTO pour l'enregistrement initial d'un terminal TPE
    /// Utilisé par l'endpoint POST /api/app/terminals
    /// </summary>
    public class TerminalRegistrationRequestDto
    {
        /// <summary>
        /// Code unique du terminal (généré par l'application)
        /// </summary>
        [Required]
        [StringLength(100)]
        public string Code { get; set; } = null!;

        /// <summary>
        /// Description du terminal
        /// </summary>
        [Required]
        [StringLength(500)]
        public string Description { get; set; } = null!;

        /// <summary>
        /// Empreinte matérielle composite du terminal (Serial + MAC + AndroidID + Build fingerprint)
        /// </summary>
        [Required]
        [StringLength(1024)]
        public string Imprint { get; set; } = null!;

        /// <summary>
        /// Clé publique RSA 2048 bits du terminal (format PEM ou Base64)
        /// </summary>
        [Required]
        [StringLength(2048)]
        public string PublicKey { get; set; } = null!;
    }
}