using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Web.Services.ExcelExport
{
    public interface IExportToExcelAppService : IApplicationService
    {
        Task<byte[]> ExportToExcel();
    }
}
