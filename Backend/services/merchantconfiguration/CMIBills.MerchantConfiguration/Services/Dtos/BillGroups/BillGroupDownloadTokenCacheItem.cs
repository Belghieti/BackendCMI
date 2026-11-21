using System;

namespace CMIBills.MerchantConfiguration.BillGroups;

public abstract class BillGroupDownloadTokenCacheItemBase
{
    public string Token { get; set; } = null!;
}