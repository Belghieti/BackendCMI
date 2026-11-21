using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.OperatorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IActorsAppService actorsAppService,
            IOperatorTypesAppService operatorTypesAppService)
            : base(actorsAppService, operatorTypesAppService)
        {
        }
    }
}