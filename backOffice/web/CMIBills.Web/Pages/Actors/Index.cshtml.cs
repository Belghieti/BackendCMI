using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public Dictionary<Guid, string> ActorTypeDictionary { get; set; } = new();
        public string? NameFilter { get; set; }
        public string? CodeFilter { get; set; }
        public string? DescriptionFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? ActorTypeIdFilter { get; set; }
        
        protected IActorsAppService _actorsAppService;
        protected IActorTypesAppService _actorTypesAppService;
        protected IExportToExcelAppService _exportToExcelAppService;

        public IndexModelBase(IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService,
            IExportToExcelAppService exportToExcelApp)
        {
            _actorsAppService = actorsAppService;
            _actorTypesAppService = actorTypesAppService;
            _exportToExcelAppService = exportToExcelApp;
        }

        public virtual async Task OnGetAsync()
        {
            
            var actorTypes = await _actorTypesAppService.GetListAsync(new GetActorTypesInput());
            ActorTypeDictionary = actorTypes.Items.ToDictionary(x => x.Id, x => x.Label);
        }

        public async Task<IActionResult> OnGetExportAsync()
        {
            var excelBytes = await _exportToExcelAppService.ExportToExcel();
            var fileName = $"Export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(excelBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
    }
}