using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.PaymentModes;

namespace CMIBills.Payment.Web.Pages.PaymentModes
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IPaymentModesAppService paymentModesAppService)
            : base(paymentModesAppService)
        {
        }
    }
}