using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.TerminalBrands;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalBrands
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalBrandCreateViewModel TerminalBrand { get; set; }

        protected ITerminalBrandsAppService _terminalBrandsAppService;

        public CreateModalModelBase(ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalBrandsAppService = terminalBrandsAppService;

            TerminalBrand = new();
        }

        public virtual async Task OnGetAsync()
        {
            TerminalBrand = new TerminalBrandCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _terminalBrandsAppService.CreateAsync(ObjectMapper.Map<TerminalBrandCreateViewModel, TerminalBrandCreateDto>(TerminalBrand));
            return NoContent();
        }
    }

    public class TerminalBrandCreateViewModel : TerminalBrandCreateDto
    {
    }
}