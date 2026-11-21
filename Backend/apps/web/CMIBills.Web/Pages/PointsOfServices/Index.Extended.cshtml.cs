using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IPointsOfServicesAppService pointsOfServicesAppService,
            IActorsAppService actorsAppService,
            IPdvTypesAppService pdvTypesAppService,
            IExportToExcelAppService exportToExcelAppService)
            : base(pointsOfServicesAppService, actorsAppService, pdvTypesAppService, exportToExcelAppService)
        {
        }
    }
}