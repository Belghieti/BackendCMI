using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Actors;

namespace CMIBills.MerchantConfiguration.Web.Pages.Billers
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public BillerCreateViewModel Biller { get; set; }
        public List<SelectListItem> Actor { get; set; }

        protected IBillersAppService _billersAppService;
        protected IActorsAppService _actorsAppService;

        public CreateModalModelBase(IBillersAppService billersAppService,
            IActorsAppService actorsAppService)
        {
            _billersAppService = billersAppService;
            _actorsAppService = actorsAppService;

            Biller = new();
            Actor = new();
        }

        public virtual async Task OnGetAsync()
        {
            Biller = new BillerCreateViewModel();
            // Appel au proxy pour récupérer la liste des Actors
            var actorsResult = await _actorsAppService.GetListAsync(new GetActorsInput());

            Actor = new List<SelectListItem>
            {
                new SelectListItem { Text = "Choisir...", Value = "", Selected = true } // Valeur par défaut
            };

            Actor.AddRange(actorsResult.Items.Select(t => new SelectListItem
            {
                Text = t.Name,
                Value = t.Id.ToString()
            }));

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _billersAppService.CreateAsync(ObjectMapper.Map<BillerCreateViewModel, BillerCreateDto>(Biller));
            return NoContent();
        }
    }

    public class BillerCreateViewModel : BillerCreateDto
    {
    }
}