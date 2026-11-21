using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.ActorPaymentModes;

namespace CMIBills.Payment.Web.Pages.ActorPaymentModes
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IActorPaymentModesAppService actorPaymentModesAppService)
            : base(actorPaymentModesAppService)
        {
        }
    }
}