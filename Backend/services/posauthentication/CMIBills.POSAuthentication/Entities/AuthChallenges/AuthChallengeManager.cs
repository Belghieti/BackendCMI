using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public abstract class AuthChallengeManagerBase : DomainService
    {
        protected IAuthChallengeRepository _authChallengeRepository;

        public AuthChallengeManagerBase(IAuthChallengeRepository authChallengeRepository)
        {
            _authChallengeRepository = authChallengeRepository;
        }

        public virtual async Task<AuthChallenge> CreateAsync(
        Guid terminalId, string challengeType, string challengeData, string responseData, string status, DateTime expiresAt)
        {
            Check.NotNullOrWhiteSpace(challengeType, nameof(challengeType));
            Check.Length(challengeType, nameof(challengeType), AuthChallengeConsts.ChallengeTypeMaxLength);
            Check.NotNullOrWhiteSpace(challengeData, nameof(challengeData));
            Check.NotNullOrWhiteSpace(responseData, nameof(responseData));
            Check.NotNullOrWhiteSpace(status, nameof(status));
            Check.Length(status, nameof(status), AuthChallengeConsts.StatusMaxLength);
            Check.NotNull(expiresAt, nameof(expiresAt));

            var authChallenge = new AuthChallenge(
             GuidGenerator.Create(),
             terminalId, challengeType, challengeData, responseData, status, expiresAt
             );

            return await _authChallengeRepository.InsertAsync(authChallenge);
        }

        public virtual async Task<AuthChallenge> UpdateAsync(
            Guid id,
            Guid terminalId, string challengeType, string challengeData, string responseData, string status, DateTime expiresAt, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(challengeType, nameof(challengeType));
            Check.Length(challengeType, nameof(challengeType), AuthChallengeConsts.ChallengeTypeMaxLength);
            Check.NotNullOrWhiteSpace(challengeData, nameof(challengeData));
            Check.NotNullOrWhiteSpace(responseData, nameof(responseData));
            Check.NotNullOrWhiteSpace(status, nameof(status));
            Check.Length(status, nameof(status), AuthChallengeConsts.StatusMaxLength);
            Check.NotNull(expiresAt, nameof(expiresAt));

            var authChallenge = await _authChallengeRepository.GetAsync(id);

            authChallenge.TerminalId = terminalId;
            authChallenge.ChallengeType = challengeType;
            authChallenge.ChallengeData = challengeData;
            authChallenge.ResponseData = responseData;
            authChallenge.Status = status;
            authChallenge.ExpiresAt = expiresAt;

            authChallenge.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _authChallengeRepository.UpdateAsync(authChallenge);
        }

    }
}