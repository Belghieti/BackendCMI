using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.FormLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.FormLines
{
    public abstract class CreateModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid FormId { get; set; }

        [BindProperty]
        public FormLineCreateViewModel FormLine { get; set; }

        protected IFormLinesAppService _formLinesAppService;

        public CreateModalModelBase(IFormLinesAppService formLinesAppService)
        {
            _formLinesAppService = formLinesAppService;

            FormLine = new();
        }

        public virtual async Task OnGetAsync()
        {
            FormLine = new FormLineCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            FormLine.FormId = FormId;
            await _formLinesAppService.CreateAsync(ObjectMapper.Map<FormLineCreateViewModel, FormLineCreateDto>(FormLine));
            return NoContent();
        }
    }

    public class FormLineCreateViewModel : FormLineCreateDto
    {
    }
}