using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;

namespace CMIBills.MerchantConfiguration.Web.Pages.Actors
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public ActorCreateViewModel Actor { get; set; }
        public List<SelectListItem> ActorType { get; set; }

        protected IActorsAppService _actorsAppService;
        protected IActorTypesAppService _actorTypesAppService;

        public CreateModalModelBase(IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService)
        {
            _actorsAppService = actorsAppService;
            _actorTypesAppService = actorTypesAppService;

            Actor = new();
        }

        public virtual async Task OnGetAsync()
        {
            Actor = new ActorCreateViewModel();
            ActorType = BuildSelectList(
                (await _actorTypesAppService.GetListAsync(new GetActorTypesInput())).Items,
                t => t.Label,
                t => t.Id.ToString()
            );

        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _actorsAppService.CreateAsync(ObjectMapper.Map<ActorCreateViewModel, ActorCreateDto>(Actor));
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

    public class ActorCreateViewModel : ActorCreateDto
    {
    }
}