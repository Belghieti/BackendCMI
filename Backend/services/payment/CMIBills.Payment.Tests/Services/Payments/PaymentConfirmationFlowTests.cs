using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using CMIBills.Payment.Services.TimeoutConfigs;
using CMIBills.Shared.Payments;
using Moq;
using Shouldly;
using Volo.Abp;
using CMIBills.Payment.BackgroundJobs;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    /// <summary>
    /// Tests the PaymentOperationExecutor which contains all the core confirmation/annulation logic.
    /// This is tested directly since the orchestration layer (PaymentProcessingService) delegates to it
    /// after resolving PDV and timeout config (which can't be unit-tested due to non-virtual MerchantConfigService).
    /// </summary>
    public class PaymentConfirmationFlowTests
    {
        #region Confirmation: Success (code 000)

        [Fact]
        public async Task Confirmation_Success_Card_ShouldMarkCompletedAndReturnSuccess()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = "000", Msg = "OK", CodeReconciliation = "REC1", RefReglement = "REF1" });

            var result = await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.IsSuccess.ShouldBeTrue();
            result.Code.ShouldBe("000");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            payment.CodeReconciliation.ShouldBe("REC1");
            payment.RefReglement.ShouldBe("REF1");
        }

        [Fact]
        public async Task Confirmation_AlreadyConfirmed301_ShouldReturnSuccess()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = "301", Msg = "Already confirmed" });

            var result = await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.IsSuccess.ShouldBeTrue();
            result.Code.ShouldBe("301");
        }

        #endregion

        #region Confirmation: Creditor Timeout (910)

        [Fact]
        public async Task Confirmation_CreditorTimeout910_Card_ShouldConsult_NoAnnulation()
        {
            // req 2026-07-03: creditor error 910 must NOT send a SetAnnulation. It consults; if the
            // transaction actually settled at Fatourati, it self-heals to Completed.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = "910", Msg = "Creditor timeout" });

            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.REGLEE, CodeReconciliation = "REC", RefReglement = "REF" });

            var result = await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.PaymentRef.ShouldBe(payment.Reference);
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            mocks.Fatourati.Verify(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()), Times.Never);
        }

        #endregion

        #region Confirmation: Creditor Errors (908, 909, 910) -> all treated as timeout

        [Theory]
        [InlineData("908")]
        [InlineData("909")]
        [InlineData("910")]
        public async Task Confirmation_CreditorErrors_Card_ShouldConsult_NoAnnulation(string errorCode)
        {
            // req 2026-07-03: 908/909/910 all go straight to status consultation; NO SetAnnulation.
            // Fatourati still reports AUTORISEE -> card sync consult switches to async -> Pending.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = errorCode, Msg = $"Creditor error {errorCode}" });

            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.AUTORISEE });

            var result = await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.Code.ShouldBe("PENDING");
            mocks.Fatourati.Verify(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()), Times.Never);
        }

        [Fact]
        public void IsCreditorErrorCode_ShouldMatchAllThreeCodes()
        {
            PaymentHelpers.IsCreditorErrorCode("908").ShouldBeTrue();
            PaymentHelpers.IsCreditorErrorCode("909").ShouldBeTrue();
            PaymentHelpers.IsCreditorErrorCode("910").ShouldBeTrue();
            PaymentHelpers.IsCreditorErrorCode("000").ShouldBeFalse();
            PaymentHelpers.IsCreditorErrorCode("301").ShouldBeFalse();
            PaymentHelpers.IsCreditorErrorCode("888").ShouldBeFalse();
        }

        #endregion

        #region Confirmation: Other error -> CARD gets RequireMonetiqueCancellation, non-CARD gets Rejected

        [Fact]
        public async Task Confirmation_OtherError_Card_ShouldReturnRequireMonetiqueCancellation()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = "888", Msg = "Unknown error" });

            var result = await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.RequiresTpeAction.ShouldBe(true);
            result.TpeAction.ShouldBe("CANCEL_MONETIQUE");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Rejected);
        }

        [Fact]
        public async Task Confirmation_OtherError_NonCard_ShouldReturnRejected()
        {
            var (executor, mocks) = CreateExecutor();
            // Cash is the non-card method that goes to Fatourati; QR (2) never reaches SetConfirmation (see below).
            var payment = CreatePayment(PaymentMethodCodes.CASH, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = "888", Msg = "Unknown error" });

            var result = await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.IsSuccess.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Rejected);
            result.RequiresTpeAction.ShouldNotBe(true);
        }

        #endregion

        #region Confirmation: payment-method vocabulary on the wire (ADR-002)

        [Fact]
        public async Task Confirmation_CashPayment_SendsTheWireCode_AndSelectsTheKeyByTheInternalCode()
        {
            // The confirmation leg of a cash payment carries Fatourati's "2" on the wire and the internal "3"
            // for the key — the same pair its details leg carries. Before ADR-002 the details leg overrode
            // ModeID with "3" and this leg mapped it to "2": one payment, two key rows.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CASH, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            SetConfirmationRequest? sent = null;
            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .Callback<SetConfirmationRequest, int?>((request, _) => sent = request)
                .ReturnsAsync(new SetConfirmationResponse { CodeRetour = "000", Msg = "OK", CodeReconciliation = "REC1", RefReglement = "REF1" });

            await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout());

            sent.ShouldNotBeNull();
            sent!.ModeID.ShouldBe("2");
            sent.InternalPaymentMethod.ShouldBe(PaymentMethodCodes.CASH);
        }

        [Fact]
        public async Task Confirmation_QrPayment_IsRefusedBeforeFatouratiIsCalled()
        {
            // A QR payment is settled in the Fatourati app and reported back by the aggregator; the SOAP
            // SetConfirmation has no wire code for it. It used to go out with an empty modeID — a key lookup
            // for (op, 9, "") that nothing answers. Now it fails loud, with a code, before any outbound call.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            var ex = await Should.ThrowAsync<UnsupportedPaymentMethodException>(
                () => executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD);
            mocks.Fatourati.Verify(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()), Times.Never);
        }

        #endregion

        #region Annulation: Creditor allows -> call Fatourati

        [Fact]
        public async Task Annulation_Card_CreditorAllows_Success_ShouldVoidAndRequireMonetique()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Default: annulation allowed (ExtraProperties not set = defaults to true)

            mocks.Fatourati.Setup(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()))
                .ReturnsAsync(new SetAnnulationResponse { CodeRetour = "000", CodeReconciliation = "REC", RefReglement = "REF" });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.TpeAction.ShouldBe("CANCEL_MONETIQUE");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Void);
        }

        [Fact]
        public async Task Annulation_NonCard_CreditorAllows_Success_ShouldCancel()
        {
            var (executor, mocks) = CreateExecutor();
            // Cash is the non-card method that goes to Fatourati; QR (2) is refused by the request mapper.
            var payment = CreatePayment(PaymentMethodCodes.CASH, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Default: annulation allowed (ExtraProperties not set = defaults to true)

            mocks.Fatourati.Setup(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()))
                .ReturnsAsync(new SetAnnulationResponse { CodeRetour = "000", CodeReconciliation = "REC", RefReglement = "REF" });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout());

            result.Code.ShouldBe("CANCELLED");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Canceled);
        }

        [Fact]
        public async Task Annulation_CreditorAllows_InternalFlow_ShouldNotSendSetAnnulation_AndConsult()
        {
            // req 2026-07-03: even when the creditor ALLOWS annulation, the INTERNAL confirm flow
            // (creditor error 908/909/910 or setConfirmation timeout) must NOT send a SetAnnulation.
            // It goes straight to status consultation. Card -> sync consult, AUTORISEE -> switch to async -> Pending.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Default: annulation allowed (ExtraProperties not set = defaults to true)
            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.AUTORISEE });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.Code.ShouldBe("PENDING");
            // KEY: no SetAnnulation is sent in the internal flow, even though the creditor allows it.
            mocks.Fatourati.Verify(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()), Times.Never);
        }

        #endregion

        #region Annulation: Creditor does NOT allow -> sync/async consultation

        [Fact]
        public async Task Annulation_Card_CreditorNotAllows_ShouldLaunchSyncConsultation()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Disable annulation for this creditor
            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            // Sync consultation returns REGLEE -> Completed
            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(
                    It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto
                {
                    Statut = TransactionStatus.REGLEE,
                    CodeReconciliation = "REC",
                    RefReglement = "REF"
                });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.IsSuccess.ShouldBeTrue();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        [Fact]
        public async Task Annulation_Card_CreditorNotAllows_StatusAnnulee_ShouldRequireMonetiqueCancellation()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Disable annulation for this creditor
            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(
                    It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto
                {
                    Statut = TransactionStatus.ANNULEE,
                    CodeReconciliation = "REC",
                    RefReglement = "REF"
                });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.TpeAction.ShouldBe("CANCEL_MONETIQUE");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Rejected);
        }

        [Fact]
        public async Task Annulation_NonCard_CreditorNotAllows_ShouldLaunchAsyncConsultation()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Disable annulation for this creditor
            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.Code.ShouldBe("PENDING");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Pending);
        }

        #endregion

        #region Sync Status Consultation: Card retry scenarios

        [Fact]
        public async Task SyncConsultation_Card_StatusAutorisee_ShouldSwitchToAsync()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Disable annulation for this creditor
            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(
                    It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.AUTORISEE });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.Code.ShouldBe("PENDING");
        }

        [Fact]
        public async Task SyncConsultation_Card_PendingThenReglee_ShouldCompleteOnSecondAttempt()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Disable annulation for this creditor
            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            mocks.StatusClient.SetupSequence(x => x.ConsultTransactionStatusAsync(
                    It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.EN_ATTENTE_DE_PAIEMENT })
                .ReturnsAsync(new TransactionStatusResponseDto
                {
                    Statut = TransactionStatus.REGLEE,
                    CodeReconciliation = "REC2",
                    RefReglement = "REF2"
                });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.IsSuccess.ShouldBeTrue();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        #endregion

        #region Confirmation: Fatourati HTTP timeout -> executor throws TimeoutException

        [Fact]
        public async Task Confirmation_FatouratiHttpTimeout_ShouldPropagateTimeoutException()
        {
            // The executor does NOT catch TimeoutException - it propagates to PaymentProcessingService
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.Fatourati.Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
                .ThrowsAsync(new TimeoutException("Fatourati HTTP timeout"));

            await Should.ThrowAsync<TimeoutException>(async () =>
                await executor.ExecuteConfirmationAsync(payment, input, CreatePdv(), CreateTimeout()));
        }

        [Fact]
        public async Task Annulation_FatouratiHttpTimeout_ShouldPropagateTimeoutException()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Default: annulation allowed (ExtraProperties not set = defaults to true)

            mocks.Fatourati.Setup(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()))
                .ThrowsAsync(new TimeoutException("Fatourati HTTP timeout"));

            await Should.ThrowAsync<TimeoutException>(async () =>
                await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout()));
        }

        #endregion

        #region Executor: Async Status Consultation (LaunchAsyncStatusConsultation)

        [Fact]
        public async Task AsyncConsultation_Enabled_ShouldEnqueueJobAndReturnPending()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Creditor does NOT allow annulation → non-card → async consultation
            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.Code.ShouldBe("PENDING");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Pending);
            mocks.Jobs.Verify(x => x.EnqueueAsync(
                It.IsAny<PaymentStatusConsultationJobArgs>(),
                It.IsAny<BackgroundJobPriority>(),
                It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task AsyncConsultation_Disabled_ShouldRejectPayment()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI, PaymentStatus.Completed);
            var input = CreateInput(payment);

            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            var timeout = CreateTimeout();
            timeout.AsyncEnabled = false; // disable async

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), timeout, launchConsultationOnFailure: true);

            result.IsSuccess.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Rejected);
        }

        [Fact]
        public async Task InternalFlow_CreditorAllows_AutoriseeStatus_ShouldEnqueueAsyncJob_NoAnnulation()
        {
            // req 2026-07-03: internal flow (creditor error / timeout), creditor allows.
            // No SetAnnulation. Card -> sync consult, AUTORISEE -> switch to async job -> Pending.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            // Default: annulation allowed (ExtraProperties not set = defaults to true)
            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.AUTORISEE });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.Code.ShouldBe("PENDING");
            mocks.Fatourati.Verify(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()), Times.Never);
            mocks.Jobs.Verify(x => x.EnqueueAsync(
                It.IsAny<PaymentStatusConsultationJobArgs>(),
                It.IsAny<BackgroundJobPriority>(),
                It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task InternalFlow_CreditorAllows_StatusReglee_ShouldSelfHealToCompleted_NoAnnulation()
        {
            // The key self-heal case: confirmation failed (creditor error / timeout), creditor allows
            // annulation, but the transaction actually settled at Fatourati. We must NOT cancel it —
            // the consultation sees REGLEE and closes it Completed. No SetAnnulation is ever sent.
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto
                {
                    Statut = TransactionStatus.REGLEE,
                    CodeReconciliation = "REC",
                    RefReglement = "REF"
                });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), CreateTimeout(), launchConsultationOnFailure: true);

            result.IsSuccess.ShouldBeTrue();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
            mocks.Fatourati.Verify(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>()), Times.Never);
        }

        #endregion

        #region PaymentTimeoutHandler: Card vs Non-Card timeout handling

        [Fact]
        public async Task TimeoutHandler_CardPayment_ShouldCallRetryWithAnnulationAfterFailure()
        {
            var retryService = new Mock<IPaymentRetryService>();
            var handler = CreateTimeoutHandler(retryService);
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            retryService.Setup(x => x.ExecuteRetriesAsync(It.IsAny<BackgroundJobs.Payments.PaymentRetryJobArgs>()))
                .ReturnsAsync(PaymentConfirmationResultDto.Pending(payment.Reference, PaymentStatus.Pending.ToString()));

            var result = await handler.HandleTimeoutAsync(payment, input, CreatePdv(), CreateTimeout());

            result.Code.ShouldBe("PENDING");
            retryService.Verify(x => x.ExecuteRetriesAsync(
                It.Is<BackgroundJobs.Payments.PaymentRetryJobArgs>(args =>
                    args.CallAnnulationAfterAllFailures == true &&
                    args.LaunchAsyncConsultationAfterFailure == false)),
                Times.Once);
        }

        [Fact]
        public async Task TimeoutHandler_NonCardPayment_ShouldCallRetryWithAsyncConsultationAfterFailure()
        {
            var retryService = new Mock<IPaymentRetryService>();
            var handler = CreateTimeoutHandler(retryService);
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI, PaymentStatus.Autorized);
            var input = CreateInput(payment);

            retryService.Setup(x => x.ExecuteRetriesAsync(It.IsAny<BackgroundJobs.Payments.PaymentRetryJobArgs>()))
                .ReturnsAsync(PaymentConfirmationResultDto.Pending(payment.Reference, PaymentStatus.Pending.ToString()));

            var result = await handler.HandleTimeoutAsync(payment, input, CreatePdv(), CreateTimeout());

            result.Code.ShouldBe("PENDING");
            retryService.Verify(x => x.ExecuteRetriesAsync(
                It.Is<BackgroundJobs.Payments.PaymentRetryJobArgs>(args =>
                    args.CallAnnulationAfterAllFailures == false &&
                    args.LaunchAsyncConsultationAfterFailure == true)),
                Times.Once);
        }

        [Fact]
        public async Task TimeoutHandler_ShouldPassCorrectRetryConfig()
        {
            var retryService = new Mock<IPaymentRetryService>();
            var handler = CreateTimeoutHandler(retryService);
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Autorized);
            var input = CreateInput(payment);
            var timeout = CreateTimeout();
            timeout.SyncRetriesNumber = 5;
            timeout.SyncRetryDelayMs = 30000;

            retryService.Setup(x => x.ExecuteRetriesAsync(It.IsAny<BackgroundJobs.Payments.PaymentRetryJobArgs>()))
                .ReturnsAsync(PaymentConfirmationResultDto.Pending(payment.Reference, PaymentStatus.Pending.ToString()));

            await handler.HandleTimeoutAsync(payment, input, CreatePdv(), timeout);

            retryService.Verify(x => x.ExecuteRetriesAsync(
                It.Is<BackgroundJobs.Payments.PaymentRetryJobArgs>(args =>
                    args.MaxRetries == 5 &&
                    args.RetryDelaySeconds == 30 &&
                    args.OperationType == PaymentOperationType.Confirmation)),
                Times.Once);
        }

        #endregion

        #region Annulation Timeout: launches async consultation (NOT confirmation retries)

        [Fact]
        public async Task AnnulationTimeout_ShouldLaunchAsyncConsultation_NotConfirmationRetries()
        {
            // When annulation times out, we launch async status consultation
            // to check if Fatourati actually processed the annulation.
            // We do NOT retry SetConfirmation (that would be wrong).
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            var result = await executor.LaunchAsyncStatusConsultationAsync(
                payment, input, CreatePdv(), CreateTimeout());

            result.Code.ShouldBe("PENDING");
            payment.PaymentStatus.ShouldBe(PaymentStatus.Pending);
            mocks.Jobs.Verify(x => x.EnqueueAsync(
                It.IsAny<PaymentStatusConsultationJobArgs>(),
                It.IsAny<BackgroundJobPriority>(),
                It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task AnnulationTimeout_AsyncDisabled_ShouldReject()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            var timeout = CreateTimeout();
            timeout.AsyncEnabled = false;

            var result = await executor.LaunchAsyncStatusConsultationAsync(
                payment, input, CreatePdv(), timeout);

            result.IsSuccess.ShouldBeFalse();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Rejected);
        }

        #endregion

        #region Sync Status Consultation: Max retries exhausted -> fallback to async

        [Fact]
        public async Task SyncConsultation_MaxRetriesExhausted_AllPending_ShouldFallbackToAsync()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            var timeout = CreateTimeout();
            timeout.MaxSyncConsultationRetries = 2;

            // Both attempts return PENDING -> exhaust retries -> fallback to async
            mocks.StatusClient.Setup(x => x.ConsultTransactionStatusAsync(
                    It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new TransactionStatusResponseDto { Statut = TransactionStatus.EN_ATTENTE_DE_PAIEMENT });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), timeout, launchConsultationOnFailure: true);

            result.Code.ShouldBe("PENDING");
            // Status API called MaxSyncConsultationRetries times
            mocks.StatusClient.Verify(x => x.ConsultTransactionStatusAsync(
                It.IsAny<string>(), It.IsAny<string>()),
                Times.Exactly(2));
        }

        [Fact]
        public async Task SyncConsultation_StatusApiThrows_ShouldContinueRetrying()
        {
            var (executor, mocks) = CreateExecutor();
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            var input = CreateInput(payment);

            payment.ExtraProperties["isAnnul_ValeurChamp"] = "N";

            var timeout = CreateTimeout();
            timeout.MaxSyncConsultationRetries = 2;

            // First call throws, second returns REGLEE
            mocks.StatusClient.SetupSequence(x => x.ConsultTransactionStatusAsync(
                    It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("Network error"))
                .ReturnsAsync(new TransactionStatusResponseDto
                {
                    Statut = TransactionStatus.REGLEE,
                    CodeReconciliation = "REC",
                    RefReglement = "REF"
                });

            var result = await executor.ExecuteAnnulationAsync(payment, input, CreatePdv(), timeout, launchConsultationOnFailure: true);

            result.IsSuccess.ShouldBeTrue();
            payment.PaymentStatus.ShouldBe(PaymentStatus.Completed);
        }

        #endregion

        #region ConfirmMonetiqueCancellation callback

        [Fact]
        public async Task ConfirmMonetique_VoidSuccess_MarksCanceled()
        {
            var (_, mocks) = CreateExecutor();
            var service = CreateProcessingServiceForCallbacks(mocks.Repo);
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Void);

            mocks.Repo.Setup(x => x.FindByReferenceAsync(payment.Reference)).ReturnsAsync(payment);

            await service.ConfirmMonetiqueCancellationAsync(new ConfirmA2ACancellationRequest
            { PaymentRef = payment.Reference, CancellationType = "Void", CancellationSuccess = true, CancellationMessage = "OK" });

            payment.PaymentStatus.ShouldBe(PaymentStatus.Canceled);
        }

        [Fact]
        public async Task ConfirmMonetique_ReversalSuccess_MarksReversal()
        {
            var (_, mocks) = CreateExecutor();
            var service = CreateProcessingServiceForCallbacks(mocks.Repo);
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Rejected);

            mocks.Repo.Setup(x => x.FindByReferenceAsync(payment.Reference)).ReturnsAsync(payment);

            await service.ConfirmMonetiqueCancellationAsync(new ConfirmA2ACancellationRequest
            { PaymentRef = payment.Reference, CancellationType = "Reversal", CancellationSuccess = true, CancellationMessage = "OK" });

            payment.PaymentStatus.ShouldBe(PaymentStatus.Reversal);
        }

        [Fact]
        public async Task ConfirmMonetique_VoidFailure_StaysVoid()
        {
            var (_, mocks) = CreateExecutor();
            var service = CreateProcessingServiceForCallbacks(mocks.Repo);
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Void);

            mocks.Repo.Setup(x => x.FindByReferenceAsync(payment.Reference)).ReturnsAsync(payment);

            await service.ConfirmMonetiqueCancellationAsync(new ConfirmA2ACancellationRequest
            { PaymentRef = payment.Reference, CancellationType = "Void", CancellationSuccess = false, CancellationMessage = "Failed" });

            payment.PaymentStatus.ShouldBe(PaymentStatus.Void);
        }

        [Fact]
        public async Task ConfirmMonetique_NotFound_Throws()
        {
            var (_, mocks) = CreateExecutor();
            var service = CreateProcessingServiceForCallbacks(mocks.Repo);

            mocks.Repo.Setup(x => x.FindByReferenceAsync("NOPE")).ReturnsAsync((Payment.Payments.Payment?)null);

            await Should.ThrowAsync<BusinessException>(async () =>
                await service.ConfirmMonetiqueCancellationAsync(new ConfirmA2ACancellationRequest
                { PaymentRef = "NOPE", CancellationType = "Void", CancellationSuccess = true }));
        }

        [Fact]
        public async Task ConfirmMonetique_UnknownType_Throws()
        {
            var (_, mocks) = CreateExecutor();
            var service = CreateProcessingServiceForCallbacks(mocks.Repo);
            var payment = CreatePayment(PaymentMethodCodes.CARD, PaymentStatus.Void);

            mocks.Repo.Setup(x => x.FindByReferenceAsync(payment.Reference)).ReturnsAsync(payment);

            await Should.ThrowAsync<BusinessException>(async () =>
                await service.ConfirmMonetiqueCancellationAsync(new ConfirmA2ACancellationRequest
                { PaymentRef = payment.Reference, CancellationType = "INVALID", CancellationSuccess = true }));
        }

        [Fact]
        public async Task ConfirmMonetique_NonCard_NoStatusChange()
        {
            var (_, mocks) = CreateExecutor();
            var service = CreateProcessingServiceForCallbacks(mocks.Repo);
            var payment = CreatePayment(PaymentMethodCodes.FATOURATI, PaymentStatus.Canceled);

            mocks.Repo.Setup(x => x.FindByReferenceAsync(payment.Reference)).ReturnsAsync(payment);

            await service.ConfirmMonetiqueCancellationAsync(new ConfirmA2ACancellationRequest
            { PaymentRef = payment.Reference, CancellationType = "Void", CancellationSuccess = true });

            payment.PaymentStatus.ShouldBe(PaymentStatus.Canceled);
        }

        #endregion

        #region Helpers

        private record ExecutorMocks(
            Mock<IPaymentRepository> Repo,
            Mock<IFatouratiApiClient> Fatourati,
            Mock<IFatouratiStatusApiClient> StatusClient,
            Mock<IBackgroundJobManager> Jobs);

        private (PaymentOperationExecutor executor, ExecutorMocks mocks) CreateExecutor()
        {
            var repo = new Mock<IPaymentRepository>();
            var fatourati = new Mock<IFatouratiApiClient>();
            var statusClient = new Mock<IFatouratiStatusApiClient>();
            // Use real PaymentValidation - CheckCreditorHasAnnulationOption is not virtual
            // Control behavior via payment.ExtraProperties["isAnnul_ValeurChamp"]
            var validation = new PaymentValidation(
                new Mock<ICurrentUser>().Object,
                new Mock<ILogger<PaymentValidation>>().Object);
            var jobs = new Mock<IBackgroundJobManager>();

            repo.Setup(x => x.UpdateAsync(It.IsAny<Payment.Payments.Payment>(), It.IsAny<bool>(), default))
                .ReturnsAsync((Payment.Payments.Payment p, bool _, CancellationToken __) => p);

            var executor = new PaymentOperationExecutor(
                repo.Object, fatourati.Object, statusClient.Object,
                validation, jobs.Object,
                new Mock<ILogger<PaymentOperationExecutor>>().Object);

            return (executor, new ExecutorMocks(repo, fatourati, statusClient, jobs));
        }

        private PaymentProcessingService CreateProcessingServiceForCallbacks(Mock<IPaymentRepository> repo)
        {
            return new PaymentProcessingService(
                repo.Object,
                new Mock<IFatouratiApiClient>().Object,
                new Mock<IBackgroundJobManager>().Object,
                new PaymentValidation(new Mock<ICurrentUser>().Object, new Mock<ILogger<PaymentValidation>>().Object),
                null!,
                new Mock<ILogger<PaymentProcessingService>>().Object,
                new Mock<IConfiguration>().Object,
                new Mock<ITimeoutConfigAppService>().Object,
                new Mock<IFatouratiStatusApiClient>().Object,
                new Mock<IPaymentRetryService>().Object,
                new Mock<IPaymentOperationExecutor>().Object,
                new Mock<IPaymentTimeoutHandler>().Object);
        }

        private Payment.Payments.Payment CreatePayment(string method, PaymentStatus status)
        {
            var id = Guid.NewGuid();
            return new Payment.Payments.Payment(
                id: id,
                reference: $"REF_{id}",
                totalAmount: 1000m,
                externalRef: $"EXT-{Guid.NewGuid()}",
                paymentStatus: status,
                currency: "504",
                paymentMethod: method,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                pdvCode: "PDV001",
                terminalId: Guid.NewGuid(),
                terminalRef: "TERM001",
                operatorCode: "OP001",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                store: "STORE001",
                merchantCode: "MERCH001",
                refTxSysPmt: "P-AUTH-247905"
            );
        }

        private UpdatePaymentStatusDto CreateInput(Payment.Payments.Payment payment)
        {
            return new UpdatePaymentStatusDto
            {
                PaymentRef = payment.Reference,
                IsSuccess = true,
                MontantTotalTTC = payment.TotalAmount,
                CanalId = payment.PdvCode ?? "",
                DateServeur = DateTime.UtcNow.ToString("ddMMyyyyHHmmss"),
                CodeAutorisation = "247905",
                EmpreintPaiement = "EP001",
                NumAutorisationPwcd = "AUTH",
            };
        }

        private PaymentTimeoutHandler CreateTimeoutHandler(Mock<IPaymentRetryService> retryService)
        {
            return new PaymentTimeoutHandler(
                new PaymentValidation(new Mock<ICurrentUser>().Object, new Mock<ILogger<PaymentValidation>>().Object),
                retryService.Object,
                new Mock<IBackgroundJobManager>().Object,
                new Mock<ILogger<PaymentTimeoutHandler>>().Object);
        }

        private PdvCompleteInfo CreatePdv() => new() { ActorId = Guid.NewGuid(), ActorCode = "PDV001" };

        private TimeoutConfigDto CreateTimeout() => new()
        {
            Code = "DEFAULT", IsEnabled = true, SyncTimeoutSeconds = 30,
            SyncRetriesNumber = 3, SyncRetryDelayMs = 60000, AsyncEnabled = true,
            AsyncStepDelaysJson = "[0, 60, 180, 600, 3600, 7200]", MaxSyncConsultationRetries = 2
        };

        #endregion
    }
}
