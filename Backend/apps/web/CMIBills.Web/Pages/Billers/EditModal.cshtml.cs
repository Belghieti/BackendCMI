using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;

namespace CMIBills.MerchantConfiguration.Web.Pages.Billers
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public BillerUpdateViewModel Biller { get; set; }
        public List<SelectListItem> Actors { get; set; } = new();
        protected IBillersAppService _billersAppService;
        protected IActorsAppService _actorsAppService;

        public EditModalModelBase(IBillersAppService billersAppService,
            IActorsAppService actorsAppService)
        {
            _billersAppService = billersAppService;
            _actorsAppService = actorsAppService;

            Biller = new();
            Actors = new();
        }

        public virtual async Task OnGetAsync()
        {
            var biller = await _billersAppService.GetAsync(Id);
            Biller = ObjectMapper.Map<BillerDto, BillerUpdateViewModel>(biller);

            var actor = await _actorsAppService.GetListAsync(new GetActorsInput());
            Actors = actor.Items
                .Select(t => new SelectListItem(t.Name, t.Id.ToString(), t.Id == Biller.ActorId))
                .ToList();

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _billersAppService.UpdateAsync(Id, ObjectMapper.Map<BillerUpdateViewModel, BillerUpdateDto>(Biller));
            return NoContent();
        }
    }

    public class BillerUpdateViewModel : BillerUpdateDto
    {
    }
}