using ClosedXML.Excel;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.Web.Services.ExcelExport;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public class ImportModalModel : AbpPageModel
    {
        [BindProperty]
        public ImportPointsOfServiceDto ImportPointsOfService { get; set; }

        [BindProperty]
        public IFormFile ExcelFile { get; set; }

        private readonly IPointsOfServicesAppService _pointsOfServicesAppService;
        private readonly PointOfServicesImportService _pointOfServicesImportService;

        public ImportModalModel(IPointsOfServicesAppService pointsOfServicesAppService,
                PointOfServicesImportService pointOfServicesImportService)
        {
            _pointsOfServicesAppService = pointsOfServicesAppService;
            _pointOfServicesImportService = pointOfServicesImportService;
        }

        public void OnGet()
        {
            ImportPointsOfService = new ImportPointsOfServiceDto();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            Console.WriteLine("[ImportModal] OnPostAsync called");
            Console.WriteLine("[ImportModal] ExcelFile is null: " + (ExcelFile == null));
            Console.WriteLine("[ImportModal] ExcelFile length: " + (ExcelFile?.Length ?? 0));
            Console.WriteLine("[ImportModal] ExcelFile name: " + ExcelFile?.FileName);

            if (ExcelFile == null || ExcelFile.Length == 0)
            {
                Console.WriteLine("[ImportModal] No file provided");
                return new JsonResult(new { success = false, message = "Veuillez sélectionner un fichier." });
            }

            if (!ExcelFile.FileName.EndsWith(".xlsx") && !ExcelFile.FileName.EndsWith(".xls") && !ExcelFile.FileName.EndsWith(".csv"))
            {
                Console.WriteLine("[ImportModal] Invalid file format: " + ExcelFile.FileName);
                return new JsonResult(new { success = false, message = "Format de fichier invalide. Seuls les fichiers .xlsx, .xls et .csv sont acceptés." });
            }

            try
            {
                Console.WriteLine("[ImportModal] Starting import process...");
                using var stream = ExcelFile.OpenReadStream();
                Console.WriteLine("[ImportModal] Stream opened, length: " + stream.Length);

                var result = await _pointOfServicesImportService.ImportPointOfServicesFromExcelAsync(stream);
                Console.WriteLine("[ImportModal] Import completed - Success: " + result.SuccessCount + ", Errors: " + result.ErrorCount);

                var message = $"Import terminé: {result.SuccessCount} Pdvs créés avec succès, {result.ErrorCount} erreurs.";
                var warnings = result.Warnings.Any() ? result.Warnings : null;

                var response = new
                {
                    success = result.ErrorCount == 0,
                    message = message,
                    warnings = warnings,
                    successCount = result.SuccessCount,
                    errorCount = result.ErrorCount
                };

                Console.WriteLine("[ImportModal] Returning response: " + System.Text.Json.JsonSerializer.Serialize(response));
                return new JsonResult(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ImportModal] Exception occurred: " + ex.Message);
                Console.WriteLine("[ImportModal] Stack trace: " + ex.StackTrace);
                return new JsonResult(new { success = false, message = $"Erreur lors de l'import: {ex.Message}" });
            }
        }
        
    }

    public class ImportPointsOfServiceDto
    {
        [Required]
        public IFormFile ExcelFile { get; set; }
    }
}


