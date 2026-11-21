using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Web.Pages.Payments
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? ReferenceFilter { get; set; }
        public string? ExternalRefFilter { get; set; }
        public string? PaymentStatusFilter { get; set; }
        public decimal? TotalAmountFilterMin { get; set; }

        public decimal? TotalAmountFilterMax { get; set; }
        public string? CurrencyFilter { get; set; }
        public string? PaymentMethodFilter { get; set; }
        public string? PaymentModeFilter { get; set; }
        public string? FailureReasonFilter { get; set; }
        public string? TransactionRefFilter { get; set; }
        public string? TerminalRefFilter { get; set; }
        public string? TerminalIdFilter { get; set; }
        public string? TransactionIdFilter { get; set; }
        public string? PaymentChannelFilter { get; set; }
        public string? OperatorCodeFilter { get; set; }

        protected IPaymentsAppService _paymentsAppService;

        public IndexModelBase(IPaymentsAppService paymentsAppService)
        {
            _paymentsAppService = paymentsAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}