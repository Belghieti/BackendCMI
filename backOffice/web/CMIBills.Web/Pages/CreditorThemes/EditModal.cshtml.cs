using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.ThemeManagement.CreditorThemes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace CMIBills.Web.Pages.CreditorThemes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public string Id { get; set; } = string.Empty;

        [BindProperty]
        public CreditorThemeUpdateViewModel CreditorTheme { get; set; }

        protected ICreditorThemeAppService _creditorThemeAppService;

        public EditModalModelBase(ICreditorThemeAppService creditorThemeAppService)
        {
            _creditorThemeAppService = creditorThemeAppService;
            CreditorTheme = new();
        }

        public virtual async Task OnGetAsync()
        {
            var creditorTheme = await _creditorThemeAppService.GetAsync(Id);
            CreditorTheme = ObjectMapper.Map<CreditorThemeDto, CreditorThemeUpdateViewModel>(creditorTheme);
            CreditorTheme.CreditorId = Id;
        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {
            await _creditorThemeAppService.UpdateAsync(Id, ObjectMapper.Map<CreditorThemeUpdateViewModel, UpdateCreditorThemeDto>(CreditorTheme));
            return NoContent();
        }
    }

    public class CreditorThemeUpdateViewModel : UpdateCreditorThemeDto
    {
    }

    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(ICreditorThemeAppService creditorThemeAppService) 
            : base(creditorThemeAppService)
        {
        }
    }
}
