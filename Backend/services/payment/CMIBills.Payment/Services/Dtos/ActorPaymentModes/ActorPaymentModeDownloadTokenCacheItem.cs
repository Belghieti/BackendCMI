using System;

namespace CMIBills.Payment.ActorPaymentModes;

public abstract class ActorPaymentModeDownloadTokenCacheItemBase
{
    public string Token { get; set; } = null!;
}