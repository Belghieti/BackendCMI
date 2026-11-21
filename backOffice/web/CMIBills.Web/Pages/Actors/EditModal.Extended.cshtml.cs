using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService)
            : base(actorsAppService, actorTypesAppService)
        {
        }
    }
}