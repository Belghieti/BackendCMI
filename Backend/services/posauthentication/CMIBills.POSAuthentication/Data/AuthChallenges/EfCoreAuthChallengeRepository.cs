using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.POSAuthentication.Data;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public abstract class EfCoreAuthChallengeRepositoryBase : EfCoreRepository<POSAuthenticationDbContext, AuthChallenge, Guid>
    {
        public EfCoreAuthChallengeRepositoryBase(IDbContextProvider<POSAuthenticationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<AuthChallenge>> GetListAsync(
            string? filterText = null,
            Guid? terminalId = null,
            string? challengeType = null,
            string? challengeData = null,
            string? responseData = null,
            string? status = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, terminalId, challengeType, challengeData, responseData, status, expiresAtMin, expiresAtMax);
            query = query.OrderBy(CMIBills.POSAuthentication.Security.SortingSanitizer.Sanitize(sorting, AuthChallengeConsts.GetDefaultSorting(false))); // F-22
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? terminalId = null,
            string? challengeType = null,
            string? challengeData = null,
            string? responseData = null,
            string? status = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, terminalId, challengeType, challengeData, responseData, status, expiresAtMin, expiresAtMax);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<AuthChallenge> ApplyFilter(
            IQueryable<AuthChallenge> query,
            string? filterText = null,
            Guid? terminalId = null,
            string? challengeType = null,
            string? challengeData = null,
            string? responseData = null,
            string? status = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.ChallengeType!.Contains(filterText!) || e.ChallengeData!.Contains(filterText!) || e.ResponseData!.Contains(filterText!) || e.Status!.Contains(filterText!))
                    .WhereIf(terminalId.HasValue, e => e.TerminalId == terminalId)
                    .WhereIf(!string.IsNullOrWhiteSpace(challengeType), e => e.ChallengeType.Contains(challengeType))
                    .WhereIf(!string.IsNullOrWhiteSpace(challengeData), e => e.ChallengeData.Contains(challengeData))
                    .WhereIf(!string.IsNullOrWhiteSpace(responseData), e => e.ResponseData.Contains(responseData))
                    .WhereIf(!string.IsNullOrWhiteSpace(status), e => e.Status.Contains(status))
                    .WhereIf(expiresAtMin.HasValue, e => e.ExpiresAt >= expiresAtMin!.Value)
                    .WhereIf(expiresAtMax.HasValue, e => e.ExpiresAt <= expiresAtMax!.Value);
        }
    }
}