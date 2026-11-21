using System.Collections.Generic;
using System.Net;

namespace CMIBills.POSAuthentication;

/// <summary>
/// The HTTP status every back-office key operation answers with, in one place.
///
/// <para>
/// <b>Why this file now exists.</b> POSAuthentication had no mapping table at all, so every
/// <c>IBusinessException</c> it raised answered <c>403 Forbidden</c> — ABP's default for an unmapped
/// business code (<c>DefaultHttpExceptionStatusCodeFinder</c>, Volo.Abp.AspNetCore 9.2.0). On the key
/// endpoints that is actively misleading: a back office cannot tell "your account lacks
/// <c>Terminals.Edit</c>, or the terminal is outside your scope" from "the key you pasted is not the
/// one on file". Those need different words in front of an operator — one is <i>ask your
/// administrator</i>, the other is <i>check the terminal</i> — and 403 says the first while meaning
/// the second.
/// </para>
///
/// <para>
/// The statuses below are not invented here. <c>TPEAuthenticationController</c> already answers
/// <c>409 Conflict</c> for <c>TERMINAL_PUBLIC_KEY_MISMATCH</c> on the anonymous enrolment path; this
/// makes the authenticated paths agree with it instead of contradicting it. That controller catches
/// the exception itself and returns <c>Conflict</c> directly, so the enrolment response is unchanged
/// by this table either way.
/// </para>
///
/// <para>
/// A code deliberately left out of the table still answers 403, which stays right for a genuine
/// authorization verdict. Following <c>PaymentErrorHttpStatusCodes</c>: the table is data so the test
/// suite can assert the contract instead of having to deploy the service to observe it.
/// </para>
/// </summary>
public static class POSAuthenticationErrorHttpStatusCodes
{
    /// <summary>Error code → HTTP status. Codes absent from this map answer ABP's default 403.</summary>
    public static readonly IReadOnlyDictionary<string, HttpStatusCode> Map =
        new Dictionary<string, HttpStatusCode>
        {
            // The confirmation key sent to reset-public-key, or the key an enrolment presented, is not
            // the one on file. A conflict with stored state, not a permission verdict — and the same
            // status the enrolment path has always answered for this code.
            ["TERMINAL_PUBLIC_KEY_MISMATCH"] = HttpStatusCode.Conflict,

            // A hosted row holds no key pair, so a re-key or a reset addressed to one is a request the
            // caller can fix by addressing the host instead. 400, not 403.
            [Terminals.TerminalHostingErrorCodes.HostedTerminalHasNoKeyPair] =
                HttpStatusCode.BadRequest,
        };
}
