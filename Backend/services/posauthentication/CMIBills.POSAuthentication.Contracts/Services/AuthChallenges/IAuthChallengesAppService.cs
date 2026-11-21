using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public partial interface IAuthChallengesAppService : IApplicationService
    {

        Task<PagedResultDto<AuthChallengeDto>> GetListAsync(GetAuthChallengesInput input);

        Task<AuthChallengeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<AuthChallengeDto> CreateAsync(AuthChallengeCreateDto input);

        Task<AuthChallengeDto> UpdateAsync(Guid id, AuthChallengeUpdateDto input);
    }
}