using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.TpeConfiguration.TpeConfiguration.Dtos;
using CMIBills.TpeConfiguration.TpeConfiguration;
using Newtonsoft.Json;
using System.Linq.Dynamic.Core;
using Volo.Abp.Linq;

namespace CMIBills.TpeConfiguration.TpeConfiguration
{
    /// <summary>
    /// Service d'application pour la gestion des configurations TPE
    /// </summary>
    public class TpeConfigurationAppService : ApplicationService, ITpeConfigurationAppService
    {
        private readonly IRepository<TpeConfigurationEntity, Guid> _tpeConfigurationRepository;

        /// <summary>
        /// Constructeur
        /// </summary>
        /// <param name="tpeConfigurationRepository">Repository des configurations TPE</param>
        public TpeConfigurationAppService(IRepository<TpeConfigurationEntity, Guid> tpeConfigurationRepository)
        {
            _tpeConfigurationRepository = tpeConfigurationRepository;
        }

        /// <summary>
        /// Récupère la liste paginée des configurations TPE
        /// </summary>
        /// <param name="input">Paramètres de filtrage et pagination</param>
        /// <returns>Liste paginée des configurations TPE</returns>
        public async Task<PagedResultDto<TpeConfigurationDto>> GetListAsync(GetTpeConfigurationInput input)
        {
            var queryable = await _tpeConfigurationRepository.GetQueryableAsync();

            queryable = queryable
                .WhereIf(!string.IsNullOrWhiteSpace(input.Name), x => x.Name.Contains(input.Name))
                .WhereIf(input.IsActive.HasValue, x => x.IsActive == input.IsActive);

            var totalCount = await AsyncExecuter.CountAsync(queryable);

            if (!string.IsNullOrWhiteSpace(input.Sorting))
            {
                queryable = queryable.OrderBy(input.Sorting);
            }
            else
            {
                queryable = queryable.OrderBy(x => x.Name);
            }

            queryable = queryable
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount);

            var entities = await AsyncExecuter.ToListAsync(queryable);
            var dtos = entities.Select(MapToDto).ToList();

            return new PagedResultDto<TpeConfigurationDto>(totalCount, dtos);
        }

        /// <summary>
        /// Récupère une configuration TPE spécifique par son ID
        /// </summary>
        /// <param name="id">Identifiant unique de la configuration</param>
        /// <returns>Configuration TPE</returns>
        public async Task<TpeConfigurationDto> GetAsync(Guid id)
        {
            var entity = await _tpeConfigurationRepository.GetAsync(id);
            return MapToDto(entity);
        }

        /// <summary>
        /// Crée une nouvelle configuration TPE
        /// </summary>
        /// <param name="input">Données de création</param>
        /// <returns>Configuration TPE créée</returns>
        public async Task<TpeConfigurationDto> CreateAsync(TpeConfigurationCreateDto input)
        {
            // Vérifier si une configuration avec le même nom existe déjà
            var existingConfiguration = await _tpeConfigurationRepository.FirstOrDefaultAsync(x => x.Name == input.Name);
            if (existingConfiguration != null)
            {
                throw new UserFriendlyException($"Une configuration avec le nom '{input.Name}' existe déjà.");
            }

            var entity = new TpeConfigurationEntity(
                GuidGenerator.Create(),
                input.Name,
                input.Description,
                input.ConfigurationJson,
                input.IsActive
            );

            await _tpeConfigurationRepository.InsertAsync(entity);

            return MapToDto(entity);
        }

        /// <summary>
        /// Met à jour une configuration TPE existante
        /// </summary>
        /// <param name="id">Identifiant de la configuration à modifier</param>
        /// <param name="input">Nouvelles données</param>
        /// <returns>Configuration TPE mise à jour</returns>
        public async Task<TpeConfigurationDto> UpdateAsync(Guid id, TpeConfigurationUpdateDto input)
        {
            var entity = await _tpeConfigurationRepository.GetAsync(id);

            // Vérifier si une autre configuration avec le même nom existe
            var existingConfiguration = await _tpeConfigurationRepository.FirstOrDefaultAsync(x => x.Name == input.Name && x.Id != id);
            if (existingConfiguration != null)
            {
                throw new UserFriendlyException($"Une configuration avec le nom '{input.Name}' existe déjà.");
            }

            entity.Name = input.Name;
            entity.Description = input.Description;
            entity.ConfigurationJson = input.ConfigurationJson;
            entity.IsActive = input.IsActive;

            await _tpeConfigurationRepository.UpdateAsync(entity);

            return MapToDto(entity);
        }

