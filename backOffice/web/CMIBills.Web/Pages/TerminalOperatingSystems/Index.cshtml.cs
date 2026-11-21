using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalOperatingSystems
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? NameFilter { get; set; }
        public string? VersionFilter { get; set; }
        public string? VendorFilter { get; set; }
        public DateTime? ReleaseDateFilterMin { get; set; }

        public DateTime? ReleaseDateFilterMax { get; set; }
        public DateTime? SupportEndDateFilterMin { get; set; }

        public DateTime? SupportEndDateFilterMax { get; set; }
        public string? ArchitectureFilter { get; set; }
        public int? MinimumRamFilterMin { get; set; }

        public int? MinimumRamFilterMax { get; set; }
        public int? MinimumStorageFilterMin { get; set; }

        public int? MinimumStorageFilterMax { get; set; }
        public string? SecurityLevelFilter { get; set; }
        public string? UpdateFrequencyFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? LicenseTypeFilter { get; set; }

        protected ITerminalOperatingSystemsAppService _terminalOperatingSystemsAppService;

        public IndexModelBase(ITerminalOperatingSystemsAppService terminalOperatingSystemsAppService)
        {
            _terminalOperatingSystemsAppService = terminalOperatingSystemsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}