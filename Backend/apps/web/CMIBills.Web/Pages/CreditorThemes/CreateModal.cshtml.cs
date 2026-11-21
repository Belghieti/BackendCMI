using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.ThemeManagement.CreditorThemes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace CMIBills.Web.Pages.CreditorThemes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {
        [BindProperty]
        public CreditorThemeCreateViewModel CreditorTheme { get; set; }

        protected ICreditorThemeAppService _creditorThemeAppService;

        public CreateModalModelBase(ICreditorThemeAppService creditorThemeAppService)
        {
            _creditorThemeAppService = creditorThemeAppService;
            CreditorTheme = new();
        }

        public virtual async Task OnGetAsync()
        {
            CreditorTheme = new CreditorThemeCreateViewModel();
            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {
            await _creditorThemeAppService.CreateAsync(ObjectMapper.Map<CreditorThemeCreateViewModel, CreateCreditorThemeDto>(CreditorTheme));
            return NoContent();
        }
    }

    public class CreditorThemeCreateViewModel : CreateCreditorThemeDto
    {
    }

    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(ICreditorThemeAppService creditorThemeAppService) 
            : base(creditorThemeAppService)
        {
        }
    }
}
