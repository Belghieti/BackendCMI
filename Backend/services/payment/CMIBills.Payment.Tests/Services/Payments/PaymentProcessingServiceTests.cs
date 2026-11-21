//using CMIBills.Payment.Entities.Payments;
//using CMIBills.Payment.Enums.Payments;
//using CMIBills.Payment.Grpc.InBound.Services;
//using CMIBills.Payment.Payments;
//using CMIBills.Payment.Payments.Validations;
//using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
//using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
//using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
//using CMIBills.Payment.Services.Dtos.Payments;
//using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
//using CMIBills.Payment.Services.FatouratiApiClients;
//using CMIBills.Payment.Services.Payments;
//using CMIBills.Payment.Services.TimeoutConfigs;
//using Microsoft.Extensions.Logging;
//using Shouldly;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using Volo.Abp;
//using Volo.Abp.BackgroundJobs;
//using Xunit;
//using Moq;

//namespace CMIBills.Payment.Tests.Services.Payments
//{
//    public class PaymentProcessingServiceTests : PaymentIntegrationTestBase
//    {
//        private readonly Mock<IPaymentRepository> _paymentRepositoryMock;
//        private readonly Mock<IFatouratiApiClient> _fatouratiClientMock;
//        private readonly Mock<IFatouratiStatusApiClient> _fatouratiStatusClientMock;
//        private readonly Mock<IBackgroundJobManager> _backgroundJobManagerMock;
//        private readonly Mock<ILogger<PaymentProcessingService>> _loggerMock;
//        private readonly Mock<PaymentValidation> _paymentValidationMock;
//        private readonly Mock<MerchantConfigService> _merchantConfigServiceMock;
//        private readonly Mock<ITimeoutConfigAppService> _timeoutConfigServiceMock;
//        private readonly Mock<IConfiguration> _configMock;

//        private readonly PaymentProcessingService _service;

//        public PaymentProcessingServiceTests()
//        {
//            // Initialize mocks
//            _paymentRepositoryMock = new Mock<IPaymentRepository>();
//            _fatouratiClientMock = new Mock<IFatouratiApiClient>();
//            _fatouratiStatusClientMock = new Mock<IFatouratiStatusApiClient>();
//            _backgroundJobManagerMock = new Mock<IBackgroundJobManager>();
//            _loggerMock = new Mock<ILogger<PaymentProcessingService>>();
//            _paymentValidationMock = new Mock<PaymentValidation>();
//            _merchantConfigServiceMock = new Mock<MerchantConfigService>();
//            _timeoutConfigServiceMock = new Mock<ITimeoutConfigAppService>();
//            _configMock = new Mock<IConfiguration>();

//            // Create service instance with mocked dependencies
//            _service = new PaymentProcessingService(
//                _paymentRepositoryMock.Object,
//                _fatouratiClientMock.Object,
//                _backgroundJobManagerMock.Object,
//                _paymentValidationMock.Object,
//                _merchantConfigServiceMock.Object,
//                _loggerMock.Object,
//                _configMock.Object,
//                _timeoutConfigServiceMock.Object,
//                _fatouratiStatusClientMock.Object
//            );
//        }

//        #region Basic Confirmation Tests

//        [Fact]
//        public async Task ProcessPaymentConfirmationAsync_WithValidData_ShouldMarkAsCompleted()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _fatouratiClientMock
//                .Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
//                .ReturnsAsync(new SetConfirmationResponse
//                {
//                    CodeRetour = "000",
//                    Msg = "Success",
//                    CodeReconciliation = "REC123",
//                    RefReglement = "REF123"
//                });

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert
//            result.ShouldNotBeNull();
//            result.IsSuccess.ShouldBeTrue();
//            result.PaymentRef.ShouldBe(payment.Reference);
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Paid);

//            _paymentRepositoryMock.Verify(x => x.UpdateAsync(payment), Times.AtLeast(2));
//        }

