using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Creances.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Creances.Bills;
using CMIBills.MerchantConfiguration.Billers;

namespace CMIBills.Creances.Web.Pages.Bills
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IBillsAppService billsAppService,
            IBillersAppService billersAppService)
            : base(billsAppService, billersAppService)
        {
        }
    }
}