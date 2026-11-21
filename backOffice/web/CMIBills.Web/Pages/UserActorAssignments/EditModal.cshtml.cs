using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using CMIBills.MerchantConfiguration.UserActorAssignments;

namespace CMIBills.MerchantConfiguration.Web.Pages.UserActorAssignments
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public UserActorAssignmentUpdateViewModel UserActorAssignment { get; set; }

        protected IUserActorAssignmentsAppService _userActorAssignmentsAppService;

        public EditModalModelBase(IUserActorAssignmentsAppService userActorAssignmentsAppService)
        {
            _userActorAssignmentsAppService = userActorAssignmentsAppService;

            UserActorAssignment = new();
        }

        public virtual async Task OnGetAsync()
        {
            var userActorAssignment = await _userActorAssignmentsAppService.GetAsync(Id);
            UserActorAssignment = ObjectMapper.Map<UserActorAssignmentDto, UserActorAssignmentUpdateViewModel>(userActorAssignment);

        }

        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _userActorAssignmentsAppService.UpdateAsync(Id, ObjectMapper.Map<UserActorAssignmentUpdateViewModel, UserActorAssignmentUpdateDto>(UserActorAssignment));
            return NoContent();
        }
    }

    public class UserActorAssignmentUpdateViewModel : UserActorAssignmentUpdateDto
    {
    }
}