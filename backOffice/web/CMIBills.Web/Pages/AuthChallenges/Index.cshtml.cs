using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Volo.Abp.AspNetCore.Mvc.UI.Bootstrap.TagHelpers.Form;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Shared;

namespace CMIBills.POSAuthentication.Web.Pages.AuthChallenges
{
    public abstract class IndexModelBase : AbpPageModel
    {
        public string? TerminalIdFilter { get; set; }
        public string? ChallengeTypeFilter { get; set; }
        public string? ChallengeDataFilter { get; set; }
        public string? ResponseDataFilter { get; set; }
        public string? StatusFilter { get; set; }
        public DateTime? ExpiresAtFilterMin { get; set; }

        public DateTime? ExpiresAtFilterMax { get; set; }

        protected IAuthChallengesAppService _authChallengesAppService;

        public IndexModelBase(IAuthChallengesAppService authChallengesAppService)
        {
            _authChallengesAppService = authChallengesAppService;
        }

        public virtual async Task OnGetAsync()
        {

            await Task.CompletedTask;
        }
    }
}