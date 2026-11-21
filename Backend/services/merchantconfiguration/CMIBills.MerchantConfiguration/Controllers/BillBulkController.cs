using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Dtos.BulkOperation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Auditing;
using Volo.Abp.Validation;

namespace CMIBills.MerchantConfiguration.Controllers
{
    [Route("api/merchantconfiguration/bills-bulk")]
    public class BillBulkController : AbpController
    {
        private readonly IBillsAppService _billsAppService;

        
        public BillBulkController (IBillsAppService billsAppService)
        {
            _billsAppService = billsAppService;
        }

        [HttpPost("")]
        [Authorize(MerchantConfigurationPermissions.Bills.Create)]
        public async Task<BulkOperationResult<BillDto>> CreateBulk(List<BillCreateWithBillerCodeDto> bills)
        {
            return await _billsAppService.CreateBillsInBulkAsync(bills);
        }

        

        [HttpPost("import-csv")]
        [Authorize(MerchantConfigurationPermissions.Bills.Create)]
        [DisableValidation]
        [DisableAuditing]
        public async Task<BulkOperationResult<BillDto>> ImportCsv(IFormFile file)
        {
            // Manual validation
            if (file == null || file.Length == 0)
            {
                throw new UserFriendlyException("Please upload a valid CSV file");
            }

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("Only CSV files are allowed");
            }

            using var stream = file.OpenReadStream();
            return await _billsAppService.ImportBillsFromCsvAsync(stream);
        }

        [HttpPost("import-excel")]
        [Authorize(MerchantConfigurationPermissions.Bills.Create)]
        public async Task<BulkOperationResult<BillDto>> ImportExcel(IFormFile file, string sheetName = null)
        {
            using var stream = file.OpenReadStream();
            return await _billsAppService.ImportBillsFromExcelAsync(stream, sheetName);
        }
    }
}
