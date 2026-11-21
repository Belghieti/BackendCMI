namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications
{
    /// <summary>
    /// E7/S7.1 (ADR-002 + ADR-003) — what every push to a TPE says about WHO it is for.
    ///
    /// <para>
    /// A TPE holds exactly one ntfy WebSocket, so a multi-merchant box gets exactly one topic: the
    /// HOST's Actor topic (ADR-002). The topic therefore no longer implies the merchant the way it did
    /// when every terminal was its own box — a message arriving on the box's socket could be for any of
    /// the merchants standing on it. The discriminator moves into the payload, and this base class is it.
    /// </para>
    ///
    /// <para>
    /// <b>Exactly two fields, and no merchant code.</b> <c>(TerminalCode, PdvCode)</c> already identifies
    /// the hosted terminal uniquely, and it is exactly the pair app2app hands the device — the key the
    /// TPE already thinks in. The merchant is derivable from that pair and is already present in the
    /// device's configuration under the same terminal code, so an explicit operator/merchant code would
    /// be redundant on the way out. On the way back it would be worse than redundant: MethodSelection
    /// and CancellationRequest return to the server, and a merchant code sitting in a device-supplied
    /// body looks authoritative while being entirely untrustworthy. The field that must never be trusted
    /// is best not created. S7.4 re-derives the merchant server-side and re-checks the parent link
    /// instead.
    /// </para>
    ///
    /// <para>
    /// <b>Additive only.</b> These two properties are added to the four existing payload envelopes; no
    /// existing property is renamed, reordered or removed. A device built against the old contract
    /// ignores the two unknown members and still parses every message. For a Standalone terminal — the
    /// entire fleet today — the host and the hosted row are the same row, so the values simply describe
    /// the terminal the message was always going to.
    /// </para>
    /// </summary>
    public abstract class TpePushPayloadBase
    {
        /// <summary>
        /// The hosted row's terminal code — <c>Terminals.ExternalTerminalId</c>, which is the column
        /// POSAuthentication's <c>GetTerminalByCode</c> matches on and therefore the identity every
        /// other system already uses for a terminal.
        /// </summary>
        public string TerminalCode { get; set; }

        /// <summary>The <c>ActorCode</c> of the PDV that hosted row belongs to.</summary>
        public string PdvCode { get; set; }
    }
}
