// ---------------------------------------------------------------------------------------------
// The payment-method vocabulary rule (ADR-002), asserted as a full matrix.
//
// PaymentMethodCodeMapper is the only place a code changes vocabulary, so every pair it knows is
// pinned here, and so is every refusal: an unknown or unsupported code throws
// PAYMENT_UNSUPPORTED_PAYMENT_METHOD and never becomes "". Both services' HTTP maps key on that
// code string, which is why its literal value is pinned too.
// ---------------------------------------------------------------------------------------------

using System.Text.RegularExpressions;
using CMIBills.Shared.Payments;
using Shouldly;
using Xunit;
using static CMIBills.Shared.Payments.PaymentMethodVocabulary;

namespace CMIBills.Shared.Tests.Payments
{
    public class PaymentMethodCodeMapperTests
    {
        // ----------------------------------------------------------------------------- Fatourati wire

        [Theory]
        [InlineData(Internal.Card, FatouratiWire.Card)]     // "1" -> "1": the pair that hid the drift
        [InlineData(Internal.Cash, FatouratiWire.Cash)]     // "3" -> "2"
        [InlineData(Internal.Cheque, FatouratiWire.Cheque)] // "4" -> "4"
        public void ToFatouratiWire_TranslatesEveryMethodFatouratiAccepts(string internalCode, string wire)
        {
            PaymentMethodCodeMapper.ToFatouratiWire(internalCode).ShouldBe(wire);
        }

        [Fact]
        public void ToFatouratiWire_CardIsTheOnlyCodeThatIsIdenticalInBothVocabularies()
        {
            // Documented on purpose: card-only test campaigns cannot detect a vocabulary mix-up.
            Internal.Card.ShouldBe(FatouratiWire.Card);
            Internal.Cash.ShouldNotBe(FatouratiWire.Cash);
        }

        [Theory]
        [InlineData(Internal.Fatourati)] // QR never goes to the Fatourati SOAP API — a contract error here
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        [InlineData("0")]
        [InlineData("5")]
        [InlineData("9")]
        [InlineData(" 1")]           // internal codes are exact: no trimming
        [InlineData("TPE")]          // an aggregator mode is not an internal code
        [InlineData("PAYMENT_CARD")] // nor is an aggregator method name
        public void ToFatouratiWire_RefusesEverythingElse_LoudlyAndWithTheValue(string? code)
        {
            var ex = Should.Throw<UnsupportedPaymentMethodException>(() => PaymentMethodCodeMapper.ToFatouratiWire(code));

            ex.Code.ShouldBe(UnsupportedPaymentMethodException.ErrorCode);
            ex.PaymentMethod.ShouldBe(code);
            ex.Data["PaymentMethod"].ShouldBe(code ?? string.Empty);
        }

        [Fact]
        public void ToFatouratiWire_NeverReturnsAnEmptyString()
        {
            // The former mapper answered "" for anything it did not know; that value went on the wire.
            foreach (var code in Internal.All)
            {
                if (code == Internal.Fatourati)
                {
                    continue;
                }

                PaymentMethodCodeMapper.ToFatouratiWire(code).ShouldNotBeNullOrWhiteSpace();
            }
        }

        // ----------------------------------------------------------------------------- aggregator mode

        [Theory]
        [InlineData(Internal.Card, AggregatorMode.Tpe)]
        [InlineData(Internal.Cash, AggregatorMode.Cash)]
        [InlineData(Internal.Fatourati, AggregatorMode.External)]
        [InlineData(Internal.Cheque, AggregatorMode.External)] // moved unchanged; business review tracked separately
        public void ToAggregatorMode_KeepsThePairsThePaymentServiceHadAlways(string internalCode, string mode)
        {
            PaymentMethodCodeMapper.ToAggregatorMode(internalCode).ShouldBe(mode);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("5")]
        [InlineData("CASH")]
        public void ToAggregatorMode_RefusesUnknownCodes(string? code)
        {
            Should.Throw<UnsupportedPaymentMethodException>(() => PaymentMethodCodeMapper.ToAggregatorMode(code))
                .Code.ShouldBe(UnsupportedPaymentMethodException.ErrorCode);
        }