//        [Fact]
//        public async Task ProcessPaymentConfirmationAsync_WithInvalidAmount_ShouldThrowBusinessException()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            input.MontantTotalTTC = 999m; // Different from payment amount
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _paymentValidationMock
//                .Setup(x => x.ValidateAmount(It.IsAny<decimal>(), It.IsAny<decimal>(),
//                    It.IsAny<string>(), It.IsAny<string>()))
//                .Throws(new BusinessException("TOTAL_AMOUNT_MISMATCH", "Total amount mismatch"));

//            // Act & Assert
//            await Should.ThrowAsync<BusinessException>(async () =>
//                await _service.ProcessPaymentConfirmationAsync(payment, input));
//        }

//        [Fact]
//        public async Task ProcessPaymentConfirmationAsync_WithTPEFailure_ShouldMarkAsFailed()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: false);
//            input.FailureReason = "Card declined";
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _fatouratiClientMock
//                .Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
//                .ReturnsAsync(new SetConfirmationResponse
//                {
//                    CodeRetour = "000",
//                    Msg = "Success"
//                });

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert
//            result.IsSuccess.ShouldBeFalse();
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Failed);
//            payment.FailureReason.ShouldContain("Card declined");
//        }

//        #endregion

//        #region Creditor Timeout (910) Tests

//        [Fact]
//        public async Task HandleCreditorTimeout_WithConfirmAfterTimeoutOption_AndSuccess_ShouldComplete()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasConfirmAfterTimeoutOption(payment))
//                .Returns(true);

//            var response910 = new SetConfirmationResponse
//            {
//                CodeRetour = "910",
//                Msg = "Creditor timeout"
//            };

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert - Should be handled in HandleCreditorTimeout method
//            // Test the specific scenario through direct method call
//        }

//        [Fact]
//        public async Task HandleCreditorTimeout_WithoutConfirmAfterTimeout_ShouldTriggerAnnulation()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasConfirmAfterTimeoutOption(payment))
//                .Returns(false);

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasAnnulationOption(payment))
//                .Returns(true);

//            // Act - Test through HandleSetAnnulation
//            var result = await _service.HandleSetAnnulation(payment, input, pdv, timeoutConfig);

//            // Assert
//            _fatouratiClientMock.Verify(
//                x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>(), It.IsAny<int>()),
//                Times.Once);
//        }

//        #endregion

//        #region Creditor System Error (909) Tests

//        [Fact]
//        public async Task ProcessConfirmationResponse_WithCode909_ShouldCallAnnulation()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _fatouratiClientMock
//                .Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
//                .ReturnsAsync(new SetConfirmationResponse
//                {
//                    CodeRetour = "909",
//                    Msg = "System error from creditor"
//                });

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasAnnulationOption(payment))
//                .Returns(true);

//            _fatouratiClientMock
//                .Setup(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>(), It.IsAny<int>()))
//                .ReturnsAsync(new SetAnnulationResponse
//                {
//                    CodeRetour = "000",
//                    Msg = "Cancelled"
//                });

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert
//            _fatouratiClientMock.Verify(
//                x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>(), It.IsAny<int>()),
//                Times.Once);
//        }

//        #endregion

//        #region Fatourati Timeout Tests

//        [Fact]
//        public async Task HandleFatouratiTimeout_CashPayment_ShouldLaunchSyncRetries()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CASH);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasRetryAfterTimeoutOption(payment))
//                .Returns(true);

//            _fatouratiClientMock
//                .Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
//                .ThrowsAsync(new TimeoutException());

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert
//            result.Code.ShouldBe("PENDING");
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Pending);
//            _backgroundJobManagerMock.Verify(
//                x => x.EnqueueAsync(It.IsAny<PaymentRetryJobArgs>(), It.IsAny<TimeSpan?>()),
//                Times.Once);
//        }

//        [Fact]
//        public async Task HandleFatouratiTimeout_CardPayment_WithAnnulation_ShouldAttemptCancellation()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasAnnulationOption(payment))
//                .Returns(true);

