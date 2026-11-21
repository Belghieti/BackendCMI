using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.PdvTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.PdvTypes
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public PdvTypeUpdateViewModel PdvType { get; set; }

        protected IPdvTypesAppService _pdvTypesAppService;

        public EditModalModelBase(IPdvTypesAppService pdvTypesAppService)
        {
            _pdvTypesAppService = pdvTypesAppService;

            PdvType = new();
        }

        public virtual async Task OnGetAsync()
        {
            var pdvType = await _pdvTypesAppService.GetAsync(Id);
            PdvType = ObjectMapper.Map<PdvTypeDto, PdvTypeUpdateViewModel>(pdvType);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _pdvTypesAppService.UpdateAsync(Id, ObjectMapper.Map<PdvTypeUpdateViewModel, PdvTypeUpdateDto>(PdvType));
            return NoContent();
        }
    }

    public class PdvTypeUpdateViewModel : PdvTypeUpdateDto
    {
    }
}