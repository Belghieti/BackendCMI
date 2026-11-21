using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.ThemeManagement.Entities.CreditorThemes;
using CMIBills.ThemeManagement.Specifications;

namespace CMIBills.ThemeManagement.Data.CreditorThemes;

/// <summary>
/// Implémentation EF Core du repository pour les thèmes de créanciers
/// </summary>
public class EfCoreCreditorThemeRepository :
    EfCoreRepository<ThemeManagementDbContext, CreditorTheme, string>,
    ICreditorThemeRepository
{
    public EfCoreCreditorThemeRepository(
        IDbContextProvider<ThemeManagementDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<CreditorTheme?> FindByCreditorIdAsync(string creditorId)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet.FirstOrDefaultAsync(theme => theme.CreditorId == creditorId);
    }

    public async Task<List<CreditorTheme>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? sorting,
        string? filter = null,
        bool? isActive = null)
    {
        var dbSet = await GetDbSetAsync();

        var query = dbSet.AsQueryable();

        // Appliquer les filtres
        if (!string.IsNullOrEmpty(filter))
        {
            query = query.Where(theme =>
                theme.CreditorName.Contains(filter) ||
                theme.CreditorShortName.Contains(filter) ||
                theme.CreditorId.Contains(filter));
        }

        if (isActive.HasValue)
        {
            query = query.Where(theme => theme.IsActive == isActive.Value);
        }

        // Appliquer le tri
        if (!string.IsNullOrEmpty(sorting))
        {
            query = query.OrderBy(sorting);
        }
        else
        {
            query = query.OrderByDescending(theme => theme.CreationTime);
        }

        // Pagination
        query = query
            .Skip(skipCount)
            .Take(maxResultCount);

        return await query.ToListAsync();
    }

    public async Task<long> GetCountAsync(
        string? filter = null,
        bool? isActive = null)
    {
        var dbSet = await GetDbSetAsync();

        var query = dbSet.AsQueryable();

        // Appliquer les filtres
        if (!string.IsNullOrEmpty(filter))
        {
            query = query.Where(theme =>
                theme.CreditorName.Contains(filter) ||
                theme.CreditorShortName.Contains(filter) ||
                theme.CreditorId.Contains(filter));
        }

        if (isActive.HasValue)
        {
            query = query.Where(theme => theme.IsActive == isActive.Value);
        }

        return await query.LongCountAsync();
    }

    public async Task<List<CreditorTheme>> GetActiveThemesAsync()
    {
        var specification = new ActiveThemesSpecification();
        return await (await GetQueryableAsync())
            .Where(specification.ToExpression())
            .ToListAsync();
    }

    public async Task<List<CreditorTheme>> GetThemesByCreditorAsync(string creditorName)
    {
        var specification = new ThemesByCreditorSpecification(creditorName);
        return await (await GetQueryableAsync())
            .Where(specification.ToExpression())
            .ToListAsync();
    }

    public async Task<bool> ExistsAsync(string creditorId)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet.AnyAsync(theme => theme.CreditorId == creditorId);
    }

    public async Task DeleteByCreditorIdAsync(string creditorId)
    {
        var theme = await FindByCreditorIdAsync(creditorId);

        if (theme != null)
        {
            await DeleteAsync(theme);
        }
    }
}
