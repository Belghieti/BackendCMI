using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.ActorMenuLines;

namespace CMIBills.MerchantConfiguration.Web.Pages.ActorMenuLines
{
    public abstract class CreateModalModelBase : AbpPageModel
    {
        [BindProperty]
        public ActorMenuLineCreateViewModel ActorMenuLine { get; set; }

        protected IActorMenuLinesAppService _actorMenuLinesAppService;

        public CreateModalModelBase(IActorMenuLinesAppService actorMenuLinesAppService)
        {
            _actorMenuLinesAppService = actorMenuLinesAppService;

            ActorMenuLine = new();
        }

        public virtual async Task OnGetAsync()
        {
            ActorMenuLine = new ActorMenuLineCreateViewModel();
            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {
            await _actorMenuLinesAppService.CreateAsync(
                ObjectMapper.Map<ActorMenuLineCreateViewModel, ActorMenuLineCreateDto>(ActorMenuLine));
            return NoContent();
        }
    }

    public class ActorMenuLineCreateViewModel : ActorMenuLineCreateDto
    {
    }
}
