using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.Payment.PaymentModes;

namespace CMIBills.Payment.Web.Pages.PaymentModes
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IPaymentModesAppService paymentModesAppService)
            : base(paymentModesAppService)
        {
        }
    }
}