using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using CMIBills.TpeConfiguration.TpeConfiguration.Dtos;

namespace CMIBills.TpeConfiguration.TpeConfiguration
{
    /// <summary>
    /// Service d'application pour la gestion des configurations TPE
    /// </summary>
    public interface ITpeConfigurationAppService : IApplicationService
    {
        /// <summary>
        /// Récupère la liste paginée des configurations TPE
        /// </summary>
        /// <param name="input">Paramètres de filtrage et pagination</param>
        /// <returns>Liste paginée des configurations TPE</returns>
        Task<PagedResultDto<TpeConfigurationDto>> GetListAsync(GetTpeConfigurationInput input);

        /// <summary>
        /// Récupère une configuration TPE spécifique par son ID
        /// </summary>
        /// <param name="id">Identifiant unique de la configuration</param>
        /// <returns>Configuration TPE</returns>
        Task<TpeConfigurationDto> GetAsync(Guid id);

        /// <summary>
        /// Crée une nouvelle configuration TPE
        /// </summary>
        /// <param name="input">Données de création</param>
        /// <returns>Configuration TPE créée</returns>
        Task<TpeConfigurationDto> CreateAsync(TpeConfigurationCreateDto input);

        /// <summary>
        /// Met à jour une configuration TPE existante
        /// </summary>
        /// <param name="id">Identifiant de la configuration à modifier</param>
        /// <param name="input">Nouvelles données</param>
        /// <returns>Configuration TPE mise à jour</returns>
        Task<TpeConfigurationDto> UpdateAsync(Guid id, TpeConfigurationUpdateDto input);

        /// <summary>
        /// Supprime une configuration TPE
        /// </summary>
        /// <param name="id">Identifiant de la configuration à supprimer</param>
        Task DeleteAsync(Guid id);

        /// <summary>
        /// Récupère la configuration TPE par défaut (fichier JSON de ressource)
        /// </summary>
        /// <returns>Configuration TPE par défaut</returns>
        Task<TpePaymentConfigurationDto> GetDefaultConfigurationAsync();

        /// <summary>
        /// Valide une configuration TPE
        /// </summary>
        /// <param name="configuration">Configuration à valider</param>
        /// <returns>Résultat de validation</returns>
        Task<TpeConfigurationValidationResultDto> ValidateConfigurationAsync(TpePaymentConfigurationDto configuration);
    }
}
