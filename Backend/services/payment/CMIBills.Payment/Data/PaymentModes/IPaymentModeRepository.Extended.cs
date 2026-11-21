namespace CMIBills.Payment.PaymentModes
{
    public partial interface IPaymentModeRepository
    {
        Task<PaymentMode?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);
    }
}