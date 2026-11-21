using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.ActorRelationTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelationTypes
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IActorRelationTypesAppService actorRelationTypesAppService)
            : base(actorRelationTypesAppService)
        {
        }
    }
}