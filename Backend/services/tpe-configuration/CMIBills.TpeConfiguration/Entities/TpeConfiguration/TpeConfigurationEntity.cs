using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace CMIBills.TpeConfiguration.TpeConfiguration
{
    /// <summary>
    /// Entité pour la configuration TPE
    /// </summary>
    public class TpeConfigurationEntity : FullAuditedAggregateRoot<Guid>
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
        /// Constructeur par défaut
        /// </summary>
        protected TpeConfigurationEntity()
        {
        }

        /// <summary>
        /// Constructeur avec paramètres
        /// </summary>
        /// <param name="id">Identifiant unique</param>
        /// <param name="name">Nom de la configuration</param>
        /// <param name="description">Description</param>
        /// <param name="configurationJson">Configuration JSON</param>
        /// <param name="isActive">Statut actif</param>
        public TpeConfigurationEntity(
            Guid id,
            string name,
            string? description = null,
            string? configurationJson = null,
            bool isActive = true)
            : base(id)
        {
            Name = name;
            Description = description;
            ConfigurationJson = configurationJson;
            IsActive = isActive;
        }
    }
}
