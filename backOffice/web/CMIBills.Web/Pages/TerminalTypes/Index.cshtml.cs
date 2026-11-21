using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? NameFilter { get; set; }
        public string? DescriptionFilter { get; set; }
        public string? CategoryFilter { get; set; }
        public string? SupportedOperationsFilter { get; set; }
        public string? SecurityFeaturesFilter { get; set; }
        public string? ConnectivityRequirementsFilter { get; set; }
        public string? PowerRequirementsFilter { get; set; }
        public string? EnvironmentalRequirementsFilter { get; set; }
        public string? ComplianceStandardsFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };

        protected ITerminalTypesAppService _terminalTypesAppService;

        public IndexModelBase(ITerminalTypesAppService terminalTypesAppService)
        {
            _terminalTypesAppService = terminalTypesAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}