using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.POSAuthentication.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.POSAuthentication.AuthChallenges;

namespace CMIBills.POSAuthentication.Web.Pages.AuthChallenges
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public AuthChallengeUpdateViewModel AuthChallenge { get; set; }

        protected IAuthChallengesAppService _authChallengesAppService;

        public EditModalModelBase(IAuthChallengesAppService authChallengesAppService)
        {
            _authChallengesAppService = authChallengesAppService;

            AuthChallenge = new();
        }

        public virtual async Task OnGetAsync()
        {
            var authChallenge = await _authChallengesAppService.GetAsync(Id);
            AuthChallenge = ObjectMapper.Map<AuthChallengeDto, AuthChallengeUpdateViewModel>(authChallenge);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _authChallengesAppService.UpdateAsync(Id, ObjectMapper.Map<AuthChallengeUpdateViewModel, AuthChallengeUpdateDto>(AuthChallenge));
            return NoContent();
        }
    }

    public class AuthChallengeUpdateViewModel : AuthChallengeUpdateDto
    {
    }
}