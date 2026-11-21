using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Refunds
{
    public partial interface IRefundsAppService : IApplicationService
    {

        Task<PagedResultDto<RefundDto>> GetListAsync(GetRefundsInput input);

        Task<RefundDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<RefundDto> CreateAsync(RefundCreateDto input);

        Task<RefundDto> UpdateAsync(Guid id, RefundUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(RefundExcelDownloadDto input);
        Task DeleteByIdsAsync(List<Guid> refundIds);

        Task DeleteAllAsync(GetRefundsInput input);
        Task<CMIBills.Payment.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}