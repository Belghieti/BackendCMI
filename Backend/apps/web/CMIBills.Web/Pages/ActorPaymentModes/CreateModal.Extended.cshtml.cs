using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.ActorPaymentModes;

namespace CMIBills.Payment.Web.Pages.ActorPaymentModes
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IActorPaymentModesAppService actorPaymentModesAppService)
            : base(actorPaymentModesAppService)
        {
        }
    }
}