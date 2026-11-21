using System.ComponentModel.DataAnnotations;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour la mise à jour d'une configuration TPE
    /// </summary>
    public class TpeConfigurationUpdateDto
    {
        /// <summary>
        /// Nom de la configuration
        /// </summary>
        [Required]
        [StringLength(256)]
        public string Name { get; set; }

        /// <summary>
        /// Description de la configuration
        /// </summary>
        [StringLength(1000)]
        public string Description { get; set; }

        /// <summary>
        /// Configuration JSON du TPE
        /// </summary>
        [Required]
        public string ConfigurationJson { get; set; }

        /// <summary>
        /// Indique si la configuration est active
        /// </summary>
        public bool IsActive { get; set; }
    }
}