        // ----------------------------------------------------------------------------- aggregator method

        [Theory]
        [InlineData("PAYMENT_CARD", Internal.Card)]
        [InlineData("payment_card", Internal.Card)]
        [InlineData("  PAYMENT_CARD  ", Internal.Card)]
        [InlineData("QR_CODE_FATOURATI", Internal.Fatourati)]
        [InlineData("qr_code_fatourati", Internal.Fatourati)]
        public void FromAggregatorMethod_MapsTheTwoNamesTheAggregatorSends(string external, string internalCode)
        {
            PaymentMethodCodeMapper.FromAggregatorMethod(external).ShouldBe(internalCode);
        }

        [Theory]
        [InlineData("1", "1")]
        [InlineData(" 3 ", "3")]
        [InlineData("4", "4")]
        [InlineData("CHEQUE", "CHEQUE")] // unknown passes through; the caller's enabled-methods check decides
        public void FromAggregatorMethod_PassesAnythingElseThroughTrimmed(string external, string expected)
        {
            PaymentMethodCodeMapper.FromAggregatorMethod(external).ShouldBe(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void FromAggregatorMethod_TreatsBlankAsAbsent(string? external)
        {
            PaymentMethodCodeMapper.FromAggregatorMethod(external).ShouldBeNull();
        }

        // ----------------------------------------------------------------------------- internal vocabulary

        [Theory]
        [InlineData("1", true)]
        [InlineData("2", true)]
        [InlineData("3", true)]
        [InlineData("4", true)]
        [InlineData("0", false)]
        [InlineData("5", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        [InlineData(" 1", false)]
        [InlineData("1 ", false)]
        public void IsKnownInternal_IsAnExactMatchOnTheFourCodes(string? code, bool known)
        {
            PaymentMethodCodeMapper.IsKnownInternal(code).ShouldBe(known);
        }

        [Fact]
        public void EnsureKnownInternal_ReturnsTheCodeOrThrows()
        {
            foreach (var code in Internal.All)
            {
                PaymentMethodCodeMapper.EnsureKnownInternal(code).ShouldBe(code);
            }

            Should.Throw<UnsupportedPaymentMethodException>(() => PaymentMethodCodeMapper.EnsureKnownInternal("7"))
                .PaymentMethod.ShouldBe("7");
        }

        [Fact]
        public void Internal_All_IsExactlyTheFourCodes_AndTheDtoPatternAcceptsExactlyThose()
        {
            Internal.All.ShouldBe(new[] { "1", "2", "3", "4" });

            var pattern = new Regex(Internal.Pattern);
            foreach (var code in Internal.All)
            {
                pattern.IsMatch(code).ShouldBeTrue($"{code} must satisfy the DTO pattern");
            }

            foreach (var rejected in new[] { "0", "5", "12", "", " 1", "a" })
            {
                pattern.IsMatch(rejected).ShouldBeFalse($"'{rejected}' must not satisfy the DTO pattern");
            }
        }

        // ----------------------------------------------------------------------------- the error code

        [Fact]
        public void TheErrorCode_IsTheLiteralBothServicesMapToHttp400()
        {
            // Payment.Contracts cannot reference this package, so it repeats the literal; its own drift
            // test compares the two. This pins the source of truth.
            UnsupportedPaymentMethodException.ErrorCode.ShouldBe("PAYMENT_UNSUPPORTED_PAYMENT_METHOD");
        }

        [Fact]
        public void TheException_NeverPutsTheOffendingValueInTheMessage()
        {
            // The MC F-54 envelope drops messages; the Payment flatten envelope shows them. Either way a
            // client-supplied value must not be echoed back in prose.
            var ex = new UnsupportedPaymentMethodException("<script>");

            ex.Message.ShouldNotContain("<script>");
            ex.Data["PaymentMethod"].ShouldBe("<script>");
        }
    }
}
