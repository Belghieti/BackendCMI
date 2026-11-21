// The extractive controller's whitelist and the HTTP status map must agree.
//
// ExtractiveBillFlowController wraps each endpoint in a blanket `catch (Exception)` that returns
// `400 { error = <message> }`. A BusinessException therefore reaches the client with its real code
// and its mapped status ONLY if MustReachTheClientWithItsCode admits it; otherwise the catch-all
// overwrites both.
//
// So a code can be given a careful status in PaymentErrorHttpStatusCodes and still arrive as 400.
// That was live on four codes: a Fatourati timeout (504), a directory outage (503), a directory
// rejection (500) and the new entitlement refusal (403). For a terminal the difference is not
// cosmetic - 400 means "your request was wrong", so it does not retry a timeout it should retry,
// and it reports a payload error to the counter when the upstream was simply down.
//
// This test derives both sets by reflection rather than restating them, so it fails on the NEXT
// code that picks a non-400 status without being admitted, not just on the four already fixed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using CMIBills.Payment.Controllers;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Controllers
{
    public class ExtractiveErrorContractTests
    {
        private static bool IsAdmitted(string code)
        {
            var method = typeof(ExtractiveBillFlowController).GetMethod(
                "MustReachTheClientWithItsCode",
                BindingFlags.NonPublic | BindingFlags.Static);

            method.ShouldNotBeNull(
                "MustReachTheClientWithItsCode was renamed or removed - if the catch-all changed " +
                "shape, this whole invariant needs rethinking rather than the test deleting");

            return (bool)method!.Invoke(null, new object?[] { code })!;
        }

        /// <summary>
        /// Reads the real map out of the contracts assembly. Whatever member holds it, it is the
        /// only code -> status dictionary on the type, so this does not bind to its name.
        /// </summary>
        private static IReadOnlyDictionary<string, HttpStatusCode> StatusMap()
        {
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            var type = typeof(PaymentErrorHttpStatusCodes);

            static bool IsMap(System.Type t) =>
                typeof(IReadOnlyDictionary<string, HttpStatusCode>).IsAssignableFrom(t)
                || typeof(IDictionary<string, HttpStatusCode>).IsAssignableFrom(t);

            var value = type.GetFields(Any).Where(f => IsMap(f.FieldType)).Select(f => f.GetValue(null))
                .Concat(type.GetProperties(Any).Where(p => IsMap(p.PropertyType)).Select(p => p.GetValue(null)))
                .FirstOrDefault(v => v is not null);

            value.ShouldNotBeNull("no code -> HttpStatusCode map found on PaymentErrorHttpStatusCodes");

            return value is IReadOnlyDictionary<string, HttpStatusCode> ro
                ? ro
                : ((IDictionary<string, HttpStatusCode>)value!).ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        /// <summary>
        /// The codes the extractive flows can actually raise.
        ///
        /// <para>
        /// The status map covers THREE families - PaymentErrorCodes, RefundDomainErrorCodes and
        /// ReconciliationDomainErrorCodes - but this controller calls only GetFatouratiImpaysAsync,
        /// CreatePaymentAsync and GetEnabledMethodsByActorIdAsync, so a refund or reconciliation
        /// code never passes through its catch-all. Scoping to this family keeps the test about a
        /// real client-facing lie rather than failing on codes that cannot reach the liar; the
        /// companion test below is what keeps that reasoning true.
        /// </para>
        /// </summary>
        private static HashSet<string> ExtractiveFamily() =>
            typeof(PaymentErrorCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()!)
                .ToHashSet();

        /// <summary>
        /// THE INVARIANT. Choosing a non-400 status is a statement about what the client should do;
        /// the catch-all silently retracts it unless the code is admitted.
        /// </summary>
        [Fact]
        public void EveryCodeWithADeliberateNon400Status_ReachesTheClientWithItsCode()
        {
            var family = ExtractiveFamily();

            var betrayed = StatusMap()
                .Where(kv => family.Contains(kv.Key))
                .Where(kv => kv.Value != HttpStatusCode.BadRequest)
                .Where(kv => !IsAdmitted(kv.Key))
                .Select(kv => $"{kv.Key} -> {(int)kv.Value} {kv.Value}")
                .OrderBy(x => x)
                .ToList();

            betrayed.ShouldBeEmpty(
                "these codes are mapped to a non-400 status that the extractive controller's " +
                "catch-all overwrites with 400, so the map is a lie for them. Add each to " +
                "MustReachTheClientWithItsCode, or map it to 400 and mean it:\n  " +
                string.Join("\n  ", betrayed));
        }

        /// <summary>
        /// The refusal this session added is the reason the gap was found. Pinned by name so the
        /// entitlement intent cannot regress even if the derived test above is ever relaxed.
        /// </summary>
        [Fact]
        public void TheEntitlementRefusal_ReachesTheClientAsA403WithItsCode()
        {
            StatusMap()[PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED].ShouldBe(HttpStatusCode.Forbidden);

            IsAdmitted(PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED).ShouldBeTrue(
                "otherwise a terminal reads the refusal as a malformed request");
        }

        /// <summary>
        /// A timeout is the case where flattening does real operational damage: the terminal treats
        /// 400 as "do not retry", so a payment that merely timed out upstream is abandoned.
        /// </summary>
        [Fact]
        public void AFatouratiTimeout_ReachesTheClientAsA504NotA400()
        {
            StatusMap()[PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE].ShouldBe(HttpStatusCode.GatewayTimeout);

            IsAdmitted(PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE).ShouldBeTrue();
        }

        /// <summary>
        /// The test above is scoped to one controller because, today, ExtractiveBillFlowController is
        /// the ONLY payment controller that swallows exceptions into a blanket 400. That is what
        /// makes it safe to ignore the refund and reconciliation families there.
        ///
        /// <para>
        /// If a second controller ever grows a blanket catch, that reasoning silently stops holding
        /// and a whole family of carefully-mapped statuses starts arriving as 400 with no test
        /// noticing. So pin the premise, not just the conclusion: this fails on the controller that
        /// adds one, and points at the whitelist it now also needs.
        /// </para>
        /// </summary>
        [Fact]
        public void OnlyTheExtractiveController_FlattensExceptionsIntoABlanket400()
        {
            var controllers = Path.Combine("services", "payment", "CMIBills.Payment", "Controllers");

            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, controllers)))
            {
                dir = dir.Parent;
            }

            dir.ShouldNotBeNull("could not locate the Controllers folder from the test output path");

            var flatteners = Directory
                .EnumerateFiles(Path.Combine(dir!.FullName, controllers), "*.cs")
                .Where(f => File.ReadAllText(f).Contains("catch (Exception"))
                .Select(Path.GetFileName)
                .OrderBy(x => x)
                .ToList();

            // Joined into one string because Shouldly's collection ShouldBe takes a Case, not a
            // message, and the message is the whole value of this test.
            string.Join(", ", flatteners).ShouldBe(
                "ExtractiveBillFlowController.cs",
                "a controller gained (or lost) a blanket `catch (Exception)`. A new one needs its " +
                "own MustReachTheClientWithItsCode whitelist, and this test's scoping - which " +
                "assumes refund and reconciliation codes never meet a catch-all - must be revisited");
        }
    }
}
