using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.Web.Pages.CreditorThemes
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? CreditorIdFilter { get; set; }
        public string? CreditorNameFilter { get; set; }
        public string? CreditorShortNameFilter { get; set; }
        public string? LogoUrlFilter { get; set; }
        public string? VersionFilter { get; set; }
        public DateTime? CreationTimeFilterMin { get; set; }
        public DateTime? CreationTimeFilterMax { get; set; }
        
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };

        protected ICreditorThemeAppService _creditorThemeAppService;

        public IndexModelBase(ICreditorThemeAppService creditorThemeAppService)
        {
            _creditorThemeAppService = creditorThemeAppService;
        }

        public virtual async Task OnGetAsync()
        {
            await Task.CompletedTask;
        }
    }

    public class IndexModel : IndexModelBase
    {
        public IndexModel(ICreditorThemeAppService creditorThemeAppService) 
            : base(creditorThemeAppService)
        {
        }
    }
}
