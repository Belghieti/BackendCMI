using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public partial interface IFormLinesAppService : IApplicationService
    {

        Task<PagedResultDto<FormLineDto>> GetListByFormIdAsync(GetFormLineListInput input);

        Task<PagedResultDto<FormLineDto>> GetListAsync(GetFormLinesInput input);

        Task<FormLineDto> GetAsync(int id);

        Task DeleteAsync(int id);

        Task<FormLineDto> CreateAsync(FormLineCreateDto input);

        Task<FormLineDto> UpdateAsync(int id, FormLineUpdateDto input);
    }
}