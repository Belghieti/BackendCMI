using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Forms
{
    public partial interface IFormsAppService : IApplicationService
    {

        Task<PagedResultDto<FormDto>> GetListAsync(GetFormsInput input);

        Task<FormDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<FormDto> CreateAsync(FormCreateDto input);

        Task<FormDto> UpdateAsync(Guid id, FormUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(FormExcelDownloadDto input);
        Task DeleteByIdsAsync(List<Guid> formIds);

        Task DeleteAllAsync(GetFormsInput input);
        Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}