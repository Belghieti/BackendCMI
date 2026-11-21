using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Data;
using CMIBills.Payment.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Payment.Data.Authorization
{
    /// <inheritdoc cref="IActorHierarchyReadRepository"/>
    public class ActorHierarchyReadRepository : IActorHierarchyReadRepository, ITransientDependency
    {
        private readonly IDbContextProvider<PaymentDbContext> _dbContextProvider;

        public ActorHierarchyReadRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
        {
            _dbContextProvider = dbContextProvider;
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

        public async Task<TerminalActorHierarchy> GetTerminalHierarchyAsync(Guid terminalInternalId, CancellationToken cancellationToken = default)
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

        public async Task<List<Guid>> GetChildPdvActorIdsByParentAsync(Guid parentActorId, CancellationToken cancellationToken = default)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();

            return await dbContext.Set<PointsOfServiceRef>()
                .AsNoTracking()
                .Where(p => p.ParentActorId == parentActorId)
                .Select(p => p.ActorId)
                .ToListAsync(cancellationToken);
        }

        public async Task<PdvAncestry?> GetPdvAncestryByActorIdAsync(Guid actorId, CancellationToken cancellationToken = default)
        {
            var dbContext = await _dbContextProvider.GetDbContextAsync();

            var row = await dbContext.Set<PointsOfServiceRef>()
                .AsNoTracking()
                .Where(p => p.ActorId == actorId)
                .Select(p => new { p.ActorId, p.ParentActorId })
                .FirstOrDefaultAsync(cancellationToken);

            return row == null ? null : new PdvAncestry(row.ActorId, row.ParentActorId);
        }

        public async Task<List<Guid>> GetHostedTerminalIdsAsync(Guid hostTerminalId, CancellationToken cancellationToken = default)
        {
            if (hostTerminalId == Guid.Empty)
            {
                return new List<Guid>();
            }

            var dbContext = await _dbContextProvider.GetDbContextAsync();

            // Ordered by Id so two identical reads produce the same array; soft-deleted merchants are
            // excluded, because a detached merchant's payments must stop being readable from the box.
            return await dbContext.Set<TerminalHierarchyRef>()
                .AsNoTracking()
                .Where(t => !t.IsDeleted && t.ParentTerminalId == hostTerminalId)
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
