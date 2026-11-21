using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalBrands
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? NameFilter { get; set; }
        public string? ManufacturerFilter { get; set; }
        public string? CountryFilter { get; set; }
        public string? WebsiteFilter { get; set; }
        public string? SupportEmailFilter { get; set; }
        public string? SupportPhoneFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? CertificationLevelFilter { get; set; }
        public int? WarrantyPeriodFilterMin { get; set; }

        public int? WarrantyPeriodFilterMax { get; set; }

        protected ITerminalBrandsAppService _terminalBrandsAppService;

        public IndexModelBase(ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalBrandsAppService = terminalBrandsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}