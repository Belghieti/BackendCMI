using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.ActorRelations;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorRelations
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IActorRelationsAppService actorRelationsAppService)
            : base(actorRelationsAppService)
        {
        }
    }
}