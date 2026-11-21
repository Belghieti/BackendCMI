using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Reconciliations
{
    /// <summary>
    /// The two statutTx mappers: the Fatourati consultation one and the CMI reconciliation one.
    /// </summary>
    public class PaymentStatusMappingTests
    {
        #region Consultation mapper (PaymentHelpers)

        [Theory]
        [InlineData(TransactionStatus.AUTORISEE, PaymentStatus.Autorized)]
        [InlineData(TransactionStatus.REGLEE, PaymentStatus.Completed)]
        [InlineData(TransactionStatus.EN_ATTENTE_DE_PAIEMENT, PaymentStatus.Pending)]
        public void Consultation_ShouldMapKnownStatuses(string statut, PaymentStatus expected)
        {
            PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(statut).ShouldBe(expected);
        }

        [Fact]
        public void Consultation_Annulee_ShouldMapToCanceled_NotFailed()
        {
            // ANNULEE means "transaction cancelled" (TransactionStatus.ANNULEE's own contract).
            // It used to map to Failed, which contradicted every other ANNULEE handler in the
            // service and the reconciliation mapper.
            PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(TransactionStatus.ANNULEE)
                .ShouldBe(PaymentStatus.Canceled);

            PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(TransactionStatus.ANNULEE)
                .ShouldNotBe(PaymentStatus.Failed);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("SOMETHING_ELSE")]
        public void Consultation_UnknownOrBlank_ShouldReturnNull_NeverGuess(string? statut)
        {
            PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(statut!).ShouldBeNull();
        }

        #endregion

        #region Reconciliation mapper (ReconciliationHelper)

        [Theory]
        [InlineData("REGLEE", PaymentStatus.Completed)]
        [InlineData("AUTORISEE", PaymentStatus.Autorized)]
        [InlineData("ANNULEE", PaymentStatus.Canceled)]
        [InlineData("REMBOURSEE", PaymentStatus.Refunded)]
        [InlineData("REJETEE", PaymentStatus.Rejected)]
        public void Reconciliation_ShouldMapTheAgreedVocabulary(string statutTx, PaymentStatus expected)
        {
            ReconciliationHelper.MapStatutTxToPaymentStatus(statutTx).ShouldBe(expected);
        }

        [Theory]
        [InlineData("reglee")]
        [InlineData("Reglee")]
        [InlineData("  REGLEE  ")]
        public void Reconciliation_ShouldBeCaseAndWhitespaceInsensitive(string statutTx)
        {
            ReconciliationHelper.MapStatutTxToPaymentStatus(statutTx).ShouldBe(PaymentStatus.Completed);
        }

        [Theory]
        // "Statut de la transaction" in a reconciliation remise is never "en attente de paiement";
        // that status belongs only to the Fatourati consultation contract (PaymentHelpers). So it
        // is NOT part of the reconciliation vocabulary and must be rejected like any unknown value.
        [InlineData("EN_ATTENTE_DE_PAIEMENT")]
        [InlineData("EN ATTENTE DE PAIEMENT")]
        public void Reconciliation_ShouldNotKnowEnAttenteDePaiement(string statutTx)
        {
            ReconciliationHelper.MapStatutTxToPaymentStatus(statutTx).ShouldBeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("PAID")]
        [InlineData("REGLE")]
        [InlineData("UNKNOWN")]
        public void Reconciliation_UnknownOrBlank_ShouldReturnNull_NeverGuess(string? statutTx)
        {
            // A status is never guessed on a financial record: the caller rejects the element.
            ReconciliationHelper.MapStatutTxToPaymentStatus(statutTx).ShouldBeNull();
        }

        #endregion

        #region Drift guard

        [Theory]
        [InlineData(TransactionStatus.AUTORISEE)]
        [InlineData(TransactionStatus.REGLEE)]
        [InlineData(TransactionStatus.ANNULEE)]
        public void BothMappers_MustAgreeOnTheTokensTheyShare(string statut)
        {
            // The two mappers are deliberately separate: they serve two different contracts (one
            // frozen with CMI, one tracking Fatourati's API) that overlap only on these three
            // tokens. EN_ATTENTE_DE_PAIEMENT is intentionally NOT here - it belongs to the
            // consultation contract alone (see the dedicated test below). This pins the remaining
            // overlap so a change to either side cannot silently drift them apart again - which is
            // exactly how ANNULEE once ended up meaning Failed in one and Canceled in the other.
            var consultation = PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(statut);
            var reconciliation = ReconciliationHelper.MapStatutTxToPaymentStatus(statut);

            reconciliation.ShouldBe(consultation, $"the two mappers disagree on '{statut}'");
        }

        [Fact]
        public void EnAttenteDePaiement_BelongsToConsultationOnly_NotReconciliation()
        {
            // The two contracts legitimately differ here: the consultation API has this status,
            // the reconciliation remise never sends it.
            PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(TransactionStatus.EN_ATTENTE_DE_PAIEMENT)
                .ShouldBe(PaymentStatus.Pending);
            ReconciliationHelper.MapStatutTxToPaymentStatus(TransactionStatus.EN_ATTENTE_DE_PAIEMENT)
                .ShouldBeNull();
        }

        [Theory]
        // These belong to the reconciliation contract only; the consultation vocabulary has no
        // such tokens, so it must not invent a status for them.
        [InlineData("REMBOURSEE")]
        [InlineData("REJETEE")]
        public void ConsultationMapper_MustNotKnowTheReconciliationOnlyTokens(string statutTx)
        {
            PaymentHelpers.MapFatouratiCheckStatusToPaymentStatus(statutTx).ShouldBeNull();
            ReconciliationHelper.MapStatutTxToPaymentStatus(statutTx).ShouldNotBeNull();
        }

        #endregion
    }
}
