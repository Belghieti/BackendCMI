using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.TpeConfiguration.TpeConfiguration;

namespace CMIBills.TpeConfiguration.Data.Repositories
{
    /// <summary>
    /// Implémentation du repository pour les configurations TPE
    /// </summary>
    public class TpeConfigurationRepository : EfCoreRepository<TpeConfigurationDbContext, TpeConfigurationEntity, Guid>, ITpeConfigurationRepository
    {
        /// <summary>
        /// Constructeur
        /// </summary>
        /// <param name="dbContextProvider">Provider du contexte de base de données</param>
        public TpeConfigurationRepository(IDbContextProvider<TpeConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        /// <summary>
        /// Récupère une configuration par son nom
        /// </summary>
        /// <param name="name">Nom de la configuration</param>
        /// <param name="cancellationToken">Token d'annulation</param>
        /// <returns>Configuration TPE</returns>
        public async Task<TpeConfigurationEntity> FindByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(x => x.Name == name, cancellationToken);
        }

        /// <summary>
        /// Vérifie si une configuration avec le même nom existe
        /// </summary>
        /// <param name="name">Nom de la configuration</param>
        /// <param name="id">ID à exclure de la recherche</param>
        /// <param name="cancellationToken">Token d'annulation</param>
        /// <returns>True si une configuration existe</returns>
        public async Task<bool> ExistsByNameAsync(string name, Guid? id = null, CancellationToken cancellationToken = default)
        {
            var query = (await GetQueryableAsync()).Where(x => x.Name == name);
            
            if (id.HasValue)
            {
                query = query.Where(x => x.Id != id.Value);
            }

            return await query.AnyAsync(cancellationToken);
        }
    }
}
