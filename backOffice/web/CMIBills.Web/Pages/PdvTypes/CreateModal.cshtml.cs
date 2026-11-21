using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.PdvTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.PdvTypes
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public PdvTypeCreateViewModel PdvType { get; set; }

        protected IPdvTypesAppService _pdvTypesAppService;

        public CreateModalModelBase(IPdvTypesAppService pdvTypesAppService)
        {
            _pdvTypesAppService = pdvTypesAppService;

            PdvType = new();
        }

        public virtual async Task OnGetAsync()
        {
            PdvType = new PdvTypeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _pdvTypesAppService.CreateAsync(ObjectMapper.Map<PdvTypeCreateViewModel, PdvTypeCreateDto>(PdvType));
            return NoContent();
        }
    }

    public class PdvTypeCreateViewModel : PdvTypeCreateDto
    {
    }
}