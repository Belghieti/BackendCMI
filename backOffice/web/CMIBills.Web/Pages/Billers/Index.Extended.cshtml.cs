using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Actors;

namespace CMIBills.MerchantConfiguration.Web.Pages.Billers
{
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IBillersAppService billersAppService,
            IActorsAppService actorsAppService)
            : base(billersAppService, actorsAppService)
        {
        }
    }
}