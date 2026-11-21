using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.OperatorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(IOperatorsAppService operatorsAppService,
            IOperatorTypesAppService operatorTypesAppService,
            IActorsAppService actorsAppService
            )
            : base(operatorsAppService, operatorTypesAppService, actorsAppService)
        {
        }
    }
}