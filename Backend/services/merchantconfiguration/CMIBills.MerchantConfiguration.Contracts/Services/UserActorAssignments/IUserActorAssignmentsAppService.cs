using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public partial interface IUserActorAssignmentsAppService : IApplicationService
    {

        Task<PagedResultDto<UserActorAssignmentDto>> GetListAsync(GetUserActorAssignmentsInput input);

        Task<UserActorAssignmentDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<UserActorAssignmentDto> CreateAsync(UserActorAssignmentCreateDto input);

        Task<UserActorAssignmentDto> UpdateAsync(Guid id, UserActorAssignmentUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(UserActorAssignmentExcelDownloadDto input);
        Task DeleteByIdsAsync(List<Guid> useractorassignmentIds);

        Task DeleteAllAsync(GetUserActorAssignmentsInput input);
        Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}