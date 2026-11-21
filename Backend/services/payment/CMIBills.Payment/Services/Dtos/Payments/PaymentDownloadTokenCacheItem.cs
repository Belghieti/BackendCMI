using System;

namespace CMIBills.Payment.Payments;

public abstract class PaymentDownloadTokenCacheItemBase
{
    public string Token { get; set; } = null!;
}