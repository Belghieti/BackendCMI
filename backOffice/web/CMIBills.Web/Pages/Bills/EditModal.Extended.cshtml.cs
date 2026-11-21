using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.Creances.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.Creances.Bills;

namespace CMIBills.Creances.Web.Pages.Bills
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IBillsAppService billsAppService)
            : base(billsAppService)
        {
        }
    }
}