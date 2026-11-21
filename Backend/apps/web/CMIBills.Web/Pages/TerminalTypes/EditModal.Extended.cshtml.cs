using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.TerminalTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalTypes
{
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(ITerminalTypesAppService terminalTypesAppService)
            : base(terminalTypesAppService)
        {
        }
    }
}