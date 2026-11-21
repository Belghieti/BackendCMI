using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Bills
{
    public partial interface IBillsAppService : IApplicationService
    {

        Task<PagedResultDto<BillDto>> GetListAsync(GetBillsInput input);

        Task<BillDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<BillDto> CreateAsync(BillCreateDto input);

        Task<BillDto> UpdateAsync(Guid id, BillUpdateDto input);
    }
}