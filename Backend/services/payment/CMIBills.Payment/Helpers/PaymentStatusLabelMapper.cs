using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Helpers
{
    /// <summary>
    /// Turns an internal <see cref="PaymentStatus"/> into the display label published to CMI in
    /// the reconciliation report.
    /// </summary>
    /// <remarks>
    /// CMI must never read our internal enum names, so the report exposes a label instead.
    /// The labels reuse CMI's own French vocabulary (the same words as the "statutTx" they send)
    /// which is what the agreed report sample shows ("Autorisée", "Réglée").
    /// <para>
    /// This is a fixed mapper rather than a localized lookup on purpose. The solution has no
    /// existing label mechanism for PaymentStatus (only "Enum:RefundStatus.N" /
    /// "Enum:ActorType.N" / "Enum:PaymentFlowType.N" keys exist, and only in en.json), and a
    /// report is a contractual artifact: its labels must not flip to another language just
    /// because the caller sent a different Accept-Language header.
    /// </para>
    /// </remarks>
    public static class PaymentStatusLabelMapper
    {
        public static string? ToDisplayLabel(PaymentStatus? status)
        {
            if (!status.HasValue)
            {
                return null;
            }

            return status.Value switch
            {
                PaymentStatus.Initiated => "Initiée",
                PaymentStatus.WaitingMethodSelection => "En attente de sélection du moyen de paiement",
                PaymentStatus.MethodSelected => "Moyen de paiement sélectionné",
                PaymentStatus.PushedWaitingApp2App => "En attente de confirmation App2App",
                PaymentStatus.PushedWaitingFatourati => "En attente de confirmation Fatourati",
                PaymentStatus.Completed => "Réglée",
                PaymentStatus.Failed => "Échouée",
                PaymentStatus.Canceled => "Annulée",
                PaymentStatus.Processing => "En cours de traitement",
                PaymentStatus.Refunded => "Remboursée",
                PaymentStatus.Autorized => "Autorisée",
                PaymentStatus.Pending => "En attente de paiement",
                PaymentStatus.Void => "Annulée (void)",
                PaymentStatus.Reversal => "Extournée",
                PaymentStatus.Rejected => "Rejetée",
                _ => null
            };
        }
    }
}
