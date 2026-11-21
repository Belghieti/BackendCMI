using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Payments
{
    public partial interface IPaymentsAppService : IApplicationService
    {

        Task<PagedResultDto<PaymentDto>> GetListAsync(GetPaymentsInput input);

        Task<PaymentDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<PaymentDto> CreateAsync(PaymentCreateDto input);

        Task<PaymentDto> UpdateAsync(Guid id, PaymentUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(PaymentExcelDownloadDto input);
        Task DeleteByIdsAsync(List<Guid> paymentIds);

        Task DeleteAllAsync(GetPaymentsInput input);
        Task<CMIBills.Payment.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}