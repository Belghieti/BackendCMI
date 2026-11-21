using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.Creances.Bills;
using CMIBills.Creances.Shared;

namespace CMIBills.Creances.Web.Pages.Bills
{
    public class IndexModel : IndexModelBase
    {
        public IndexModel(IBillsAppService billsAppService)
            : base(billsAppService)
        {
        }
    }
}