using CMIBills.Payment.Data;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public class EfCoreActorPaymentMethodRepository : EfCoreActorPaymentMethodRepositoryBase, IActorPaymentMethodRepository
    {
        public EfCoreActorPaymentMethodRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        // W4 actor-scoping overloads (MANAGEMENT). Reuse the generated ApplyFilter, then push the actor-scope
        // narrowing down as a SQL IN (ActorId ∈ actorScope) so paging/sorting still happen in the database.
        // A null actorScope leaves the query unscoped. These do NOT touch the RESOLUTION methods below.
        public virtual async Task<List<ActorPaymentMethod>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedPaymentFlows = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, paymentMethodId, isEnabled, configuration, feesOverrideMin, feesOverrideMax, limitsOverride, supportedPaymentFlows);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorPaymentMethodConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedPaymentFlows = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, paymentMethodId, isEnabled, configuration, feesOverrideMin, feesOverrideMax, limitsOverride, supportedPaymentFlows);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }


        public async Task<List<PaymentMethod>> GetEnabledMethodsByActorIdAsync(Guid actorId)
        {
            var dbContext = await GetDbContextAsync();

            var actorPaymentMethods = dbContext.Set<ActorPaymentMethod>();
            var paymentMethods = dbContext.Set<PaymentMethod>();

            var query = from apm in actorPaymentMethods
                        join pm in paymentMethods on apm.PaymentMethodId equals pm.Id
                        where apm.ActorId == actorId && apm.IsEnabled && pm.IsActive
                        select pm;

            return await query.ToListAsync();
        }

        public async Task<List<PaymentMethod>> GetEnabledMethodsByActorIdAndFlowTypeAsync(Guid actorId, PaymentFlowType flowType)
        {
            var dbContext = await GetDbContextAsync();
            var actorPaymentMethods = dbContext.Set<ActorPaymentMethod>();
            var paymentMethods = dbContext.Set<PaymentMethod>();

            var query = from apm in actorPaymentMethods
                        join pm in paymentMethods on apm.PaymentMethodId equals pm.Id
                        where apm.ActorId == actorId
                            && apm.IsEnabled
                            && pm.IsActive
                            && apm.SupportedPaymentFlows.HasValue
                            && (apm.SupportedPaymentFlows.Value & flowType) != 0
                        select pm;

            return await query.ToListAsync();
        }



        // ============================================================
        // GET LIST (Authority-based)
        // ============================================================

        public async Task<List<PaymentMethod>> GetEnabledMethodsByActorHierarchyAsync(
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId,
            PaymentFlowType flowType)
        {
            var dbContext = await GetDbContextAsync();

            var hierarchy = ResolveHierarchy(startType, terminalId, pdvId, operatorId)
                .ToList();

            if (!hierarchy.Any())
                return new List<PaymentMethod>();

            var actorIds = hierarchy.Select(x => x).ToList();

            // Load ALL enabled methods in ONE query
            var configs = await (
                from apm in dbContext.Set<ActorPaymentMethod>()
                join pm in dbContext.Set<PaymentMethod>()
                    on apm.PaymentMethodId equals pm.Id
                where apm.IsEnabled
                      && pm.IsActive
                      && actorIds.Contains(apm.ActorId)
                      && apm.SupportedPaymentFlows.HasValue
                      && (apm.SupportedPaymentFlows.Value & flowType) != 0
                select new
                {
                    apm.ActorId,
                    PaymentMethod = pm
                }
            ).ToListAsync();

            // Authority resolution
            foreach (var actorId in hierarchy)
            {
                var methods = configs
                    .Where(x => x.ActorId == actorId)
                    .Select(x => x.PaymentMethod)
                    .ToList();

                if (methods.Any())
                    return methods;
            }

            return new List<PaymentMethod>();
        }

        // ============================================================
        // GET SINGLE METHOD (Authority-based)
        // ============================================================

        public async Task<PaymentMethod?> FindMethodByCodeAndActorHierarchyAsync(
            string code,
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId,
            PaymentFlowType flowType)
        {
            var dbContext = await GetDbContextAsync();

            var hierarchy = ResolveHierarchy(startType, terminalId, pdvId, operatorId)
                .ToList();

            if (!hierarchy.Any())
                return null;

            var actorIds = hierarchy.ToList();

            // Load matching configs in ONE query
            var configs = await (
                from apm in dbContext.Set<ActorPaymentMethod>()
                join pm in dbContext.Set<PaymentMethod>()
                    on apm.PaymentMethodId equals pm.Id
                where apm.IsEnabled
                      && pm.IsActive
                      && pm.Code == code
                      && actorIds.Contains(apm.ActorId)
                      && apm.SupportedPaymentFlows.HasValue
                      && (apm.SupportedPaymentFlows.Value & flowType) != 0
                select new
                {
                    apm.ActorId,
                    PaymentMethod = pm
                }
            ).ToListAsync();

            // Authority resolution
            foreach (var actorId in hierarchy)
            {
                bool hasAnyConfig = await dbContext.Set<ActorPaymentMethod>()
                    .AnyAsync(x => x.ActorId == actorId && x.IsEnabled);

                if (hasAnyConfig)
                {
                    return configs
                        .FirstOrDefault(x => x.ActorId == actorId)
                        ?.PaymentMethod;
                }
            }

            return null;
        }

        // ============================================================
        // PRIVATE HELPERS
        // ============================================================

        private static IEnumerable<Guid> ResolveHierarchy(
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId)
        {
            if (startType == ActorType.Terminal && terminalId.HasValue)
                yield return terminalId.Value;

            if ((startType == ActorType.Terminal || startType == ActorType.PDV) && pdvId.HasValue)
                yield return pdvId.Value;

            if (operatorId.HasValue)
                yield return operatorId.Value;
        }
    }
}