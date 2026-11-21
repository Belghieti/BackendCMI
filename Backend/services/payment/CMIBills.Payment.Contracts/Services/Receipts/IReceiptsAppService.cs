using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.Receipts
{
    public partial interface IReceiptsAppService : IApplicationService
    {

        Task<PagedResultDto<ReceiptDto>> GetListAsync(GetReceiptsInput input);

        Task<ReceiptDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ReceiptDto> CreateAsync(ReceiptCreateDto input);

        Task<ReceiptDto> UpdateAsync(Guid id, ReceiptUpdateDto input);
    }
}