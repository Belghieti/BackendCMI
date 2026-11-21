using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.OperatorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.OperatorTypes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public OperatorTypeCreateViewModel OperatorType { get; set; }

        protected IOperatorTypesAppService _operatorTypesAppService;

        public CreateModalModelBase(IOperatorTypesAppService operatorTypesAppService)
        {
            _operatorTypesAppService = operatorTypesAppService;

            OperatorType = new();
        }

        public virtual async Task OnGetAsync()
        {
            OperatorType = new OperatorTypeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _operatorTypesAppService.CreateAsync(ObjectMapper.Map<OperatorTypeCreateViewModel, OperatorTypeCreateDto>(OperatorType));
            return NoContent();
        }
    }

    public class OperatorTypeCreateViewModel : OperatorTypeCreateDto
    {
    }
}