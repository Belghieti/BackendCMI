namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class BackofficeCancelRequestDto
    {
        public string PaymentRef { get; set; }
        public string? CancellationReason { get; set; }
    }
}
