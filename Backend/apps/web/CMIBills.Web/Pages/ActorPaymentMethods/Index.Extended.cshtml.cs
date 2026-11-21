using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.Shared;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorPaymentMethods
{
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IActorPaymentMethodsAppService actorPaymentMethodsAppService)
            : base(actorPaymentMethodsAppService)
        {
        }
    }
}