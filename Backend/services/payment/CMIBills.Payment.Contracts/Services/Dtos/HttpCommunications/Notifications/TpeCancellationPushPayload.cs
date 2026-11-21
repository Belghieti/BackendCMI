namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    public class TpeCancellationPushPayload : TpePushPayloadBase
    {
        public string PayloadType => "CancellationRequest";
        public string PaymentReference { get; set; }
        public string PaymentStatus { get; set; }
        public string CancellationType { get; set; }
        public string Message { get; set; }
    }
}
