using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(
            IOperatorsAppService operatorsAppService,
            IOperatorTypesAppService operatorTypesAppService,
            IActorsAppService actorsAppService)
            : base(operatorsAppService, operatorTypesAppService, actorsAppService)
        {
        }
    }
}