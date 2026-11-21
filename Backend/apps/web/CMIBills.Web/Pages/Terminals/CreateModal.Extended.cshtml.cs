using CMIBills.Creances.Bills;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.POSAuthentication.Shared;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.POSAuthentication.Web.Pages.Terminals
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(ITerminalsAppService terminalsAppService,
            IActorsAppService actorsAppService,
            IPointsOfServicesAppService pdvAppService,
            ITerminalBrandsAppService terminalBrandsAppService,
            ITerminalModelsAppService terminalModelsAppService,
            ITerminalOperatingSystemsAppService terminalOpeSysAppService,
            ITerminalStatusesAppService terminalStatusAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ITerminalCapacitiesAppService terminalCapacitiesAppService,
            IBillGroupsAppService billGroupsAppService,
            IBillsAppService billsAppService)
            : base(terminalsAppService, actorsAppService,
                  pdvAppService, terminalBrandsAppService, terminalModelsAppService, terminalOpeSysAppService, 
                  terminalStatusAppService,terminalTypesAppService, terminalCapacitiesAppService,
                  billGroupsAppService, billsAppService)
        {
        }
    }
}