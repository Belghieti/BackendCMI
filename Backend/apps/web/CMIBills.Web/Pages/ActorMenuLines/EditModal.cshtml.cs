using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.ActorMenuLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorMenuLines
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public ActorMenuLineUpdateViewModel ActorMenuLine { get; set; }

        protected IActorMenuLinesAppService _actorMenuLinesAppService;

        public EditModalModelBase(IActorMenuLinesAppService actorMenuLinesAppService)
        {
            _actorMenuLinesAppService = actorMenuLinesAppService;

            ActorMenuLine = new();
        }

        public virtual async Task OnGetAsync()
        {
            var actorMenuLine = await _actorMenuLinesAppService.GetAsync(Id);
            ActorMenuLine = ObjectMapper.Map<ActorMenuLineDto, ActorMenuLineUpdateViewModel>(actorMenuLine);
        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {
            await _actorMenuLinesAppService.UpdateAsync(Id,
                ObjectMapper.Map<ActorMenuLineUpdateViewModel, ActorMenuLineUpdateDto>(ActorMenuLine));
            return NoContent();
        }
    }

    public class ActorMenuLineUpdateViewModel : ActorMenuLineUpdateDto
    {
    }
}
