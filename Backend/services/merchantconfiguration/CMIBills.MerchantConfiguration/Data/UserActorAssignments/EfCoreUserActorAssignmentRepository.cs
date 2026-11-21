using CMIBills.MerchantConfiguration.Enums;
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

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class EfCoreUserActorAssignmentRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, UserActorAssignment, Guid>
    {
        public EfCoreUserActorAssignmentRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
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

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, userId, actorId, assignedActorType, isActive, assignedBy, expiresAtMin, expiresAtMax, reason);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<UserActorAssignment>> GetListAsync(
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
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? UserActorAssignmentConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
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
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<UserActorAssignment> ApplyFilter(
            IQueryable<UserActorAssignment> query,
            string? filterText = null,
            Guid? userId = null,
            Guid? actorId = null,
            ActorType? assignedActorType = null,
            bool? isActive = null,
            Guid? assignedBy = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? reason = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Reason!.Contains(filterText!))
                    .WhereIf(userId.HasValue, e => e.UserId == userId)
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(assignedActorType.HasValue, e => e.AssignedActorType == assignedActorType)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(assignedBy.HasValue, e => e.AssignedBy == assignedBy)
                    .WhereIf(expiresAtMin.HasValue, e => e.ExpiresAt >= expiresAtMin!.Value)
                    .WhereIf(expiresAtMax.HasValue, e => e.ExpiresAt <= expiresAtMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(reason), e => e.Reason.Contains(reason));
        }
    }
}