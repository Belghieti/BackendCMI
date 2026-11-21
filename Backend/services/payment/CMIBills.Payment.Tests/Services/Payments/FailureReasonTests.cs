using System;
using System.Text.Json;
using CMIBills.Payment.Enums.Payments;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    /// <summary>
    /// Payment.AppendFailureReason: the field CMI's "reason" lands in. It is surfaced in payment
    /// lists and on receipts, so it must not grow without bound or repeat itself.
    /// </summary>
    public class FailureReasonTests
    {
        private static Payment.Payments.Payment NewPayment(string? failureReason = null)
        {
            return new Payment.Payments.Payment(
                id: Guid.NewGuid(),
                reference: "REF-1",
                totalAmount: 100m,
                paymentStatus: PaymentStatus.Completed,
                failureReason: failureReason);
        }

        [Fact]
        public void Append_ShouldSetTheFirstReason()
        {
            var payment = NewPayment();

            payment.AppendFailureReason("first");

            payment.FailureReason.ShouldBe("first");
        }

        [Fact]
        public void Append_ShouldPreserveExistingText_NeverOverwrite()
        {
            var payment = NewPayment("existing");

            payment.AppendFailureReason("added");

            payment.FailureReason.ShouldBe("existing | added");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Append_BlankReason_ShouldBeANoOp(string? reason)
        {
            var payment = NewPayment("existing");

            payment.AppendFailureReason(reason);

            payment.FailureReason.ShouldBe("existing");
        }

        [Fact]
        public void Append_SameReasonTwice_ShouldNotDoubleAppend()
        {
            // The same payment can appear in two remises, and a refund progressing
            // PENDING -> SUCCESS carries the same reason twice.
            var payment = NewPayment();

            payment.AppendFailureReason("duplicate");
            payment.AppendFailureReason("duplicate");

            payment.FailureReason.ShouldBe("duplicate");
        }

        [Fact]
        public void Append_RepeatOfTheLastSegment_ShouldBeSkipped()
        {
            var payment = NewPayment();

            payment.AppendFailureReason("A");
            payment.AppendFailureReason("B");
            payment.AppendFailureReason("B");

            payment.FailureReason.ShouldBe("A | B");
        }

        [Fact]
        public void Append_ReasonContainingTheSeparator_ShouldStillDeduplicate()
        {
            // A reason may itself contain " | ". Comparing only the text after the last separator
            // would never match it, and it would be re-appended on every delivery.
            var payment = NewPayment();

            payment.AppendFailureReason("A | B");
            payment.AppendFailureReason("A | B");

            payment.FailureReason.ShouldBe("A | B");

            payment.AppendFailureReason("C");
            payment.AppendFailureReason("C");

            payment.FailureReason.ShouldBe("A | B | C");
        }

        [Fact]
        public void Append_ShouldCapTheAccumulatedText()
        {
            var payment = NewPayment();

            for (var i = 0; i < 500; i++)
            {
                payment.AppendFailureReason($"reason-number-{i}");
            }

            payment.FailureReason!.Length.ShouldBeLessThanOrEqualTo(
                Payment.Payments.Payment.FailureReasonMaxLength);
        }

        [Fact]
        public void Append_ShouldKeepTheMostRecentTextWhenCapping()
        {
            var payment = NewPayment();

            for (var i = 0; i < 500; i++)
            {
                payment.AppendFailureReason($"reason-number-{i}");
            }

            payment.FailureReason.ShouldEndWith("reason-number-499");
        }

        [Fact]
        public void Append_ShouldNotSplitASurrogatePair_WhenCapping()
        {
            // A non-BMP character is two UTF-16 code units. Cutting between them leaves a lone
            // surrogate, which is not valid text and serializes to U+FFFD.
            var payment = NewPayment();
            var nonBmp = char.ConvertFromUtf32(0x1D11E); // musical symbol G clef

            for (var i = 0; i < 500; i++)
            {
                payment.AppendFailureReason($"seg{i}{nonBmp}{nonBmp}{nonBmp}");
            }

            var reason = payment.FailureReason!;

            reason.Length.ShouldBeLessThanOrEqualTo(Payment.Payments.Payment.FailureReasonMaxLength);
            HasLoneSurrogate(reason).ShouldBeFalse();
            JsonSerializer.Serialize(reason).ShouldNotContain('�');
        }

        private static bool HasLoneSurrogate(string value)
        {
            for (var i = 0; i < value.Length; i++)
            {
                if (char.IsHighSurrogate(value[i]))
                {
                    if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))
                    {
                        return true;
                    }

                    i++;
                }
                else if (char.IsLowSurrogate(value[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
