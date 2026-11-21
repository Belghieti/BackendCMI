using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public partial interface IAuthChallengeRepository : IRepository<AuthChallenge, Guid>
    {
        Task<List<AuthChallenge>> GetListAsync(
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
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? terminalId = null,
            string? challengeType = null,
            string? challengeData = null,
            string? responseData = null,
            string? status = null,
            DateTime? expiresAtMin = null,
            DateTime? expiresAtMax = null,
            CancellationToken cancellationToken = default);
    }
}