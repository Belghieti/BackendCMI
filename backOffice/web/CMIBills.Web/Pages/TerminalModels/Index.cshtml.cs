using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalModels
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public Dictionary<Guid, string> TerminalBrandDictionary { get; set; } = new();
        public string? TerminalBrandIdFilter { get; set; }
        public string? ModelNameFilter { get; set; }
        public string? ModelNumberFilter { get; set; }
        public DateTime? ReleaseDateFilterMin { get; set; }

        public DateTime? ReleaseDateFilterMax { get; set; }
        public DateTime? EndOfLifeDateFilterMin { get; set; }

        public DateTime? EndOfLifeDateFilterMax { get; set; }
        public string? DimensionsFilter { get; set; }
        public double? WeightFilterMin { get; set; }

        public double? WeightFilterMax { get; set; }
        public string? DisplaySizeFilter { get; set; }
        public string? DisplayTypeFilter { get; set; }
        public string? KeypadTypeFilter { get; set; }
        public string? ConnectivityOptionsFilter { get; set; }
        public double? PowerConsumptionFilterMin { get; set; }

        public double? PowerConsumptionFilterMax { get; set; }
        public string? OperatingTemperatureFilter { get; set; }
        public string? StorageTemperatureFilter { get; set; }
        public string? HumidityFilter { get; set; }
        public string? CertificationsFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };

        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;

        public IndexModelBase(ITerminalModelsAppService terminalModelsAppService,
            ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalModelsAppService = terminalModelsAppService;
            _terminalBrandsAppService = terminalBrandsAppService;
        }

        public virtual async Task OnGetAsync()
        {
            var query = await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput());
            TerminalBrandDictionary = query.Items.ToDictionary(x => x.Id, x => x.Name);
        }
    }
}