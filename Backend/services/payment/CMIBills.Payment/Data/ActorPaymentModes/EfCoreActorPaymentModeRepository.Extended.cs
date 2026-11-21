using CMIBills.Payment.Data;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using CMIBills.Payment.PaymentModes;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Payment.ActorPaymentModes
{
    public class EfCoreActorPaymentModeRepository : EfCoreActorPaymentModeRepositoryBase, IActorPaymentModeRepository
    {
        public EfCoreActorPaymentModeRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        // W4 actor-scoping overloads (MANAGEMENT). Reuse the generated ApplyFilter, then push the actor-scope
        // narrowing down as a SQL IN (ActorId ∈ actorScope) so paging/sorting still happen in the database.
        // A null actorScope leaves the query unscoped (WhereIf skips it). These do NOT touch the RESOLUTION
        // methods below (GetActiveModesByActorAsync / FindModeByCodeAndActorAsync / FindExplicitAuthRequirementAsync).
        public virtual async Task<List<ActorPaymentMode>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, paymentModeIdMin, paymentModeIdMax, isEnabled, actorType, actorTypeId);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorPaymentModeConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, paymentModeIdMin, paymentModeIdMax, isEnabled, actorType, actorTypeId);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        public async Task<List<PaymentMode>> GetActiveModesByActorAsync(
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId)
        {
            var dbContext = await GetDbContextAsync();

            var hierarchy = ResolveHierarchy(startType, terminalId, pdvId, operatorId)
                .ToList();

            if (!hierarchy.Any())
                return new List<PaymentMode>();

            var actorIds = hierarchy.Select(x => x.ActorId).ToList();

            // Load ALL active modes for relevant actors in ONE query
            var configs = await (
                from apm in dbContext.Set<ActorPaymentMode>()
                join pm in dbContext.Set<PaymentMode>()
                    on apm.PaymentModeId equals pm.Id
                where apm.IsEnabled
                      && pm.IsActive
                      && actorIds.Contains(apm.ActorId)
                select new
                {
                    apm.ActorId,
                    apm.ActorType,
                    PaymentMode = pm
                }
            ).ToListAsync();

            // Resolve authority: first actor that has ANY config wins
            foreach (var actor in hierarchy)
            {
                var actorModes = configs
                    .Where(x => x.ActorId == actor.ActorId)
                    .Select(x => x.PaymentMode)
                    .ToList();

                if (actorModes.Any())
                    return actorModes;
            }

            return new List<PaymentMode>();
        }

        public async Task<PaymentMode?> FindModeByCodeAndActorAsync(
            string code,
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId)
        {
            var dbContext = await GetDbContextAsync();

            var hierarchy = ResolveHierarchy(startType, terminalId, pdvId, operatorId)
                .ToList();

            if (!hierarchy.Any())
                return null;

            var actorIds = hierarchy.Select(x => x.ActorId).ToList();

            // Load ALL configs for the requested mode in ONE query
            var configs = await (
                from apm in dbContext.Set<ActorPaymentMode>()
                join pm in dbContext.Set<PaymentMode>()
                    on apm.PaymentModeId equals pm.Id
                where apm.IsEnabled
                      && pm.IsActive
                      && pm.Code == code
                      && actorIds.Contains(apm.ActorId)
                select new
                {
                    apm.ActorId,
                    PaymentMode = pm
                }
            ).ToListAsync();

            // Resolve authority
            foreach (var actor in hierarchy)
            {
                bool hasAnyConfig = await dbContext.Set<ActorPaymentMode>()
                    .AnyAsync(x => x.ActorId == actor.ActorId && x.IsEnabled);

                if (hasAnyConfig)
                {
                    return configs
                        .FirstOrDefault(x => x.ActorId == actor.ActorId)
                        ?.PaymentMode;
                }
            }

            return null;
        }

        public async Task<PaymentAuthRequirement?> FindExplicitAuthRequirementAsync(string code, Guid actorId)
        {
            var dbContext = await GetDbContextAsync();

            // Single-actor lookup. Null when no enabled row for the mode, or AuthRequirement unset.
            var requirement = await (
                from apm in dbContext.Set<ActorPaymentMode>()
                join pm in dbContext.Set<PaymentMode>()
                    on apm.PaymentModeId equals pm.Id
                where apm.IsEnabled
                      && pm.IsActive
                      && pm.Code == code
                      && apm.ActorId == actorId
                select apm.AuthRequirement
            ).FirstOrDefaultAsync();

            return requirement;
        }

        // ============================================================
        // PRIVATE HELPERS
        // ============================================================

        private static IEnumerable<ActorHierarchyItem> ResolveHierarchy(
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId)
        {
            if (startType == ActorType.Terminal && terminalId.HasValue)
                yield return new ActorHierarchyItem(ActorType.Terminal, terminalId.Value);

            if ((startType == ActorType.Terminal || startType == ActorType.PDV) && pdvId.HasValue)
                yield return new ActorHierarchyItem(ActorType.PDV, pdvId.Value);

            if (operatorId.HasValue)
                yield return new ActorHierarchyItem(ActorType.Operator, operatorId.Value);
        }

        private record ActorHierarchyItem(ActorType ActorType, Guid ActorId);
    }
}