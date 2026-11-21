// Every error code must have a message written for it, in every shipped language.
//
// This exists because the gap keeps recurring and is invisible until a device hits it. Adding a code
// is one line; the two things that make it USEFUL - a status-map row and a localization entry - live
// in other files, and skipping either produces a refusal that is technically correct and practically
// useless. PAYMENT_BILL_NOT_ENTITLED shipped without an entry. So did PAYMENT_USER_AUTH_REQUIRED and
// PAYMENT_TERMINAL_SESSION_EXPIRED, and that was caught on the LIVE stack rather than here - the
// refusal arrived with the right code and "An internal error occurred during your request!".
//
// Reading the JSON out of the assembly's embedded resource rather than through IStringLocalizer is
// deliberate: this test project's host is minimal and registers no CMIBills localization resource, so
// a localizer here would report every key missing and prove nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class ErrorMessageCoverageTests
    {
        /// <summary>Every PAYMENT_* constant declared on <see cref="PaymentErrorCodes"/>.</summary>
        private static IReadOnlyCollection<string> DeclaredCodes() =>
            typeof(PaymentErrorCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()!)
                .ToList();

        /// <summary>The keys actually shipped in one locale's embedded resource.</summary>
        private static HashSet<string> ShippedKeys(string culture)
        {
            var assembly = typeof(PaymentErrorCodes).Assembly;

            var name = assembly.GetManifestResourceNames()
                .SingleOrDefault(n => n.EndsWith($"Localization.Payment.{culture}.json", StringComparison.Ordinal));

            name.ShouldNotBeNull(
                $"no embedded Localization/Payment/{culture}.json in {assembly.GetName().Name} - " +
                "the file is missing, or the csproj stopped embedding it, and every message in that " +
                "language silently became the generic string");

            using var stream = assembly.GetManifestResourceStream(name!)!;
            using var doc = JsonDocument.Parse(new StreamReader(stream).ReadToEnd());

            var texts = doc.RootElement.EnumerateObject()
                .First(p => p.Name.Equals("texts", StringComparison.OrdinalIgnoreCase)).Value;

            return texts.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        }

        /// <summary>
        /// English is the fallback every other language degrades to, so a code missing here has no
        /// message anywhere.
        /// </summary>
        [Fact]
        public void EveryDeclaredCode_HasAnEnglishMessage()
        {
            var shipped = ShippedKeys("en");

            var missing = DeclaredCodes().Where(c => !shipped.Contains(c)).OrderBy(c => c).ToList();

            string.Join("\n  ", missing).ShouldBeEmpty(
                "these codes have no entry in Localization/Payment/en.json, so a client refused with " +
                "one is told \"An internal error occurred during your request!\" and cannot act:\n  " +
                string.Join("\n  ", missing));
        }

        /// <summary>
        /// French and Arabic are what a counter in Morocco actually reads. A code translated in none
        /// of them is a code whose message was written for developers only.
        /// </summary>
        [Theory]
        [InlineData("fr")]
        [InlineData("ar")]
        public void EveryCodeThatCanRefuseAPayment_IsTranslated(string culture)
        {
            var shipped = ShippedKeys(culture);

            // Scoped to the codes a TERMINAL can actually be refused with - the ones whose text is
            // read aloud at a counter. The full 58 include internal and back-office conditions whose
            // audience is an operator console, and demanding Arabic for those would make this test
            // noise that gets suppressed rather than a signal that gets fixed.
            var terminalFacing = new[]
            {
                PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED,
                PaymentErrorCodes.PAYMENT_USER_AUTH_REQUIRED,
                PaymentErrorCodes.PAYMENT_TERMINAL_SESSION_EXPIRED,
                PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED,
                PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD,
                PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE,
                PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH,
            };

            var missing = terminalFacing.Where(c => !shipped.Contains(c)).OrderBy(c => c).ToList();

            string.Join("\n  ", missing).ShouldBeEmpty(
                $"these terminal-facing codes have no {culture} entry, so the person at the counter " +
                $"reads English or nothing:\n  " + string.Join("\n  ", missing));
        }

        /// <summary>
        /// The other half of "a new code is inert". A code with no status-map row answers ABP's
        /// default 403, which for an auth refusal means a device reads "forbidden" where the truth is
        /// "sign in". Only asserts the codes whose status is load-bearing, not all 58.
        /// </summary>
        [Fact]
        public void TheAuthRefusals_AllAnswerTheSameStatus()
        {
            var map = typeof(PaymentErrorHttpStatusCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => f.GetValue(null))
                .OfType<IReadOnlyDictionary<string, System.Net.HttpStatusCode>>()
                .First();

            foreach (var code in new[]
                     {
                         PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED,
                         PaymentErrorCodes.PAYMENT_USER_AUTH_REQUIRED,
                         PaymentErrorCodes.PAYMENT_TERMINAL_SESSION_EXPIRED,
                     })
            {
                map.ContainsKey(code).ShouldBeTrue(
                    $"{code} has no status-map row, so it answers ABP's default 403 instead of 401 - " +
                    "the refinement is only additive while all three share one status");

                map[code].ShouldBe(System.Net.HttpStatusCode.Unauthorized, code);
            }
        }
    }
}
