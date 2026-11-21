using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.Forms;

namespace CMIBills.MerchantConfiguration.Web.Pages.Forms
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public FormCreateViewModel Form { get; set; }

        protected IFormsAppService _formsAppService;

        public CreateModalModelBase(IFormsAppService formsAppService)
        {
            _formsAppService = formsAppService;

            Form = new();
        }

        public virtual async Task OnGetAsync()
        {
            Form = new FormCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _formsAppService.CreateAsync(ObjectMapper.Map<FormCreateViewModel, FormCreateDto>(Form));
            return NoContent();
        }
    }

    public class FormCreateViewModel : FormCreateDto
    {
    }
}