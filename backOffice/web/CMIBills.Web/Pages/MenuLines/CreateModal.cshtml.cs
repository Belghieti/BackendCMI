using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.MenuLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.MenuLines
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public MenuLineCreateViewModel MenuLine { get; set; }

        protected IMenuLinesAppService _menuLinesAppService;

        public CreateModalModelBase(IMenuLinesAppService menuLinesAppService)
        {
            _menuLinesAppService = menuLinesAppService;

            MenuLine = new();
        }

        public virtual async Task OnGetAsync()
        {
            MenuLine = new MenuLineCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _menuLinesAppService.CreateAsync(ObjectMapper.Map<MenuLineCreateViewModel, MenuLineCreateDto>(MenuLine));
            return NoContent();
        }
    }

    public class MenuLineCreateViewModel : MenuLineCreateDto
    {
    }
}