        /// <summary>
        /// Supprime une configuration TPE
        /// </summary>
        /// <param name="id">Identifiant de la configuration à supprimer</param>
        public async Task DeleteAsync(Guid id)
        {
            await _tpeConfigurationRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Récupère la configuration TPE par défaut (fichier JSON de ressource)
        /// </summary>
        /// <returns>Configuration TPE par défaut</returns>
        public async Task<TpePaymentConfigurationDto> GetDefaultConfigurationAsync()
        {
            try
            {
                // Lire le fichier de configuration par défaut
                var filePath = Path.Combine(AppContext.BaseDirectory, "Resources", "tpe_payment_config_mock.json");
                if (File.Exists(filePath))
                {
                    var jsonContent = await File.ReadAllTextAsync(filePath);
                    return JsonConvert.DeserializeObject<TpePaymentConfigurationDto>(jsonContent);
                }
                else
                {
                    // Si le fichier n'existe pas, retourner une configuration par défaut
                    return new TpePaymentConfigurationDto
                    {
                        Id = "default",
                        Name = "Configuration par défaut",
                        Version = "1.0.0",
                        Settings = new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "timeout", 30 },
                            { "retryCount", 3 }
                        },
                        SupportedPaymentMethods = new System.Collections.Generic.List<string>
                        {
                            "Carte bancaire",
                            "Espèces",
                            "Chèque"
                        },
                        SupportedCurrencies = new System.Collections.Generic.List<string>
                        {
                            "MAD",
                            "EUR",
                            "USD"
                        },
                        TerminalConfiguration = new TerminalConfigurationDto
                        {
                            TerminalType = "Standard",
                            TerminalModel = "TPE-2024",
                            NetworkConfiguration = new NetworkConfigurationDto
                            {
                                ServerIp = "192.168.1.100",
                                ServerPort = 8080,
                                ConnectionTimeout = 30
                            },
                            SecurityConfiguration = new SecurityConfigurationDto
                            {
                                EncryptionKey = "default-key",
                                EncryptionAlgorithm = "AES-256",
                                SslCertificate = "default-cert"
                            }
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erreur lors de la lecture de la configuration par défaut");
                throw new UserFriendlyException("Impossible de charger la configuration par défaut.");
            }
        }

        /// <summary>
        /// Valide une configuration TPE
        /// </summary>
        /// <param name="configuration">Configuration à valider</param>
        /// <returns>Résultat de validation</returns>
        public async Task<TpeConfigurationValidationResultDto> ValidateConfigurationAsync(TpePaymentConfigurationDto configuration)
        {
            var result = new TpeConfigurationValidationResultDto();

            try
            {
                // Validation de base
                if (string.IsNullOrWhiteSpace(configuration.Name))
                {
                    result.Errors.Add("Le nom de la configuration est requis.");
                }

                if (string.IsNullOrWhiteSpace(configuration.Version))
                {
                    result.Errors.Add("La version de la configuration est requise.");
                }

                if (configuration.TerminalConfiguration == null)
                {
                    result.Errors.Add("La configuration du terminal est requise.");
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(configuration.TerminalConfiguration.TerminalType))
                    {
                        result.Errors.Add("Le type de terminal est requis.");
                    }

                    if (configuration.TerminalConfiguration.NetworkConfiguration == null)
                    {
                        result.Errors.Add("La configuration réseau est requise.");
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(configuration.TerminalConfiguration.NetworkConfiguration.ServerIp))
                        {
                            result.Errors.Add("L'adresse IP du serveur est requise.");
                        }

                        if (configuration.TerminalConfiguration.NetworkConfiguration.ServerPort <= 0)
                        {
                            result.Errors.Add("Le port du serveur doit être supérieur à 0.");
                        }
                    }
                }

                if (configuration.SupportedPaymentMethods == null || !configuration.SupportedPaymentMethods.Any())
                {
                    result.Warnings.Add("Aucune méthode de paiement n'est configurée.");
                }

                if (configuration.SupportedCurrencies == null || !configuration.SupportedCurrencies.Any())
                {
                    result.Warnings.Add("Aucune devise n'est configurée.");
                }

                result.IsValid = !result.Errors.Any();
                result.Message = result.IsValid 
                    ? "La configuration est valide." 
                    : "La configuration contient des erreurs.";

                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erreur lors de la validation de la configuration");
                result.Errors.Add("Erreur lors de la validation de la configuration.");
                result.IsValid = false;
                result.Message = "Erreur lors de la validation.";
                return result;
            }
        }

        /// <summary>
        /// Mappe une entité vers un DTO
        /// </summary>
        /// <param name="entity">Entité à mapper</param>
        /// <returns>DTO mappé</returns>
        private static TpeConfigurationDto MapToDto(TpeConfigurationEntity entity)
        {
            return new TpeConfigurationDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Description = entity.Description,
                ConfigurationJson = entity.ConfigurationJson,
                IsActive = entity.IsActive,
                CreationTime = entity.CreationTime,
                LastModificationTime = entity.LastModificationTime
            };
        }
    }
}
