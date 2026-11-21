// COVERAGE GATE: every payment entry point that accepts a bill code applies the entitlement check.
//
// The first cut of this change wired the push and declarative flows and silently missed both
// EXTRACTIVE paths - a rule enforceable on two flows and bypassable on the third, which is no rule at
// all. The live survey had already found 20 extractive payments a strict check would refuse, so the
// gap was real rather than theoretical.
//
// This test exists so that gap cannot reopen. It reads the DTOs, not a hand-written list: add a new
// payment request carrying a bill code and this goes red until its flow calls the check.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CMIBills.Payment.Payments;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class BillEntitlementCoverageTests
    {
        /// <summary>
        /// A request DTO "carries a bill" when it has a property naming one. Both spellings are in
        /// use: the aggregator push speaks French (<c>CreanceId</c>), the TPE flows speak English
        /// (<c>BillCode</c>), and the same entitlement question applies to both.
        /// </summary>
        private static readonly string[] BillCodeProperties = { "BillCode", "CreanceId" };

        /// <summary>
        /// Entry points that take a bill code but must NOT be gated, with the reason. Anything here is
        /// a deliberate exemption and has to stay justified - an empty reason is not allowed.
        /// </summary>
        private static readonly Dictionary<string, string> Exempt = new()
        {
            ["CancelPaymentAsync"] =
                "Cancellation UNDOES a payment that already happened, so entitlement was already " +
                "decided when it was created. Gating it would trap money: a payment taken before this " +
                "rule existed, or under a bill group that has since changed, could never be cancelled " +
                "- strictly worse than allowing the cancel. The caller is already scoped to its own " +
                "box, and further narrowed by token ref, PDV and creancier.",
        };

        private static string SourceFile()
        {
            // Walk up from the test binary looking for the TARGET FILE, not for a "services" folder:
            // the test project has its own Services directory and Windows paths are case-insensitive,
            // so anchoring on the folder name stops one level too early and silently builds a path
            // that does not exist.
            var relative = Path.Combine("services", "payment", "CMIBills.Payment",
                "Services", "Payments", "PaymentsAppService.Extended.cs");

            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, relative)))
            {
                dir = dir.Parent;
            }

            dir.ShouldNotBeNull(
                $"could not find {relative} above the test binary - the gate cannot read the source it checks");

            return Path.Combine(dir!.FullName, relative);
        }

        [Fact]
        public void EveryPaymentRequestCarryingABillCode_HasAFlowThatChecksEntitlement()
        {
            var requestTypes = typeof(PaymentsAppService).Assembly
                .GetTypes()
                .Concat(AppDomain.CurrentDomain.GetAssemblies()
                    .Where(a => a.GetName().Name == "CMIBills.Payment.Contracts")
                    .SelectMany(a => a.GetTypes()))
                .Distinct()
                .Where(t => t.IsClass && !t.IsAbstract)
                .Where(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                             .Any(p => BillCodeProperties.Contains(p.Name)))
                .Select(t => t.Name)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            requestTypes.ShouldNotBeEmpty(
                "no bill-carrying request DTO was found at all - this gate has stopped testing anything");

            // Which of those are actually accepted by a public entry point on the app service?
            var entryPoints = typeof(PaymentsAppService)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetParameters()
                             .Any(p => requestTypes.Contains(p.ParameterType.Name)))
                .Select(m => m.Name)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            entryPoints.ShouldNotBeEmpty(
                "no entry point takes a bill-carrying request - the gate is not reaching the app service");

            var source = File.ReadAllText(SourceFile());

            var ungated = new List<string>();
            foreach (var entry in entryPoints.Where(e => !Exempt.ContainsKey(e)))
            {
                if (!MethodBodyCalls(source, entry, "EnforceBillEntitlementAsync"))
                {
                    ungated.Add(entry);
                }
            }

            ungated.ShouldBeEmpty(
                $"these payment entry points accept a bill code but never check entitlement: " +
                $"{string.Join(", ", ungated)}. Either call EnforceBillEntitlementAsync, or add the " +
                $"method to Exempt with the reason it must not be gated.");
        }

        /// <summary>
        /// Does this method's body call that helper? Brace-matched from the signature rather than a
        /// fixed line window: a window is how a neighbouring method's call gets miscounted as this
        /// one's, which makes an ungated path look covered.
        /// </summary>
        private static bool MethodBodyCalls(string source, string methodName, string call)
        {
            // Anchor on the DECLARATION, not on the first appearance of the name: a bare "Name(" also
            // matches call sites and <see cref="..."/> doc references, and brace-matching from one of
            // those reads a neighbouring method's body - which reports a gated flow as ungated.
            var signature = new Regex(
                @"public\s+(?:virtual\s+)?async\s+Task[^\r\n]*?\b" + Regex.Escape(methodName) + @"\s*\(",
                RegexOptions.Compiled);

            var match = signature.Match(source);
            if (!match.Success)
            {
                return false;
            }

            var open = source.IndexOf('{', match.Index);
            if (open < 0)
            {
                return false;
            }

            var depth = 0;
            for (var i = open; i < source.Length; i++)
            {
                if (source[i] == '{') depth++;
                else if (source[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return source.Substring(open, i - open).Contains(call);
                    }
                }
            }

            return false;
        }
    }
}
