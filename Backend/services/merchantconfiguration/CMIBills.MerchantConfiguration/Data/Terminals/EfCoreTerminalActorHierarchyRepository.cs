using CMIBills.MerchantConfiguration.Entities.Terminals;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.MerchantConfiguration.Data.Terminals
{
    public class EfCoreTerminalActorHierarchyRepository : ITerminalActorHierarchyRepository, ITransientDependency
    {
        private readonly IDbContextProvider<MerchantConfigurationDbContext> _dbContextProvider;

        public EfCoreTerminalActorHierarchyRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
        {
            _dbContextProvider = dbContextProvider;
        }

        public async Task<TerminalActorHierarchy> GetHierarchyAsync(Guid terminalInternalId, CancellationToken cancellationToken = default)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();

            var row = await dbContext.Set<TerminalHierarchyRef>()
                .AsNoTracking()
                .Where(t => t.Id == terminalInternalId && !t.IsDeleted)
                .Select(t => new { t.ActorId, t.PdvId, t.ParentActorId })
                .FirstOrDefaultAsync(cancellationToken);

            if (row == null)
            {
                return new TerminalActorHierarchy(null, null, null);
            }

            return new TerminalActorHierarchy(row.ActorId, row.PdvId, row.ParentActorId);
        }

        public async Task<List<Guid>> GetAllTerminalIdsAsync(CancellationToken cancellationToken = default)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();

            return await dbContext.Set<TerminalHierarchyRef>()
                .AsNoTracking()
                .Where(t => !t.IsDeleted)
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Guid>> GetTerminalIdsByActorAsync(Guid actorId, CancellationToken cancellationToken = default)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();

            return await dbContext.Set<TerminalHierarchyRef>()
                .AsNoTracking()
                .Where(t => !t.IsDeleted &&
                            (t.ActorId == actorId || t.PdvId == actorId || t.ParentActorId == actorId))
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<Guid>> GetHostedTerminalIdsAsync(Guid hostId, CancellationToken cancellationToken = default)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();

            // Ordered by Id: the requirement is that two identical reads produce the same array, not
            // that the array is chronological. Chronology would mean projecting CreationTime, i.e.
            // adding a column to a read-only view of a table this service does not own, for a
            // cosmetic gain the device can produce itself by sorting on merchant name.
            return await dbContext.Set<TerminalHierarchyRef>()
                .AsNoTracking()
                .Where(t => !t.IsDeleted && t.ParentTerminalId == hostId)
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<Guid>> GetHostTerminalIdsForAsync(
            IReadOnlyCollection<Guid> terminalIds,
            CancellationToken cancellationToken = default)
        {
            if (terminalIds == null || terminalIds.Count == 0)
            {
                return new List<Guid>();
            }

            var dbContext = await _dbContextProvider.GetDbContextAsync();

            // Soft-deleted rows are excluded on purpose: a deleted merchant no longer appears in any
            // box's composed configuration, so evicting its box on its behalf would be eviction for a
            // row nothing reads.
            var ids = terminalIds.Distinct().ToList();

            return await dbContext.Set<TerminalHierarchyRef>()
                .AsNoTracking()
                .Where(t => !t.IsDeleted && t.ParentTerminalId != null && ids.Contains(t.Id))
                .Select(t => t.ParentTerminalId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);
        }
    }
}
