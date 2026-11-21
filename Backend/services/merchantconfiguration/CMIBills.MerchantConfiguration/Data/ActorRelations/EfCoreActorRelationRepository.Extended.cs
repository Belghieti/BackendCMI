using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public class EfCoreActorRelationRepository : EfCoreActorRelationRepositoryBase, IActorRelationRepository
    {
        public EfCoreActorRelationRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<bool> VerifyTerminalBelongsToAllPdvsAsync(
            string terminalCode,
            IReadOnlyList<string> pdvCodes,
            CancellationToken cancellationToken = default)
        {
            if (pdvCodes == null || pdvCodes.Count == 0)
                return false;
            pdvCodes = pdvCodes.Distinct().ToList();
            var dbContext = await GetDbContextAsync();

            var result = await (
                from terminal in dbContext.Set<Actor>()
                join terminalType in dbContext.Set<ActorType>()
                    on terminal.ActorTypeId equals terminalType.Id
                join relation in dbContext.Set<ActorRelation>()
                    on terminal.Id equals relation.FromActorId
                join relationType in dbContext.Set<ActorRelationType>()
                    on relation.RelationTypeId equals relationType.Id
                join pdv in dbContext.Set<Actor>()
                    on relation.ToActorId equals pdv.Id
                join pdvType in dbContext.Set<ActorType>()
                    on pdv.ActorTypeId equals pdvType.Id
                where terminal.Code == terminalCode
                    && terminal.IsActive
                    && terminalType.Code == ActorTypeCodes.TERMINAL
                    && pdv.IsActive
                    && pdvType.Code == ActorTypeCodes.PDV
                    && pdvCodes.Contains(pdv.Code)
                    && relationType.Code == ActorRelationTypeCodes.TERMINAL_PDV
                select pdv.Code
            ).Distinct().CountAsync(cancellationToken);

            return result == pdvCodes.Count;
        }

        public async Task<bool> VerifyTerminalBelongsToPdvAsync(
            string terminalCode,
            string pdvCode,
            CancellationToken cancellationToken = default)
        {
            var dbContext = await GetDbContextAsync();

            return await (
                from terminal in dbContext.Set<Actor>()
                join terminalType in dbContext.Set<ActorType>()
                    on terminal.ActorTypeId equals terminalType.Id
                join relation in dbContext.Set<ActorRelation>()
                    on terminal.Id equals relation.FromActorId
                join relationType in dbContext.Set<ActorRelationType>()
                    on relation.RelationTypeId equals relationType.Id
                join pdv in dbContext.Set<Actor>()
                    on relation.ToActorId equals pdv.Id
                join pdvType in dbContext.Set<ActorType>()
                    on pdv.ActorTypeId equals pdvType.Id
                where terminal.Code == terminalCode
                    && terminal.IsActive
                    && terminalType.Code == ActorTypeCodes.TERMINAL
                    && pdv.Code == pdvCode
                    && pdv.IsActive
                    && pdvType.Code == ActorTypeCodes.PDV
                    && relationType.Code == ActorRelationTypeCodes.TERMINAL_PDV
                select 1
            ).AnyAsync(cancellationToken);
        }

        // W3 list-scoping ④ overloads. Reuse the generated ApplyFilter (from the base), then push the actor-scope
        // narrowing down as a SQL IN over BOTH endpoints: (FromActorId ∈ actorScope) OR (ToActorId ∈ actorScope).
        // Paging/sorting still happen in the database. A null actorScope leaves the query unscoped (WhereIf skips
        // it), so callers can pass a nullable scope uniformly.
        public virtual async Task<List<ActorRelation>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, fromActorId, toActorId, relationTypeId, isActive, validFromMin, validFromMax, validUntilMin, validUntilMax);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.FromActorId) || actorScope!.Contains(e.ToActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? ActorRelationConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? fromActorId = null,
            Guid? toActorId = null,
            Guid? relationTypeId = null,
            bool? isActive = null,
            DateTime? validFromMin = null,
            DateTime? validFromMax = null,
            DateTime? validUntilMin = null,
            DateTime? validUntilMax = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, fromActorId, toActorId, relationTypeId, isActive, validFromMin, validFromMax, validUntilMin, validUntilMax);
            query = query.WhereIf(actorScope != null, e => actorScope!.Contains(e.FromActorId) || actorScope!.Contains(e.ToActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }
    }
}