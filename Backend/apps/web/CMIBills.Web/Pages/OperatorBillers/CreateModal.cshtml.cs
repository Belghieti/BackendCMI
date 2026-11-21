using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.OperatorBillers;

namespace CMIBills.MerchantConfiguration.Web.Pages.OperatorBillers
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public OperatorBillerCreateViewModel OperatorBiller { get; set; }

        protected IOperatorBillersAppService _operatorBillersAppService;

        public CreateModalModelBase(IOperatorBillersAppService operatorBillersAppService)
        {
            _operatorBillersAppService = operatorBillersAppService;

            OperatorBiller = new();
        }

        public virtual async Task OnGetAsync()
        {
            OperatorBiller = new OperatorBillerCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _operatorBillersAppService.CreateAsync(ObjectMapper.Map<OperatorBillerCreateViewModel, OperatorBillerCreateDto>(OperatorBiller));
            return NoContent();
        }
    }

    public class OperatorBillerCreateViewModel : OperatorBillerCreateDto
    {
    }
}