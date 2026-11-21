using CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments;

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public partial interface IUserActorAssignmentsAppService
    {
        //Write your custom code here...

        Task<UserAccessCacheDto> GetAccessTreeAsync(Guid userId);

        Task<UserAccessCacheDto> GetAccessTreeAsync(GetUserAccessTreeInput input);

        Task InvalidateAccessTreeCacheAsync(Guid userId);
    }
}