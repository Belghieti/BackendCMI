using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.FormLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.FormLines
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public FormLineUpdateViewModel FormLine { get; set; }

        protected IFormLinesAppService _formLinesAppService;

        public EditModalModelBase(IFormLinesAppService formLinesAppService)
        {
            _formLinesAppService = formLinesAppService;

            FormLine = new();
        }

        public virtual async Task OnGetAsync()
        {
            var formLine = await _formLinesAppService.GetAsync(Id);
            FormLine = ObjectMapper.Map<FormLineDto, FormLineUpdateViewModel>(formLine);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _formLinesAppService.UpdateAsync(Id, ObjectMapper.Map<FormLineUpdateViewModel, FormLineUpdateDto>(FormLine));
            return NoContent();
        }
    }

    public class FormLineUpdateViewModel : FormLineUpdateDto
    {
    }
}