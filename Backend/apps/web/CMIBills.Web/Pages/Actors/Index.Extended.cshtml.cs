using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService,
            IExportToExcelAppService exportToExcelAppService)
            : base(actorsAppService, actorTypesAppService, exportToExcelAppService)
        {
        }
    }
}