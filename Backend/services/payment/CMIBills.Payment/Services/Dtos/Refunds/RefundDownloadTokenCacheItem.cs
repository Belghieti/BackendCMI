using System;

namespace CMIBills.Payment.Refunds;

public abstract class RefundDownloadTokenCacheItemBase
{
    public string Token { get; set; } = null!;
}