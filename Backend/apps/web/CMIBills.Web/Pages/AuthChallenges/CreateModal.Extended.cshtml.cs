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
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IAuthChallengesAppService authChallengesAppService)
            : base(authChallengesAppService)
        {
        }
    }
}