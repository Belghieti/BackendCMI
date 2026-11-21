using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Payment.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Payment.Payments;

namespace CMIBills.Payment.Web.Pages.Payments
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IPaymentsAppService paymentsAppService)
            : base(paymentsAppService)
        {
        }
    }
}