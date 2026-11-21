using CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.UserActorAssignments
{
    public interface IUserAccessTreeCacheService
    {
        Task<UserAccessCacheDto> GetAsync(Guid userId, bool includeInactive);
        Task InvalidateAsync(Guid userId);
    }
}
