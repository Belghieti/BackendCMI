using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public class EfCoreUserActorAssignmentRepository : EfCoreUserActorAssignmentRepositoryBase, IUserActorAssignmentRepository
    {
        public EfCoreUserActorAssignmentRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public virtual async Task<List<UserActorAssignment>> GetByUserIdAsync(
            Guid userId,
            bool onlyActive = true,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();

            query = query.Where(x => x.UserId == userId);

            if (onlyActive)
            {
                query = query.Where(x => x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow));
            }

            return await query.ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<UserActorAssignment> FindByUserAndActorAsync(
            Guid userId,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();

            return await query.FirstOrDefaultAsync(
                x => x.UserId == userId && x.ActorId == actorId,
                GetCancellationToken(cancellationToken)
            );
        }

        public virtual async Task<bool> HasAssignmentAsync(
            Guid userId,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();

            return await query.AnyAsync(
                x => x.UserId == userId && x.ActorId == actorId,
                GetCancellationToken(cancellationToken)
            );
        }

        // W3 list-scoping ④ overloads. Reuse the generated ApplyFilter (from the base), then push the actor-scope
        // narrowing down as a SQL IN (ActorId ∈ actorScope) so paging/sorting still happen in the database. A null
        // actorScope leaves the query unscoped (WhereIf skips it), so callers can pass a nullable scope uniformly.
        public virtual async Task<List<UserActorAssignment>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, userId, actorId, assignedActorType, isActive, assignedBy, expiresAtMin, expiresAtMax, reason);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? UserActorAssignmentConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, userId, actorId, assignedActorType, isActive, assignedBy, expiresAtMin, expiresAtMax, reason);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }
    }
}