using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalModels
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }
        public List<SelectListItem> terminalBrand { get; set; }
        [BindProperty]
        public TerminalModelUpdateViewModel TerminalModel { get; set; }

        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;

        public EditModalModelBase(ITerminalModelsAppService terminalModelsAppService,
            ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalModelsAppService = terminalModelsAppService;
            _terminalBrandsAppService = terminalBrandsAppService;

            TerminalModel = new();
            terminalBrand = new();
        }

        public virtual async Task OnGetAsync()
        {
            var terminalModel = await _terminalModelsAppService.GetAsync(Id);
            TerminalModel = ObjectMapper.Map<TerminalModelDto, TerminalModelUpdateViewModel>(terminalModel);
            // Remplir la liste déroulante TerminalBrands
            var TB = await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput());
            terminalBrand = TB.Items
                .Select(t => new SelectListItem(t.Name, t.Id.ToString(), t.Id == terminalModel.TerminalBrandId))
                .ToList();

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _terminalModelsAppService.UpdateAsync(Id, ObjectMapper.Map<TerminalModelUpdateViewModel, TerminalModelUpdateDto>(TerminalModel));
            return NoContent();
        }
    }

    public class TerminalModelUpdateViewModel : TerminalModelUpdateDto
    {
    }
}