using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.POSAuthentication.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.TerminalCapacities;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(ITerminalsAppService terminalsAppService,
            IActorsAppService actorsAppService,
            IPointsOfServicesAppService pdvAppService,
            ITerminalBrandsAppService terminalBrandsAppService,
            ITerminalModelsAppService terminalModelsAppService,
            ITerminalOperatingSystemsAppService terminalOpeSysAppService,
            ITerminalStatusesAppService terminalStatusAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ITerminalCapacitiesAppService terminalCapacitiesAppService)
            : base(terminalsAppService, actorsAppService, pdvAppService, terminalBrandsAppService, 
                   terminalModelsAppService, terminalOpeSysAppService, terminalStatusAppService, 
                   terminalTypesAppService, terminalCapacitiesAppService)
        {
        }
    }
}