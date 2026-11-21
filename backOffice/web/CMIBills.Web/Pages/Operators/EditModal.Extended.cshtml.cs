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
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.Actors;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IOperatorsAppService operatorsAppService, 
            IOperatorTypesAppService operatorTypesAppService,
            IActorsAppService actorsAppService)
            : base(operatorsAppService, operatorTypesAppService, actorsAppService)
        {
        }
    }
}