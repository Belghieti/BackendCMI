using System;

namespace CMIBills.MerchantConfiguration.MenuLines;

public abstract class MenuLineDownloadTokenCacheItemBase
{
    public string Token { get; set; } = null!;
}