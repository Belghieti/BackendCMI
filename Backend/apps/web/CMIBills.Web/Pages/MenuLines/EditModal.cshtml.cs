using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.MenuLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.MenuLines
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public MenuLineUpdateViewModel MenuLine { get; set; }

        protected IMenuLinesAppService _menuLinesAppService;

        public EditModalModelBase(IMenuLinesAppService menuLinesAppService)
        {
            _menuLinesAppService = menuLinesAppService;

            MenuLine = new();
        }

        public virtual async Task OnGetAsync()
        {
            var menuLine = await _menuLinesAppService.GetAsync(Id);
            MenuLine = ObjectMapper.Map<MenuLineDto, MenuLineUpdateViewModel>(menuLine);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _menuLinesAppService.UpdateAsync(Id, ObjectMapper.Map<MenuLineUpdateViewModel, MenuLineUpdateDto>(MenuLine));
            return NoContent();
        }
    }

    public class MenuLineUpdateViewModel : MenuLineUpdateDto
    {
    }
}