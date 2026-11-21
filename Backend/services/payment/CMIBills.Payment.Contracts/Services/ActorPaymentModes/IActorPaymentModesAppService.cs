using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.ActorPaymentModes
{
    public partial interface IActorPaymentModesAppService : IApplicationService
    {

        Task<PagedResultDto<ActorPaymentModeDto>> GetListAsync(GetActorPaymentModesInput input);

        Task<ActorPaymentModeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorPaymentModeDto> CreateAsync(ActorPaymentModeCreateDto input);

        Task<ActorPaymentModeDto> UpdateAsync(Guid id, ActorPaymentModeUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(ActorPaymentModeExcelDownloadDto input);
        Task DeleteByIdsAsync(List<Guid> actorpaymentmodeIds);

        Task DeleteAllAsync(GetActorPaymentModesInput input);
        Task<CMIBills.Payment.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}