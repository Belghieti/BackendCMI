using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Web.Pages.Receipts
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? TransactionIdFilter { get; set; }
        public string? ReceiptNumberFilter { get; set; }
        public string? TemplateFilter { get; set; }
        public string? DataFilter { get; set; }
        public string? FormatFilter { get; set; }
        public DateTime? PrintedAtFilterMin { get; set; }

        public DateTime? PrintedAtFilterMax { get; set; }
        public DateTime? ReprintedAtFilterMin { get; set; }

        public DateTime? ReprintedAtFilterMax { get; set; }
        [SelectItems(nameof(IsPrintedBoolFilterItems))]
        public string IsPrintedFilter { get; set; }

        public List<SelectListItem> IsPrintedBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        public int? ReprintCountFilterMin { get; set; }

        public int? ReprintCountFilterMax { get; set; }
        public string? QrCodeFilter { get; set; }
        public string? DigitalCopyFilter { get; set; }
        [SelectItems(nameof(EmailSentBoolFilterItems))]
        public string EmailSentFilter { get; set; }

        public List<SelectListItem> EmailSentBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };
        [SelectItems(nameof(SmsSentBoolFilterItems))]
        public string SmsSentFilter { get; set; }

        public List<SelectListItem> SmsSentBoolFilterItems { get; set; } =
            new List<SelectListItem>
            {
                new SelectListItem("", ""),
                new SelectListItem("Yes", "true"),
                new SelectListItem("No", "false"),
            };

        protected IReceiptsAppService _receiptsAppService;

        public IndexModelBase(IReceiptsAppService receiptsAppService)
        {
            _receiptsAppService = receiptsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}