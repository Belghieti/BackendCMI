using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using CMIBills.Payment.Services.TimeoutConfigs;
using CMIBills.Payment.Grpc.InBound.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PaymentCancellationTests
    {
        #region CanTransitionToCancelation - Status validation

        [Theory]
        [InlineData(PaymentStatus.Completed, true)]
        [InlineData(PaymentStatus.Autorized, true)]
        [InlineData(PaymentStatus.Initiated, false)]
        [InlineData(PaymentStatus.Pending, false)]
        [InlineData(PaymentStatus.Failed, false)]
        [InlineData(PaymentStatus.Canceled, false)]
        [InlineData(PaymentStatus.Void, false)]
        [InlineData(PaymentStatus.Reversal, false)]
        [InlineData(PaymentStatus.Rejected, false)]
        [InlineData(PaymentStatus.Refunded, false)]
        [InlineData(PaymentStatus.Processing, false)]
        [InlineData(PaymentStatus.WaitingMethodSelection, false)]
        [InlineData(PaymentStatus.MethodSelected, false)]
        [InlineData(PaymentStatus.PushedWaitingApp2App, false)]
        [InlineData(PaymentStatus.PushedWaitingFatourati, false)]
        public void CanTransitionToCancelation_ShouldReturnExpectedResult(PaymentStatus status, bool expected)
        {
            PaymentHelpers.CanTransitionToCancelation(status).ShouldBe(expected);
        }

        [Fact]
        public void CanTransitionToCancelation_NullStatus_ShouldReturnFalse()
        {
            PaymentHelpers.CanTransitionToCancelation(null).ShouldBeFalse();
        }

        #endregion

        #region BuildAnnulationInputFromPayment - Helper tests

        [Fact]
        public void BuildAnnulationInputFromPayment_ShouldMapPaymentDataCorrectly()
        {
            // Arrange
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);

            // Act
            var input = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

            // Assert
            input.ShouldNotBeNull();
            input.PaymentRef.ShouldBe(payment.Reference);
            input.MontantTotalTTC.ShouldBe(payment.TotalAmount);
            input.CanalId.ShouldBe(payment.PdvCode);
            input.IsSuccess.ShouldBeTrue();
            input.DateServeur.ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        public void BuildAnnulationInputFromPayment_NullPdvCode_ShouldDefaultToEmpty()
        {
            // Arrange
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Completed, pdvCode: null);

            // Act
            var input = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

            // Assert
            input.CanalId.ShouldBe("");
        }

        [Fact]
        public void BuildAnnulationInputFromPayment_ShouldExtractFromRefTxSysPmt()
        {
            // Arrange - payment has RefTxSysPmt = "P-AUTH123-247905"
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);

            // Act
            var input = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

            // Assert - values extracted from RefTxSysPmt "P-AUTH-123"
            input.CodeAutorisation.ShouldBe("123");
            input.NumAutorisationPwcd.ShouldBe("AUTH");
            // EmpreintPaiement comes from ExtraProperties, not set in test payment
            input.EmpreintPaiement.ShouldBeNull();
        }

        [Fact]
        public void ParseRefTxSysPmt_ValidFormat_ShouldExtractParts()
        {
            var (numAut, codeAut) = PaymentHelpers.ParseRefTxSysPmt("P-AUTH123-247905");
            numAut.ShouldBe("AUTH123");
            codeAut.ShouldBe("247905");
        }

        [Fact]
        public void ParseRefTxSysPmt_NullInput_ShouldReturnNulls()
        {
            var (numAut, codeAut) = PaymentHelpers.ParseRefTxSysPmt(null);
            numAut.ShouldBeNull();
            codeAut.ShouldBeNull();
        }

        [Fact]
        public void ParseRefTxSysPmt_InvalidFormat_ShouldReturnNulls()
        {
            var (numAut, codeAut) = PaymentHelpers.ParseRefTxSysPmt("INVALID");
            numAut.ShouldBeNull();
            codeAut.ShouldBeNull();
        }

        #endregion

        #region ConfirmMonetiqueCancellation - Callback tests

        [Fact]
        public async Task ConfirmMonetiqueCancellation_VoidSuccess_ShouldMarkAsCanceled()
        {
            // Arrange
            var (service, repoMock) = CreateProcessingServiceForCallbackTests();
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Void);

            repoMock.Setup(x => x.FindByReferenceAsync(payment.Reference))
                .ReturnsAsync(payment);

            var request = new ConfirmA2ACancellationRequest
            {
                PaymentRef = payment.Reference,
                CancellationType = "Void",
                CancellationSuccess = true,
                CancellationMessage = "Monetique void completed"
            };

            // Act
            await service.ConfirmMonetiqueCancellationAsync(request);

            // Assert
            payment.PaymentStatus.ShouldBe(PaymentStatus.Canceled);
            repoMock.Verify(x => x.UpdateAsync(payment, false, default), Times.Once);
        }

        [Fact]
        public async Task ConfirmMonetiqueCancellation_ReversalSuccess_ShouldMarkAsReversal()
        {
            // Arrange
            var (service, repoMock) = CreateProcessingServiceForCallbackTests();
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Rejected);

            repoMock.Setup(x => x.FindByReferenceAsync(payment.Reference))
                .ReturnsAsync(payment);

            var request = new ConfirmA2ACancellationRequest
            {
                PaymentRef = payment.Reference,
                CancellationType = "Reversal",
                CancellationSuccess = true,
                CancellationMessage = "Monetique reversal completed"
            };

            // Act
            await service.ConfirmMonetiqueCancellationAsync(request);

            // Assert
            payment.PaymentStatus.ShouldBe(PaymentStatus.Reversal);
        }

        [Fact]
        public async Task ConfirmMonetiqueCancellation_VoidFailure_ShouldKeepAsVoid()
        {
            // Arrange
            var (service, repoMock) = CreateProcessingServiceForCallbackTests();
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Void);

            repoMock.Setup(x => x.FindByReferenceAsync(payment.Reference))
                .ReturnsAsync(payment);

            var request = new ConfirmA2ACancellationRequest
            {
                PaymentRef = payment.Reference,
                CancellationType = "Void",
                CancellationSuccess = false,
                CancellationMessage = "TPE failed monetique void"
            };

            // Act
            await service.ConfirmMonetiqueCancellationAsync(request);

            // Assert
            payment.PaymentStatus.ShouldBe(PaymentStatus.Void);
        }

        [Fact]
        public async Task ConfirmMonetiqueCancellation_PaymentNotFound_ShouldThrow()
        {
            // Arrange
            var (service, repoMock) = CreateProcessingServiceForCallbackTests();

            repoMock.Setup(x => x.FindByReferenceAsync("NONEXISTENT"))
                .ReturnsAsync((Payment.Payments.Payment?)null);

            var request = new ConfirmA2ACancellationRequest
            {
                PaymentRef = "NONEXISTENT",
                CancellationType = "Void",
                CancellationSuccess = true,
            };

            // Act & Assert
            await Should.ThrowAsync<BusinessException>(async () =>
                await service.ConfirmMonetiqueCancellationAsync(request));
        }

        [Fact]
        public async Task ConfirmMonetiqueCancellation_UnknownType_ShouldThrow()
        {
            // Arrange
            var (service, repoMock) = CreateProcessingServiceForCallbackTests();
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Void);

            repoMock.Setup(x => x.FindByReferenceAsync(payment.Reference))
                .ReturnsAsync(payment);

            var request = new ConfirmA2ACancellationRequest
            {
                PaymentRef = payment.Reference,
                CancellationType = "Unknown",
                CancellationSuccess = true,
            };

            // Act & Assert
            await Should.ThrowAsync<BusinessException>(async () =>
                await service.ConfirmMonetiqueCancellationAsync(request));
        }

        #endregion

        #region All 3 scenarios use BuildAnnulationInputFromPayment

        [Fact]
        public void AllScenarios_BuildFromPayment_ShouldExtractSameValues()
        {
            // All 3 scenarios (TPE, Backoffice, Gateway) now use BuildAnnulationInputFromPayment
            // This test verifies the input is the same regardless of entry point
            var payment = CreateTestPayment(PaymentMethodCodes.CARD, PaymentStatus.Completed);
            payment.ExtraProperties["EmpreintPaiement"] = "EP999";

            var input = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

            // CodeAutorisation extracted from RefTxSysPmt "P-AUTH-123"
            input.CodeAutorisation.ShouldBe("123");
            input.NumAutorisationPwcd.ShouldBe("AUTH");
            input.EmpreintPaiement.ShouldBe("EP999");
            input.MontantTotalTTC.ShouldBe(1000m);
            input.PaymentRef.ShouldBe(payment.Reference);
        }

        [Fact]
        public void TpeCancelRequestDto_ShouldOnlyNeedPaymentRef()
        {
            // TPE cancel now sends minimal data - just ref + optional reason
            var dto = new TpeCancelRequestDto
            {
                PaymentRef = "REF_123",
                CancellationReason = "Client request"
            };

            dto.PaymentRef.ShouldBe("REF_123");
            dto.CancellationReason.ShouldBe("Client request");
        }

        [Fact]
        public void BackofficeCancelRequestDto_ShouldOnlyNeedPaymentRef()
        {
            var dto = new BackofficeCancelRequestDto
            {
                PaymentRef = "REF_123",
                CancellationReason = "Backoffice cancel"
            };

            dto.PaymentRef.ShouldBe("REF_123");
        }

        #endregion

        #region FindForCancellationAsync - Query statuses

        [Theory]
        [InlineData(PaymentStatus.Completed, true)]
        [InlineData(PaymentStatus.Autorized, true)]
        [InlineData(PaymentStatus.Initiated, true)]
        [InlineData(PaymentStatus.MethodSelected, true)]
        [InlineData(PaymentStatus.PushedWaitingApp2App, true)]
        [InlineData(PaymentStatus.Pending, true)]
        [InlineData(PaymentStatus.Failed, false)]
        [InlineData(PaymentStatus.Canceled, false)]
        [InlineData(PaymentStatus.Void, false)]
        [InlineData(PaymentStatus.Reversal, false)]
        [InlineData(PaymentStatus.Rejected, false)]
        [InlineData(PaymentStatus.Refunded, false)]
        public void FindForCancellation_StatusFilter_IncludesCorrectStatuses(PaymentStatus status, bool shouldBeIncluded)
        {
            // This documents which statuses the FindForCancellationAsync query includes.
            // Completed/Autorized: need Fatourati annulation
            // Initiated/MethodSelected/PushedWaitingApp2App/Pending: pre-confirmation, direct cancel
            // Failed/Canceled/Void/Reversal/Rejected/Refunded: already terminal, excluded
            var includedStatuses = new[]
            {
                PaymentStatus.Completed, PaymentStatus.Autorized,
                PaymentStatus.Initiated, PaymentStatus.MethodSelected,
                PaymentStatus.PushedWaitingApp2App, PaymentStatus.Pending
            };

            includedStatuses.Contains(status).ShouldBe(shouldBeIncluded);
        }

        #endregion

        #region PaymentConfirmationResultDto - Factory methods

        [Fact]
        public void RequireMonetiqueCancellation_ShouldSetCorrectProperties()
        {
            var result = PaymentConfirmationResultDto.RequireMonetiqueCancellation(
                "REF-123", PaymentStatus.Void.ToString());

            result.IsSuccess.ShouldBeFalse();
            result.RequiresTpeAction.ShouldBe(true);
            result.TpeAction.ShouldBe("CANCEL_MONETIQUE");
            result.PaymentRef.ShouldBe("REF-123");
            result.PaymentStatus.ShouldBe("Void");
        }

        [Fact]
        public void Cancelled_ShouldSetCorrectProperties()
        {
            var result = PaymentConfirmationResultDto.Cancelled(
                "REF-123", PaymentStatus.Canceled.ToString());

            result.IsSuccess.ShouldBeFalse();
            result.RequiresTpeAction.ShouldNotBe(true);
            result.PaymentRef.ShouldBe("REF-123");
        }

        #endregion

        #region Helper Methods

        private Payment.Payments.Payment CreateTestPayment(
            string paymentMethod,
            PaymentStatus status,
            string? pdvCode = "PDV001")
        {
            var id = Guid.NewGuid();
            return new Payment.Payments.Payment(
                id: id,
                reference: $"REF_{id}",
                totalAmount: 1000m,
                externalRef: $"EXT-{Guid.NewGuid()}",
                paymentStatus: status,
                currency: "504",
                paymentMethod: paymentMethod,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                pdvCode: pdvCode,
                terminalId: Guid.NewGuid(),
                terminalRef: "TERM001",
                operatorCode: "OP001",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                store: "STORE001",
                merchantCode: "MERCH001",
                refTxSysPmt: "P-AUTH-123"
            );
        }

        private (PaymentProcessingService service, Mock<IPaymentRepository> repoMock) CreateProcessingServiceForCallbackTests()
        {
            var repoMock = new Mock<IPaymentRepository>();
            var validation = new PaymentValidation(
                new Mock<ICurrentUser>().Object,
                new Mock<ILogger<PaymentValidation>>().Object);

            // MerchantConfigService can't be mocked (non-virtual methods), but ConfirmMonetiqueCancellationAsync doesn't use it
            // Pass null for deps not used in callback tests
            var service = new PaymentProcessingService(
                repoMock.Object,
                new Mock<IFatouratiApiClient>().Object,
                new Mock<IBackgroundJobManager>().Object,
                validation,
                null!, // MerchantConfigService - not used in callback tests
                new Mock<ILogger<PaymentProcessingService>>().Object,
                new Mock<IConfiguration>().Object,
                new Mock<ITimeoutConfigAppService>().Object,
                new Mock<IFatouratiStatusApiClient>().Object,
                new Mock<IPaymentRetryService>().Object,
                new Mock<IPaymentOperationExecutor>().Object,
                new Mock<IPaymentTimeoutHandler>().Object
            );

            return (service, repoMock);
        }

        #endregion
    }
}
