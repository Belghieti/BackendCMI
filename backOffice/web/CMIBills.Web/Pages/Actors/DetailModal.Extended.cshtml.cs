using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Actors;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public class DetailModalModel : DetailModalModelBase
    {
        public DetailModalModel(IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService)
            : base(actorsAppService, actorTypesAppService)
        {
        }
    }
}