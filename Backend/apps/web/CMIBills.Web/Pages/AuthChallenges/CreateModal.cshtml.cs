using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.POSAuthentication.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.POSAuthentication.AuthChallenges;

namespace CMIBills.POSAuthentication.Web.Pages.AuthChallenges
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public AuthChallengeCreateViewModel AuthChallenge { get; set; }

        protected IAuthChallengesAppService _authChallengesAppService;

        public CreateModalModelBase(IAuthChallengesAppService authChallengesAppService)
        {
            _authChallengesAppService = authChallengesAppService;

            AuthChallenge = new();
        }

        public virtual async Task OnGetAsync()
        {
            AuthChallenge = new AuthChallengeCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _authChallengesAppService.CreateAsync(ObjectMapper.Map<AuthChallengeCreateViewModel, AuthChallengeCreateDto>(AuthChallenge));
            return NoContent();
        }
    }

    public class AuthChallengeCreateViewModel : AuthChallengeCreateDto
    {
    }
}