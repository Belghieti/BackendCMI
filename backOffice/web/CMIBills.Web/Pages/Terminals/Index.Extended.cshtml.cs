using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Shared;
using CMIBills.MerchantConfiguration.Web.Services.ExcelExport;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.PdvTypes;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public class IndexModalModel : IndexModalModelBase
    {
        public IndexModalModel(ITerminalsAppService terminalsAppService,
            IExportToExcelAppService exportToExcelAppService,
            IActorsAppService actorsAppService,
            ITerminalBrandsAppService terminalBrandsAppService,
            ITerminalModelsAppService terminalModelsAppService,
            ITerminalOperatingSystemsAppService terminalOperatingSystemsAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ITerminalCapacitiesAppService terminalCapacitiesAppService,
            ITerminalStatusesAppService terminalStatusesAppService,
            IPointsOfServicesAppService pointsOfServicesAppService,
            IPdvTypesAppService pdvTypesAppService)
            : base(terminalsAppService, exportToExcelAppService, actorsAppService, terminalBrandsAppService, terminalModelsAppService, terminalOperatingSystemsAppService, terminalTypesAppService, terminalCapacitiesAppService, terminalStatusesAppService, pointsOfServicesAppService, pdvTypesAppService)
        {
        }
    }
}