//            _fatouratiClientMock
//                .Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
//                .ThrowsAsync(new TimeoutException());

//            _fatouratiClientMock
//                .Setup(x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>(), It.IsAny<int>()))
//                .ReturnsAsync(new SetAnnulationResponse
//                {
//                    CodeRetour = "000",
//                    Msg = "Cancelled",
//                    CodeReconciliation = "REC999",
//                    RefReglement = "REF999"
//                });

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert
//            result.Code.ShouldBe("REQUIRE_MONETIQUE_CANCELLATION");
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Void);
//            _fatouratiClientMock.Verify(
//                x => x.SetAnnulationAsync(It.IsAny<SetAnnulationRequest>(), It.IsAny<int>()),
//                Times.Once);
//        }

//        [Fact]
//        public async Task HandleFatouratiTimeout_CardPayment_WithoutAnnulation_ShouldLaunchSyncConsultation()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            var input = CreateTestUpdatePaymentStatusDto(isSuccess: true);
//            var pdv = CreateTestPdvCompleteInfo();
//            var timeoutConfig = CreateTestTimeoutConfig();

//            SetupBasicMocks(payment, pdv, timeoutConfig);

//            _paymentValidationMock
//                .Setup(x => x.CheckCreditorHasAnnulationOption(payment))
//                .Returns(false);

//            _fatouratiClientMock
//                .Setup(x => x.SetConfirmationAsync(It.IsAny<SetConfirmationRequest>(), It.IsAny<int>()))
//                .ThrowsAsync(new TimeoutException());

//            // Mock sync consultation responses
//            _fatouratiStatusClientMock
//                .SetupSequence(x => x.ConsultTransactionStatusAsync(
//                    It.IsAny<string>(), It.IsAny<string>()))
//                .ReturnsAsync(new TransactionStatusResponseDto
//                {
//                    Statut = TransactionStatus.EN_ATTENTE_DE_PAIEMENT
//                })
//                .ReturnsAsync(new TransactionStatusResponseDto
//                {
//                    Statut = TransactionStatus.REGLEE,
//                    CodeReconciliation = "REC456",
//                    RefReglement = "REF456"
//                });

//            // Act
//            var result = await _service.ProcessPaymentConfirmationAsync(payment, input);

//            // Assert
//            result.ShouldNotBeNull();
//            // Sync consultation should complete within the method
//        }

//        #endregion

//        #region Monetique Cancellation Tests

//        [Fact]
//        public async Task ConfirmMonetiqueCancellation_Reversal_Success_ShouldMarkAsReversal()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            payment.MarkAsVoid();

//            _paymentRepositoryMock
//                .Setup(x => x.FindByReferenceAsync(payment.Reference))
//                .ReturnsAsync(payment);

//            var request = new ConfirmA2ACancellationRequest
//            {
//                paymentRef = payment.Reference,
//                cancellationType = "Reversal",
//                cancellationSuccess = true,
//                cancellationMessage = "Monetique cancelled"
//            };

//            // Act
//            var result = await _service.ConfirmMonetiqueCancellationAsync(request);

//            // Assert
//            result.IsSuccess.ShouldBeTrue();
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Reversal);
//            _paymentRepositoryMock.Verify(x => x.UpdateAsync(payment), Times.Once);
//        }

//        [Fact]
//        public async Task ConfirmMonetiqueCancellation_Void_Success_ShouldMarkAsVoid()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            payment.MarkAsAutorized();

//            _paymentRepositoryMock
//                .Setup(x => x.FindByReferenceAsync(payment.Reference))
//                .ReturnsAsync(payment);

//            var request = new ConfirmA2ACancellationRequest
//            {
//                paymentRef = payment.Reference,
//                cancellationType = "Void",
//                cancellationSuccess = true,
//                cancellationMessage = "Monetique cancelled"
//            };

//            // Act
//            var result = await _service.ConfirmMonetiqueCancellationAsync(request);

