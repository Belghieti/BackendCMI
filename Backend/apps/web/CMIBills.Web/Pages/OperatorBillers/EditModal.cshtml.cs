using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.OperatorBillers;

namespace CMIBills.MerchantConfiguration.Web.Pages.OperatorBillers
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public OperatorBillerUpdateViewModel OperatorBiller { get; set; }

        protected IOperatorBillersAppService _operatorBillersAppService;

        public EditModalModelBase(IOperatorBillersAppService operatorBillersAppService)
        {
            _operatorBillersAppService = operatorBillersAppService;

            OperatorBiller = new();
        }

        public virtual async Task OnGetAsync()
        {
            var operatorBiller = await _operatorBillersAppService.GetAsync(Id);
            OperatorBiller = ObjectMapper.Map<OperatorBillerDto, OperatorBillerUpdateViewModel>(operatorBiller);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _operatorBillersAppService.UpdateAsync(Id, ObjectMapper.Map<OperatorBillerUpdateViewModel, OperatorBillerUpdateDto>(OperatorBiller));
            return NoContent();
        }
    }

    public class OperatorBillerUpdateViewModel : OperatorBillerUpdateDto
    {
    }
}