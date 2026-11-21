namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class TpeCancelRequestDto
    {
        public string PaymentRef { get; set; }
        public string? CancellationReason { get; set; }

        /// <summary>
        /// E7/S7.4 — the terminal code echoed back from the <c>CancellationRequest</c> push
        /// (<see cref="HttpCommunications.Notifications.TpePushPayloadBase.TerminalCode"/>).
        ///
        /// <para>
        /// Optional, and never authoritative. On a multi-merchant box every merchant's messages arrive on
        /// the one host topic, so this says which of them the device is answering for. The server does not
        /// use it to find anything: it resolves the terminal from the payment row and compares, then
        /// re-checks that the row still stands on the box that authenticated. A null or empty value leaves
        /// the request exactly as it was before Epic 7 — which is what every existing client sends.
        /// </para>
        /// </summary>
        public string? TerminalCode { get; set; }
    }
}
