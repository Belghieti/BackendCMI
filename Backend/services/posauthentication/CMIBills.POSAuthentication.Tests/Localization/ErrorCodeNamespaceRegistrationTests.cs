// The registered exception-localization namespace must match the prefix the error codes actually use.
//
// ABP localizes a BusinessException by taking the segment of the error code BEFORE THE FIRST COLON
// and looking it up in AbpExceptionLocalizationOptions. This service registered "POSAuthentication"
// while every code it declares is prefixed "POSAuth:", so the mapping never matched and, under
// SendExceptionsDetailsToClients=false, ~30 codes had their message replaced by the generic string.
//
// A whole service was silently un-localized by one token, and nothing failed. This test is what
// makes that loud: it derives the expected prefix FROM THE CODES rather than restating it, so
// renaming either side without the other goes red.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Localization
{
    public class ErrorCodeNamespaceRegistrationTests
    {
        private static string RepoFile(params string[] parts)
        {
            var relative = Path.Combine(parts);

            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, relative)))
            {
                dir = dir.Parent;
            }

            dir.ShouldNotBeNull($"could not find {relative} above the test binary");
            return Path.Combine(dir!.FullName, relative);
        }

        private static string ContractsModuleSource() => File.ReadAllText(RepoFile(
            "services", "posauthentication", "CMIBills.POSAuthentication.Contracts",
            "CMIBillsPOSAuthenticationContractsModule.cs"));

        /// <summary>
        /// Every colon-namespaced code this service declares, reduced to the segment ABP actually
        /// matches on — everything before the first colon.
        /// </summary>
        private static string[] DeclaredCodePrefixes()
        {
            var codes = typeof(Terminals.TerminalHostingErrorCodes).Assembly
                .GetTypes()
                .Where(t => t.IsClass && t.IsAbstract && t.IsSealed)          // static classes
                .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string?)f.GetRawConstantValue())
                .Where(v => !string.IsNullOrEmpty(v) && v!.Contains(':'))
                .Select(v => v!.Split(':')[0])
                .Distinct()
                .OrderBy(v => v)
                .ToArray();

            return codes;
        }

        [Fact]
        public void TheRegisteredNamespace_MatchesThePrefixTheCodesActuallyUse()
        {
            var prefixes = DeclaredCodePrefixes();

            prefixes.ShouldNotBeEmpty(
                "no colon-namespaced error codes were found — this gate has stopped testing anything");

            prefixes.Length.ShouldBe(1,
                $"this service declares codes under more than one namespace ({string.Join(", ", prefixes)}); " +
                "MapCodeNamespace registers one, so the others would be silently un-localized");

            var registered = Regex.Match(
                ContractsModuleSource(),
                @"MapCodeNamespace\(\s*""(?<ns>[^""]+)""");

            registered.Success.ShouldBeTrue("MapCodeNamespace registration not found in the contracts module");

            registered.Groups["ns"].Value.ShouldBe(prefixes[0],
                "the registered exception-localization namespace must equal the segment before the first " +
                "colon in the error codes, or ABP never matches and every message is replaced by the " +
                "generic string under SendExceptionsDetailsToClients=false");
        }

        /// <summary>
        /// The registration is only half the mechanism: a matched namespace still needs the code itself
        /// present as a key in the resource file. Spot-checks that the two halves agree for the codes
        /// that exist, rather than asserting a count that would churn.
        /// </summary>
        [Fact]
        public void EveryDeclaredColonCode_HasALocalizationEntry()
        {
            var json = File.ReadAllText(RepoFile(
                "services", "posauthentication", "CMIBills.POSAuthentication.Contracts",
                "Localization", "POSAuthentication", "en.json"));

            var missing = typeof(Terminals.TerminalHostingErrorCodes).Assembly
                .GetTypes()
                .Where(t => t.IsClass && t.IsAbstract && t.IsSealed)
                .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string?)f.GetRawConstantValue())
                .Where(v => !string.IsNullOrEmpty(v) && v!.Contains(':'))
                .Distinct()
                .Where(code => !json.Contains($"\"{code}\""))
                .OrderBy(c => c)
                .ToList();

            missing.ShouldBeEmpty(
                $"these codes are namespaced correctly but have no en.json entry, so they still render " +
                $"the generic message: {string.Join(", ", missing)}");
        }
    }
}
