using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PdvTypes;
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

namespace CMIBills.MerchantConfiguration.Web.Pages.TerminalModels
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public TerminalModelCreateViewModel TerminalModel { get; set; }
        public List<SelectListItem> terminalBrand { get; set; }

        protected ITerminalModelsAppService _terminalModelsAppService;
        protected ITerminalBrandsAppService _terminalBrandsAppService;

        public CreateModalModelBase(ITerminalModelsAppService terminalModelsAppService,
            ITerminalBrandsAppService terminalBrandsAppService)
        {
            _terminalModelsAppService = terminalModelsAppService;
            _terminalBrandsAppService = terminalBrandsAppService;

            TerminalModel = new();
            terminalBrand = new();
        }

        public virtual async Task OnGetAsync()
        {
            TerminalModel = new TerminalModelCreateViewModel();

            terminalBrand = BuildSelectList(
               (await _terminalBrandsAppService.GetListAsync(new GetTerminalBrandsInput())).Items,
               t => t.Name,
               t => t.Id.ToString()
           );
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _terminalModelsAppService.CreateAsync(ObjectMapper.Map<TerminalModelCreateViewModel, TerminalModelCreateDto>(TerminalModel));
            return NoContent();
        }
        protected List<SelectListItem> BuildSelectList<T>(IEnumerable<T> items, Func<T, string> textSelector, Func<T, string> valueSelector)
        {
            var list = new List<SelectListItem>
            {
                new SelectListItem { Text = "Choisir...", Value = "", Selected = true }
            };
            list.AddRange(items.Select(item => new SelectListItem
            {
                Text = textSelector(item),
                Value = valueSelector(item)
            }));
            return list;
        }
    }

    public class TerminalModelCreateViewModel : TerminalModelCreateDto
    {
    }
}