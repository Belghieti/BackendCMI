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
    public class EditModalModel : EditModalModelBase
    {
        public EditModalModel(IAuthChallengesAppService authChallengesAppService)
            : base(authChallengesAppService)
        {
        }
    }
}