using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.AuthChallenges;

namespace CMIBills.POSAuthentication.AuthChallenges
{

    //[Authorize(POSAuthenticationPermissions.AuthChallenges.Default)]
    public abstract class AuthChallengesAppServiceBase : ApplicationService
    {

        protected IAuthChallengeRepository _authChallengeRepository;
        protected AuthChallengeManager _authChallengeManager;

        public AuthChallengesAppServiceBase(IAuthChallengeRepository authChallengeRepository, AuthChallengeManager authChallengeManager)
        {

            _authChallengeRepository = authChallengeRepository;
            _authChallengeManager = authChallengeManager;

        }

        public virtual async Task<PagedResultDto<AuthChallengeDto>> GetListAsync(GetAuthChallengesInput input)
        {
            var totalCount = await _authChallengeRepository.GetCountAsync(input.FilterText, input.TerminalId, input.ChallengeType, input.ChallengeData, input.ResponseData, input.Status, input.ExpiresAtMin, input.ExpiresAtMax);
            var items = await _authChallengeRepository.GetListAsync(input.FilterText, input.TerminalId, input.ChallengeType, input.ChallengeData, input.ResponseData, input.Status, input.ExpiresAtMin, input.ExpiresAtMax, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<AuthChallengeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<AuthChallenge>, List<AuthChallengeDto>>(items)
            };
        }

        public virtual async Task<AuthChallengeDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<AuthChallenge, AuthChallengeDto>(await _authChallengeRepository.GetAsync(id));
        }

        //[Authorize(POSAuthenticationPermissions.AuthChallenges.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _authChallengeRepository.DeleteAsync(id);
        }

        //[Authorize(POSAuthenticationPermissions.AuthChallenges.Create)]
        public virtual async Task<AuthChallengeDto> CreateAsync(AuthChallengeCreateDto input)
        {

            var authChallenge = await _authChallengeManager.CreateAsync(
            input.TerminalId, input.ChallengeType, input.ChallengeData, input.ResponseData, input.Status, input.ExpiresAt
            );

            return ObjectMapper.Map<AuthChallenge, AuthChallengeDto>(authChallenge);
        }

        //[Authorize(POSAuthenticationPermissions.AuthChallenges.Edit)]
        public virtual async Task<AuthChallengeDto> UpdateAsync(Guid id, AuthChallengeUpdateDto input)
        {

            var authChallenge = await _authChallengeManager.UpdateAsync(
            id,
            input.TerminalId, input.ChallengeType, input.ChallengeData, input.ResponseData, input.Status, input.ExpiresAt, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<AuthChallenge, AuthChallengeDto>(authChallenge);
        }
    }
}