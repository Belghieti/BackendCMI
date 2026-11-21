using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.MenuLines
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? NameFilter { get; set; }
        public string? CodeFilter { get; set; }
        public string? DisplayNameFilter { get; set; }
        public string? IconFilter { get; set; }
        public int? OrderFilterMin { get; set; }

        public int? OrderFilterMax { get; set; }
        public string? RouteFilter { get; set; }
        public string? PermissionNameFilter { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        [SelectItems(nameof(IsGroupBoolFilterItems))]
        public string IsGroupFilter { get; set; }

        public List<SelectListItem> IsGroupBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public int? ParentIdFilterMin { get; set; }

        public int? ParentIdFilterMax { get; set; }

        protected IMenuLinesAppService _menuLinesAppService;

        public IndexModelBase(IMenuLinesAppService menuLinesAppService)
        {
            _menuLinesAppService = menuLinesAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}