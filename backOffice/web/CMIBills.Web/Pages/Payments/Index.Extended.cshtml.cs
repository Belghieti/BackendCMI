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
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IPaymentsAppService paymentsAppService)
            : base(paymentsAppService)
        {
        }
    }
}