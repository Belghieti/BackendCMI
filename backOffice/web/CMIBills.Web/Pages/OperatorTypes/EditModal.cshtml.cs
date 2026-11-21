using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.OperatorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.OperatorTypes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public OperatorTypeUpdateViewModel OperatorType { get; set; }

        protected IOperatorTypesAppService _operatorTypesAppService;

        public EditModalModelBase(IOperatorTypesAppService operatorTypesAppService)
        {
            _operatorTypesAppService = operatorTypesAppService;

            OperatorType = new();
        }

        public virtual async Task OnGetAsync()
        {
            var operatorType = await _operatorTypesAppService.GetAsync(Id);
            OperatorType = ObjectMapper.Map<OperatorTypeDto, OperatorTypeUpdateViewModel>(operatorType);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _operatorTypesAppService.UpdateAsync(Id, ObjectMapper.Map<OperatorTypeUpdateViewModel, OperatorTypeUpdateDto>(OperatorType));
            return NoContent();
        }
    }

    public class OperatorTypeUpdateViewModel : OperatorTypeUpdateDto
    {
    }
}