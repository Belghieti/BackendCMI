using CMIBills.Creances.Bills;
using CMIBills.Creances.Shared;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Billers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.Creances.Web.Pages.Bills
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public BillCreateViewModel Bill { get; set; }
        public List<SelectListItem> Billers { get; set; }

        protected IBillsAppService _billsAppService;
        protected IBillersAppService _billersAppService;

        public CreateModalModelBase(IBillsAppService billsAppService,
            IBillersAppService billersAppService)
        {
            _billsAppService = billsAppService;
            _billersAppService = billersAppService;

            Bill = new();
        }

        public virtual async Task OnGetAsync()
        {
            Bill = new BillCreateViewModel();
            Billers = BuildSelectList(
                (await _billersAppService.GetListAsync(new GetBillersInput())).Items,
                t => t.BankName,
                t => t.Id.ToString()
            );
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _billsAppService.CreateAsync(ObjectMapper.Map<BillCreateViewModel, BillCreateDto>(Bill));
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

    public class BillCreateViewModel : BillCreateDto
    {
    }
}