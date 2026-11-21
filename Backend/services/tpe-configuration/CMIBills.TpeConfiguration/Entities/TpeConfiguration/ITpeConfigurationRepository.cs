using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.TpeConfiguration.TpeConfiguration
{
    /// <summary>
    /// Repository pour les configurations TPE
    /// </summary>
    public interface ITpeConfigurationRepository : IRepository<TpeConfigurationEntity, Guid>
    {
        /// <summary>
        /// Récupère une configuration par son nom
        /// </summary>
        /// <param name="name">Nom de la configuration</param>
        /// <param name="cancellationToken">Token d'annulation</param>
        /// <returns>Configuration TPE</returns>
        Task<TpeConfigurationEntity> FindByNameAsync(string name, CancellationToken cancellationToken = default);

        /// <summary>
        /// Vérifie si une configuration avec le même nom existe
        /// </summary>
        /// <param name="name">Nom de la configuration</param>
        /// <param name="id">ID à exclure de la recherche</param>
        /// <param name="cancellationToken">Token d'annulation</param>
        /// <returns>True si une configuration existe</returns>
        Task<bool> ExistsByNameAsync(string name, Guid? id = null, CancellationToken cancellationToken = default);
    }
}
