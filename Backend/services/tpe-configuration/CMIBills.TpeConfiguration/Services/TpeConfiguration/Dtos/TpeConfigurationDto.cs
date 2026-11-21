using System;
using Volo.Abp.Application.Dtos;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour la configuration TPE
    /// </summary>
    public class TpeConfigurationDto : EntityDto<Guid>
    {
        /// <summary>
        /// Nom de la configuration
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Description de la configuration
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Configuration JSON du TPE
        /// </summary>
        public string ConfigurationJson { get; set; }

        /// <summary>
        /// Indique si la configuration est active
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Date de création
        /// </summary>
        public DateTime CreationTime { get; set; }

        /// <summary>
        /// Date de dernière modification
        /// </summary>
        public DateTime? LastModificationTime { get; set; }
    }
}
