using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.TerminalBrands;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalBrands
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public TerminalBrandUpdateViewModel TerminalBrand { get; set; }

        protected ITerminalBrandsAppService _terminalBrandsAppService;

        public EditModalModelBase(ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalBrandsAppService = terminalBrandsAppService;

            TerminalBrand = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalBrand = await _terminalBrandsAppService.GetAsync(Id);
            TerminalBrand = ObjectMapper.Map<TerminalBrandDto, TerminalBrandUpdateViewModel>(terminalBrand);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _terminalBrandsAppService.UpdateAsync(Id, ObjectMapper.Map<TerminalBrandUpdateViewModel, TerminalBrandUpdateDto>(TerminalBrand));
            return NoContent();
        }
    }

    public class TerminalBrandUpdateViewModel : TerminalBrandUpdateDto
    {
    }
}