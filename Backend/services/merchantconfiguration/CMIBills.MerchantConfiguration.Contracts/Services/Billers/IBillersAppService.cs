using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Billers
{
    public partial interface IBillersAppService : IApplicationService
    {

        Task<PagedResultDto<BillerDto>> GetListAsync(GetBillersInput input);

        Task<BillerDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<BillerDto> CreateAsync(BillerCreateDto input);

        Task<BillerDto> UpdateAsync(Guid id, BillerUpdateDto input);
    }
}