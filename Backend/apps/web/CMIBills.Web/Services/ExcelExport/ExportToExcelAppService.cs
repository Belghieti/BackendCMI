using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using static CMIBills.MerchantConfiguration.Web.Services.ExcelExport.ExcelFileGenerator;

namespace CMIBills.MerchantConfiguration.Web.Services.ExcelExport
{
    public class ExportToExcelAppService : ApplicationService, IExportToExcelAppService
    {
        public Task<byte[]> ExportToExcel() => Task.FromResult(GenerateExcelFile());
    }
}