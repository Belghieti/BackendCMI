// ---------------------------------------------------------------------------------------------
// The HTTP status contract of the key endpoints, asserted rather than deployed.
//
// POSAuthentication had no mapping table before this change, so every business code it raised
// answered ABP's default 403 (DefaultHttpExceptionStatusCodeFinder, Volo.Abp.AspNetCore 9.2.0).
// The module feeds POSAuthenticationErrorHttpStatusCodes.Map into AbpExceptionHttpStatusCodeOptions
// verbatim, so what is asserted here is what a client gets.
//
// Absence is asserted as deliberately as presence: a code left out still answers 403, which stays
// correct for a genuine authorization verdict and wrong for anything the caller could fix.
// ---------------------------------------------------------------------------------------------

using System.Net;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class POSAuthenticationErrorHttpStatusMapTests
    {
        [Theory]
        // The confirmation key sent to reset-public-key is not the one on file. A conflict with stored
        // state — and the status the anonymous enrolment path has always answered for this same code,
        // so the authenticated paths now agree with it instead of contradicting it.
        [InlineData("TERMINAL_PUBLIC_KEY_MISMATCH", HttpStatusCode.Conflict)]
        // A hosted row holds no key pair: the caller addressed the wrong terminal and can fix it by
        // addressing the host. 400, not 403.
        [InlineData(TerminalHostingErrorCodes.HostedTerminalHasNoKeyPair, HttpStatusCode.BadRequest)]
        public void MappedCodes_AnswerTheStatusTheContractPromises(string code, HttpStatusCode expected)
        {
            POSAuthenticationErrorHttpStatusCodes.Map.ContainsKey(code).ShouldBeTrue(
                $"{code} is absent from the map, so it answers ABP's default 403.");

            POSAuthenticationErrorHttpStatusCodes.Map[code].ShouldBe(expected);
        }

        /// <summary>
        /// The reason the mismatch had to be mapped at all: a back office must be able to tell
        /// "you may not do this" from "that is not the key on file". If this ever collapses back to
        /// 403 the two become the same response and the operator is told to ask their administrator
        /// about a typo.
        /// </summary>
        [Fact]
        public void A_wrong_confirmation_key_does_not_answer_like_an_authorization_failure()
        {
            POSAuthenticationErrorHttpStatusCodes.Map["TERMINAL_PUBLIC_KEY_MISMATCH"]
                .ShouldNotBe(HttpStatusCode.Forbidden);
        }
    }
}
