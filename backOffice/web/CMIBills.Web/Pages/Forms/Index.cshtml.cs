using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.Forms
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? NameFilter { get; set; }
        public string? CodeFilter { get; set; }
        public string? TitleFilter { get; set; }
        public string? DescriptionFilter { get; set; }
        public string? BillIdFilter { get; set; }
        public FormType? FormTypeFilter { get; set; }
        public int? VersionFilterMin { get; set; }

        public int? VersionFilterMax { get; set; }
        [SelectItems(nameof(IsActiveBoolFilterItems))]
        public string IsActiveFilter { get; set; }

        public List<SelectListItem> IsActiveBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public Layout? LayoutFilter { get; set; }
        public string? SubmitButtonTextFilter { get; set; }
        public string? CancelButtonTextFilter { get; set; }
        [SelectItems(nameof(ShowProgressBarBoolFilterItems))]
        public string ShowProgressBarFilter { get; set; }

        public List<SelectListItem> ShowProgressBarBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public string? SubmissionLimitFilter { get; set; }

        protected IFormsAppService _formsAppService;

        public IndexModelBase(IFormsAppService formsAppService)
        {
            _formsAppService = formsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}