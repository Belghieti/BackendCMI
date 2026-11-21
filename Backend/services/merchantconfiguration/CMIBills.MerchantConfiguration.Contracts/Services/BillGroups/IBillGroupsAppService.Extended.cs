using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Services.Dtos.BillGroups;
using Volo.Abp.Application.Dtos;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public partial interface IBillGroupsAppService
    {
        //Write your custom code here...

        Task<CreateBillGroupResponse> CreateBillGroupAsync(CreateBillGroupInput input);
        Task<CreateBillGroupResponse> CreateBillGroupSimpleAsync(CreateBillGroupSimpleInput request);
        Task<PagedResultDto<BillDto>> GetBillsByGroupCodeAsync(string groupCode, PagedAndSortedResultRequestDto input);

        // The un-gated core behind GetBillsByGroupCodeAsync. On the interface because the caller —
        // BillsAppService, resolving a terminal's catalogue — injects IBillGroupsAppService, and a call
        // through the interface proxy is exactly the call the [Authorize] on the wrapper must not see.
        Task<PagedResultDto<BillDto>> GetBillsByGroupCodeCoreAsync(string groupCode, PagedAndSortedResultRequestDto input);



    }
}