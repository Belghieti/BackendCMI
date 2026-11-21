using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.UserActorAssignments;

namespace CMIBills.MerchantConfiguration.Web.Pages.UserActorAssignments
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public UserActorAssignmentCreateViewModel UserActorAssignment { get; set; }

        protected IUserActorAssignmentsAppService _userActorAssignmentsAppService;

        public CreateModalModelBase(IUserActorAssignmentsAppService userActorAssignmentsAppService)
        {
            _userActorAssignmentsAppService = userActorAssignmentsAppService;

            UserActorAssignment = new();
        }

        public virtual async Task OnGetAsync()
        {
            UserActorAssignment = new UserActorAssignmentCreateViewModel();

            await Task.CompletedTask;
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _userActorAssignmentsAppService.CreateAsync(ObjectMapper.Map<UserActorAssignmentCreateViewModel, UserActorAssignmentCreateDto>(UserActorAssignment));
            return NoContent();
        }
    }

    public class UserActorAssignmentCreateViewModel : UserActorAssignmentCreateDto
    {
    }
}