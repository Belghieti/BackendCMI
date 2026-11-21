using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Actors;

namespace CMIBills.MerchantConfiguration.Web.Pages.Billers
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IBillersAppService billersAppService,
            IActorsAppService actorsAppService)
            : base(billersAppService, actorsAppService)
        {
        }
    }
}