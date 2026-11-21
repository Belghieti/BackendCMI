using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// Service d'application pour la gestion des thèmes de créanciers
/// </summary>
public interface ICreditorThemeAppService : IApplicationService
{
    /// <summary>
    /// Récupère un thème par ID de créancier
    /// </summary>
    Task<CreditorThemeDto> GetAsync(string creditorId);

    /// <summary>
    /// Récupère une liste paginée de thèmes
    /// </summary>
    Task<PagedResultDto<CreditorThemeDto>> GetListAsync(GetCreditorThemesInput input);

    /// <summary>
    /// Crée un nouveau thème
    /// </summary>
    Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input);

    /// <summary>
    /// Met à jour un thème existant
    /// </summary>
    Task<CreditorThemeDto> UpdateAsync(string creditorId, UpdateCreditorThemeDto input);

    /// <summary>
    /// Supprime un thème
    /// </summary>
    Task DeleteAsync(string creditorId);

    /// <summary>
    /// Active un thème
    /// </summary>
    Task<CreditorThemeDto> ActivateAsync(string creditorId);

    /// <summary>
    /// Désactive un thème
    /// </summary>
    Task<CreditorThemeDto> DeactivateAsync(string creditorId);

    /// <summary>
    /// Récupère tous les thèmes actifs
    /// </summary>
    Task<List<CreditorThemeDto>> GetActiveThemesAsync();

    /// <summary>
    /// Vérifie si un thème existe pour un créancier
    /// </summary>
    Task<bool> ExistsAsync(string creditorId);

    /// <summary>
    /// Génère un thème par défaut pour un créancier
    /// </summary>
    Task<CreditorThemeDto> GenerateDefaultThemeAsync(string creditorId, string creditorName, string creditorShortName);
}
