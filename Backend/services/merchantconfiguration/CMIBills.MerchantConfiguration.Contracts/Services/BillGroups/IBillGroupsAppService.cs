using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public partial interface IBillGroupsAppService : IApplicationService
    {

        Task<PagedResultDto<BillGroupDto>> GetListAsync(GetBillGroupsInput input);

        Task<BillGroupDto> GetAsync(int id);

        Task DeleteAsync(int id);

        Task<BillGroupDto> CreateAsync(BillGroupCreateDto input);

        Task<BillGroupDto> UpdateAsync(int id, BillGroupUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(BillGroupExcelDownloadDto input);
        Task DeleteByIdsAsync(List<int> billgroupIds);

        Task DeleteAllAsync(GetBillGroupsInput input);
        Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}