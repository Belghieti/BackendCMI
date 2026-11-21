using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using CMIBills.ThemeManagement.Entities.CreditorThemes;

namespace CMIBills.ThemeManagement.Data.CreditorThemes;

/// <summary>
/// Interface du repository pour les thèmes de créanciers
/// </summary>
public interface ICreditorThemeRepository : IRepository<CreditorTheme, string>
{
    /// <summary>
    /// Trouve un thème par ID de créancier
    /// </summary>
    Task<CreditorTheme?> FindByCreditorIdAsync(string creditorId);

    /// <summary>
    /// Récupère une liste paginée de thèmes
    /// </summary>
    Task<List<CreditorTheme>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? sorting,
        string? filter = null,
        bool? isActive = null);

    /// <summary>
    /// Compte le nombre de thèmes selon les filtres
    /// </summary>
    Task<long> GetCountAsync(
        string? filter = null,
        bool? isActive = null);

    /// <summary>
    /// Récupère tous les thèmes actifs
    /// </summary>
    Task<List<CreditorTheme>> GetActiveThemesAsync();

    /// <summary>
    /// Récupère les thèmes par nom de créancier
    /// </summary>
    Task<List<CreditorTheme>> GetThemesByCreditorAsync(string creditorName);

    /// <summary>
    /// Vérifie si un thème existe pour un créancier
    /// </summary>
    Task<bool> ExistsAsync(string creditorId);

    /// <summary>
    /// Supprime un thème par ID de créancier
    /// </summary>
    Task DeleteByCreditorIdAsync(string creditorId);
}
