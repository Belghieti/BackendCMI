using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public partial interface IMenuLinesAppService : IApplicationService
    {

        Task<PagedResultDto<MenuLineDto>> GetListAsync(GetMenuLinesInput input);

        Task<MenuLineDto> GetAsync(int id);

        Task DeleteAsync(int id);

        Task<MenuLineDto> CreateAsync(MenuLineCreateDto input);

        Task<MenuLineDto> UpdateAsync(int id, MenuLineUpdateDto input);

        Task<IRemoteStreamContent> GetListAsExcelFileAsync(MenuLineExcelDownloadDto input);
        Task DeleteByIdsAsync(List<int> menulineIds);

        Task DeleteAllAsync(GetMenuLinesInput input);
        Task<CMIBills.MerchantConfiguration.Shared.DownloadTokenResultDto> GetDownloadTokenAsync();

    }
}