using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.Forms;

namespace CMIBills.MerchantConfiguration.Web.Pages.Forms
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public FormUpdateViewModel Form { get; set; }

        protected IFormsAppService _formsAppService;

        public EditModalModelBase(IFormsAppService formsAppService)
        {
            _formsAppService = formsAppService;

            Form = new();
        }

        public virtual async Task OnGetAsync()
        {
            var form = await _formsAppService.GetAsync(Id);
            Form = ObjectMapper.Map<FormDto, FormUpdateViewModel>(form);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _formsAppService.UpdateAsync(Id, ObjectMapper.Map<FormUpdateViewModel, FormUpdateDto>(Form));
            return NoContent();
        }
    }

    public class FormUpdateViewModel : FormUpdateDto
    {
    }
}