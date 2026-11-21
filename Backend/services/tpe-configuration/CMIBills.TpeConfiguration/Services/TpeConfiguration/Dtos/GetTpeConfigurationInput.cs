using Volo.Abp.Application.Dtos;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour les paramètres de filtrage et pagination des configurations TPE
    /// </summary>
    public class GetTpeConfigurationInput : PagedAndSortedResultRequestDto
    {
        /// <summary>
        /// Filtre par nom
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Filtre par statut actif
        /// </summary>
        public bool? IsActive { get; set; }
    }
}