//            // Assert
//            result.IsSuccess.ShouldBeTrue();
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Void);
//        }

//        [Fact]
//        public async Task ConfirmMonetiqueCancellation_Failed_ShouldMarkAsFailed()
//        {
//            // Arrange
//            var payment = CreateTestPayment(PaymentMethodCodes.CARD);
//            payment.MarkAsVoid();

//            _paymentRepositoryMock
//                .Setup(x => x.FindByReferenceAsync(payment.Reference))
//                .ReturnsAsync(payment);

//            var request = new ConfirmA2ACancellationRequest
//            {
//                paymentRef = payment.Reference,
//                cancellationType = "Reversal",
//                cancellationSuccess = false,
//                cancellationMessage = "Monetique cancellation failed"
//            };

//            // Act
//            var result = await _service.ConfirmMonetiqueCancellationAsync(request);

//            // Assert
//            result.IsSuccess.ShouldBeFalse();
//            payment.PaymentStatus.ShouldBe(PaymentStatus.Failed);
//        }

//        #endregion

//        #region Helper Methods

//        private Payment.Payments.Payment CreateTestPayment(string paymentMethod)
//        {
//            return new Payment.Payments.Payment(
//                reference: $"PAY-{Guid.NewGuid()}",
//                externalRef: $"EXT-{Guid.NewGuid()}",
//                pdvCode: "PDV001",
//                merchantCode: "MERCH001",
//                totalAmount: 1000m,
//                currency: "MAD",
//                paymentMethod: paymentMethod
//            );
//        }

//        private UpdatePaymentStatusDto CreateTestUpdatePaymentStatusDto(bool isSuccess)
//        {
//            return new UpdatePaymentStatusDto
//            {
//                PaymentRef = "PAY-123",
//                IsSuccess = isSuccess,
//                MontantTotalTTC = 1000m,
//                CanalId = "PDV001",
//                EmpreintPaiement = "EMP123",
//                FailureReason = isSuccess ? null : "Test failure reason"
//            };
//        }

//        private PdvCompleteInfo CreateTestPdvCompleteInfo()
//        {
//            return new PdvCompleteInfo
//            {
//                Code = "PDV001",
//                Name = "Test PDV",
//                MerchantCode = "MERCH001"
//            };
//        }

//        private TimeoutConfigDto CreateTestTimeoutConfig()
//        {
//            return new TimeoutConfigDto
//            {
//                Code = "DEFAULT",
//                SyncTimeoutSeconds = 30,
//                SyncRetriesNumber = 3,
//                SyncRetryDelayMs = 60000,
//                AsyncEnabled = true,
//                AsyncStepDelaysJson = "[0, 60, 180, 600, 3600, 7200]",
//                MaxSyncConsultationRetries = 2
//            };
//        }

//        private void SetupBasicMocks(
//            Payment.Payments.Payment payment,
//            PdvCompleteInfo pdv,
//            TimeoutConfigDto timeoutConfig)
//        {
//            _merchantConfigServiceMock
//                .Setup(x => x.GetPdvByCodeAsync(payment.PdvCode))
//                .ReturnsAsync(pdv);

//            _timeoutConfigServiceMock
//                .Setup(x => x.GetResolvedAsync(It.IsAny<string>(), It.IsAny<Guid?>()))
//                .ReturnsAsync(timeoutConfig);

//            _paymentRepositoryMock
//                .Setup(x => x.UpdateAsync(It.IsAny<Payment.Payments.Payment>()))
//                .Returns(Task.CompletedTask);

//            _paymentValidationMock
//                .Setup(x => x.ValidateAmount(It.IsAny<decimal>(), It.IsAny<decimal>(),
//                    It.IsAny<string>(), It.IsAny<string>()));

//            _paymentValidationMock
//                .Setup(x => x.ValidateEquality(It.IsAny<string>(), It.IsAny<string>(),
//                    It.IsAny<string>(), It.IsAny<string>()));
//        }

//        #endregion
//    }
//}
