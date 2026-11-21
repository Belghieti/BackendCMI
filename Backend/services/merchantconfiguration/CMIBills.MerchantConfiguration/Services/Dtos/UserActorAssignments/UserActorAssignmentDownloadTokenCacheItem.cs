using System;

namespace CMIBills.MerchantConfiguration.UserActorAssignments;

public abstract class UserActorAssignmentDownloadTokenCacheItemBase
{
    public string Token { get; set; } = null!;
}