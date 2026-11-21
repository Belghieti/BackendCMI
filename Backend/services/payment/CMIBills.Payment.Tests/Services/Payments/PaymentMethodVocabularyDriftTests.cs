// ---------------------------------------------------------------------------------------------
// Payment.Contracts cannot reference B3G.CMIBills.Shared, so it repeats three literals from the shared
// payment-method vocabulary (ADR-002): the four internal codes, the DTO validation pattern, and the
// PAYMENT_UNSUPPORTED_PAYMENT_METHOD error code. These tests are the contract that they never drift —
// the drift they guard against is exactly how three modeID conventions came to coexist.
// ---------------------------------------------------------------------------------------------

using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Shared.Payments;
using Shouldly;
using Xunit;
// An alias rather than `using static`: an `Internal` namespace exists in this service's namespace tree and
// would shadow the nested vocabulary class.
using InternalCodes = CMIBills.Shared.Payments.PaymentMethodVocabulary.Internal;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class PaymentMethodVocabularyDriftTests
    {
        [Fact]
        public void TheInternalCodes_AreTheSharedVocabulary()
        {
            PaymentMethodCodes.CARD.ShouldBe(InternalCodes.Card);
            PaymentMethodCodes.FATOURATI.ShouldBe(InternalCodes.Fatourati);
            PaymentMethodCodes.CASH.ShouldBe(InternalCodes.Cash);
            PaymentMethodCodes.CHEQUE.ShouldBe(InternalCodes.Cheque);
            PaymentMethodCodes.Pattern.ShouldBe(InternalCodes.Pattern);
        }

        [Fact]
        public void TheUnsupportedMethodErrorCode_IsTheSharedExceptionsCode()
        {
            PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD.ShouldBe(UnsupportedPaymentMethodException.ErrorCode);
        }

        [Theory]
        [InlineData(typeof(GetFatouratiImpayesRequest))]
        [InlineData(typeof(CreatePaymentRequest))]
        [InlineData(typeof(DeclarePaymentRequest))]
        public void TheTpeRequestDtos_ValidatePaymentModeAgainstTheInternalPattern(Type dto)
        {
            var attribute = dto.GetProperty("PaymentMode")!.GetCustomAttribute<RegularExpressionAttribute>();

            attribute.ShouldNotBeNull($"{dto.Name}.PaymentMode has no [RegularExpression]");
            attribute!.Pattern.ShouldBe(InternalCodes.Pattern);

            foreach (var code in InternalCodes.All)
            {
                attribute.IsValid(code).ShouldBeTrue($"{dto.Name} must accept internal code {code}");
            }

            attribute.IsValid("5").ShouldBeFalse();
            attribute.IsValid("PAYMENT_CARD").ShouldBeFalse(); // an aggregator name is not a TPE code
            attribute.IsValid("EXTRACTIVE").ShouldBeFalse();   // a payment MODE is not a payment METHOD
        }
    }
}
