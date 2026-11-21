using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Web.Pages.Terminals;
using CMIBills.Web.Services.ExcelExport;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public class ImportModalModel : AbpPageModel
    {
        [BindProperty]
        public ImportTerminalDto ImportTerminal { get; set; }

        [BindProperty]
        public IFormFile ExcelFile { get; set; }

        public List<SelectListItem> Actor { get; set; }
        public List<SelectListItem> Pdv { get; set; }
        public List<SelectListItem> TerminalBrand { get; set; }
        public List<SelectListItem> TerminalModel { get; set; }
        public List<SelectListItem> TerminalOpSys { get; set; }
        public List<SelectListItem> TerminalType { get; set; }
        public List<SelectListItem> TerminalCapacity { get; set; }
        public List<SelectListItem> TerminalStatus { get; set; }

        private readonly ITerminalsAppService _terminalAppService;
        private readonly TerminalImportService _terminalImportService;

        public ImportModalModel(ITerminalsAppService terminalAppService, TerminalImportService terminalImportService)
        {
            _terminalAppService = terminalAppService;
            _terminalImportService = terminalImportService;
        }

        public async Task OnGetAsync()
        {
            ImportTerminal = new ImportTerminalDto();

            // Initialize empty lists for now
            Actor = new List<SelectListItem>();
            Pdv = new List<SelectListItem>();
            TerminalBrand = new List<SelectListItem>();
            TerminalModel = new List<SelectListItem>();
            TerminalOpSys = new List<SelectListItem>();
            TerminalType = new List<SelectListItem>();
            TerminalCapacity = new List<SelectListItem>();
            TerminalStatus = new List<SelectListItem>();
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
                
                var result = await _terminalImportService.ImportTerminalsFromExcelAsync(stream);
                Console.WriteLine("[ImportModal] Import completed - Success: " + result.SuccessCount + ", Errors: " + result.ErrorCount);
                
                var message = $"Import terminé: {result.SuccessCount} terminaux créés avec succès, {result.ErrorCount} erreurs.";
                var warnings = result.Warnings.Any() ? result.Warnings : null;
                
                var response = new { 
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

    public class ImportTerminalDto
    {
        [Required]
        public IFormFile ExcelFile { get; set; }
    }
}
