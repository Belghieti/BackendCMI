using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Dtos.BulkOperation;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Bills
{
    public partial interface IBillsAppService
    {
        //Write your custom code here...

        Task<PagedResultDto<BillDto>> GetBillsByActorAsync(Guid entityId, string entityType, PagedAndSortedResultRequestDto input);
        Task<PagedResultDto<BillDto>> GetBillsByActorCoreAsync(Guid entityId, string entityType, PagedAndSortedResultRequestDto input);
        Task<PagedResultDto<BillDto>> GetBillsByOperatorAsync(Guid operatorId, PagedAndSortedResultRequestDto input);
        Task<List<ListeCreance>> GetFatouratiBillsAsync(GetBillsWithPaginationRequest request);
        Task<BillInfoDto> GetBillByCodeAsync(string code);
        Task<BulkOperationResult<BillDto>> CreateBillsInBulkAsync(List<BillCreateWithBillerCodeDto> bills);
        Task<BulkOperationResult<BillDto>> ImportBillsFromCsvAsync(Stream fileStream);
        Task<BulkOperationResult<BillDto>> ImportBillsFromExcelAsync(Stream fileStream, string sheetName = null);
    }
}