using CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.NotificationApiClients
{
    /// <summary>
    /// E7/S7.2 (ADR-002) — every push is ADDRESSED to a box and DESCRIBES a merchant.
    ///
    /// <para>
    /// The address is <paramref name="hostTerminalId"/>: the Actor id of the physical device, which is
    /// the <c>UserNotificationSettings.UserId</c> the single ntfy topic is registered under. A hosted
    /// terminal has no topic of its own (POSAuthentication skips <c>CreateNotificationSettingsAsync</c>
    /// for it), so addressing a push to a hosted row would publish to a topic nothing is listening on.
    /// The merchant the message is FOR travels in <see cref="TpePushPayloadBase"/> instead.
    /// </para>
    ///
    /// <para>
    /// The host id is <b>passed in by the caller</b>. This client performs no lookup of its own: it is a
    /// transport, and a hidden <c>ParentTerminalId</c> read here would put the box↔merchant resolution
    /// in two places — one of them invisible to the flow that already resolved it and already refused
    /// the request when the link did not hold (E6/S6.1). Callers that hold the terminal row pass the
    /// host they already resolved; callers that only hold a payment resolve it once, explicitly.
    /// </para>
    ///
    /// <para>
    /// For a Standalone terminal the box and the merchant are the same row, so
    /// <paramref name="hostTerminalId"/> is that row's own id and nothing about these calls changes.
    /// </para>
    /// </summary>
    public interface INotificationApiClient
    {
        /// <param name="hostTerminalId">Actor id of the BOX that owns the ntfy topic; never a hosted row.</param>
        Task PushPaymentAsync(string hostTerminalId, TpePaymentPushPayload payload);

        /// <param name="hostTerminalId">Actor id of the BOX that owns the ntfy topic; never a hosted row.</param>
        Task RequestPaymentMethodSelectionAsync(string hostTerminalId, TpeMethodSelectPayload payload);

        /// <param name="hostTerminalId">Actor id of the BOX that owns the ntfy topic; never a hosted row.</param>
        Task PushPaymentStatusAsync(string hostTerminalId, TpePaymentStatusPushPayload payload);

        /// <param name="hostTerminalId">Actor id of the BOX that owns the ntfy topic; never a hosted row.</param>
        Task PushCancellationRequestAsync(string hostTerminalId, TpeCancellationPushPayload payload);
    }
}
