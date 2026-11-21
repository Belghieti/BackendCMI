#nullable enable
using System.Security.Claims;
using CMIBills.Authentication.POS.Extensions;
using POSAuthClient.Models;

namespace POSAuthClient.Authorization
{
    /// <summary>
    /// The stored <c>ActorPaymentModes.AuthRequirement</c> flag values. Kept as plain ints (not an enum)
    /// so every consumer can hand over its own representation — Payment's <c>PaymentAuthRequirement</c>
    /// enum, the terminal-config view's <c>auth_requirement</c> int — without a shared enum type having
    /// to cross service contracts.
    /// </summary>
    public static class AuthRequirementFlags
    {
        public const int None = 0;
        public const int User = 1;
        public const int Terminal = 2;
        public const int Both = 3;
    }

    /// <summary>
    /// WHICH factor a refusal is about - the thing the server has always known and never told the
    /// device.
    ///
    /// <para>
    /// A conditional-auth refusal is a uniform 401, which is correct, but it does not say what to
    /// obtain. So the TPE always prompts for operator login. That is the right guess most of the
    /// time, because the user leg is the data-driven one, and it is exactly wrong when the TERMINAL
    /// session is what died: the operator is asked to log in, does so, and is refused again, with no
    /// path out.
    /// </para>
    /// <para>
    /// DISCLOSURE IS GATED. Naming the missing factor tells the caller something about how the
    /// endpoint is protected, so it is disclosed only to a caller that already presented a terminal
    /// identity - a device we issued a token to. The gate is "did it present a terminal id", NOT "is
    /// that session still valid": an expired session still proves provisioning, and gating on
    /// validity would collapse the expired case back into the anonymous one, which is precisely the
    /// case worth distinguishing. An anonymous caller keeps the opaque refusal and learns nothing.
    /// </para>
    /// </summary>
    public enum MissingAuthFactor
    {
        /// <summary>The requirement is satisfied - there is no refusal to describe.</summary>
        None = 0,

        /// <summary>
        /// Refused, and deliberately not saying why: the caller presented no terminal identity at
        /// all. Also the answer for any state not covered below, so a future evaluator change
        /// degrades to silence rather than to a wrong instruction.
        /// </summary>
        Undisclosed = 1,

        /// <summary>
        /// The device is fine; the operator is missing. Prompt operator login and retry - what the
        /// TPE already does today, now because it was told to rather than by assumption.
        /// </summary>
        User = 2,

        /// <summary>
        /// The device is provisioned but its session has expired. Re-run the terminal login flow
        /// silently and retry once. Prompting the operator here cannot help.
        /// </summary>
        TerminalSessionExpired = 3
    }

    /// <summary>Outcome of one (PDV × mode) auth-requirement evaluation.</summary>
    public sealed class AuthRequirementDecision
    {
        public bool RequiresUser { get; init; }
        public bool RequiresTerminal { get; init; }
        /// <summary><see cref="AuthRequirementEvaluator.SourceDataDriven"/> or <see cref="AuthRequirementEvaluator.SourceUnconfigured"/>.</summary>
        public string Source { get; init; } = string.Empty;
        public bool UserSatisfied { get; init; }
        public bool TerminalSatisfied { get; init; }
        /// <summary>Null when satisfied; otherwise the server-side (audit) reason. Never sent to the client as-is.</summary>
        public string? DenyReason { get; init; }

        /// <summary>
        /// Which factor to obtain, safe to tell the caller. <see cref="DenyReason"/> stays
        /// server-side and unabridged; this is the sanitised half a device can act on.
        /// </summary>
        public MissingAuthFactor MissingFactor { get; init; }

        public bool IsSatisfied => DenyReason == null;
    }

    /// <summary>
    /// THE single rule for the data-driven (PDV × mode) authentication requirement, shared by every
    /// service that gates a TPE flow — Payment (impayés / create / declare) and MerchantConfiguration
    /// (extractive / declarative catalogue). A service owns only two things: its DATA SOURCE for the
    /// configured value (Payment resolves <c>ActorPaymentModes</c> through its cached resolver;
    /// MerchantConfiguration reads the already-resolved value from <c>vw_terminal_configuration2</c>)
    /// and its own error code / localization. The decision itself lives here and must never be
    /// re-implemented per service — two hand-written copies is exactly how they drifted on <c>null</c>.
    ///
    /// Semantics:
    ///  • TERMINAL leg = clientType baseline from <see cref="ConditionalAuthorizationOptions"/>; never
    ///    data-driven. The stored Terminal bit (2) is therefore NOT consulted: a live terminal session
    ///    is required whenever the baseline says so, whatever the row holds.
    ///  • USER (operator login) leg = data-driven: required iff the User bit (1) is set.
    ///  • UNCONFIGURED (<c>null</c>) ≡ Both: the operator IS required. A row nobody configured must
    ///    never be more permissive than a row explicitly set to User/Both.
    ///  • <c>ConditionalAuthorizationOptions.Enabled = false</c> is a BASELINE switch, not a data override:
    ///    it forces the terminal leg on (both-required rule) while an explicitly configured user leg is
    ///    still honoured — exactly the behaviour Payment shipped with.
    /// Effective states: <c>0 ≡ 2</c> → terminal only; <c>1 ≡ 3 ≡ null</c> → terminal + operator.
    /// </summary>
    public static class AuthRequirementEvaluator
    {
        public const string ClientTypeClaim = "clientType";
        public const string UserIdClaim = "user_id";
        public const string SourceDataDriven = "data-driven";
        public const string SourceUnconfigured = "unconfigured";

        /// <summary>
        /// The clientType baseline rule. Conditional auth disabled ⇒ backward-compatible "both required".
        /// Missing / unknown clientType ⇒ <see cref="ConditionalAuthorizationOptions.DefaultRule"/>.
        /// </summary>
        public static ClientTypeRule ResolveBaseline(ConditionalAuthorizationOptions options, string? clientType)
        {
            if (!options.Enabled)
            {
                return new ClientTypeRule
                {
                    RequireUserAuth = true,
                    RequireTerminalAuth = true,
                    Description = "Conditional authorization disabled: both user and terminal auth required"
                };
            }

            return !string.IsNullOrEmpty(clientType) && options.Rules.TryGetValue(clientType, out var rule)
                ? rule
                : options.DefaultRule;
        }

        /// <summary>Baseline for the principal's <c>clientType</c> claim (terminal token wins over Bearer — see ConditionalAuthenticationHandler).</summary>
        public static ClientTypeRule ResolveBaseline(ConditionalAuthorizationOptions options, ClaimsPrincipal? principal)
            => ResolveBaseline(options, principal?.FindFirst(ClientTypeClaim)?.Value);

        /// <summary>
        /// Evaluate the requirement for one (PDV × mode) against what the principal actually carries.
        /// </summary>
        /// <param name="configuredFlags">The resolved <c>AuthRequirement</c> flags, or <c>null</c> when nobody configured one.</param>
        /// <param name="baseline">The clientType rule (see <see cref="ResolveBaseline(ConditionalAuthorizationOptions, string?)"/>).</param>
        /// <param name="principal">The merged ConditionalAuth principal (may be null / empty for an anonymous call).</param>
        public static AuthRequirementDecision Evaluate(int? configuredFlags, ClientTypeRule baseline, ClaimsPrincipal? principal)
        {
            // TERMINAL leg: baseline only. The stored Terminal bit is deliberately ignored.
            var requiresTerminal = baseline.RequireTerminalAuth;

            // USER leg: data-driven; UNCONFIGURED ≡ Both ⇒ operator required.
            var requiresUser = !configuredFlags.HasValue
                               || (configuredFlags.Value & AuthRequirementFlags.User) == AuthRequirementFlags.User;
            var source = configuredFlags.HasValue ? SourceDataDriven : SourceUnconfigured;

            var terminalSatisfied = HasLiveTerminalSession(principal, out var terminalReason);
            var userSatisfied = HasUserIdentity(principal);

            string? deny = null;
            if (requiresTerminal && !terminalSatisfied)
            {
                deny = terminalReason;
            }
            else if (requiresUser && !userSatisfied)
            {
                deny = "User authentication required but no user identity present.";
            }

            return new AuthRequirementDecision
            {
                RequiresUser = requiresUser,
                RequiresTerminal = requiresTerminal,
                Source = source,
                UserSatisfied = userSatisfied,
                TerminalSatisfied = terminalSatisfied,
                DenyReason = deny,
                MissingFactor = ClassifyMissingFactor(
                    deny, principal, requiresTerminal, terminalSatisfied, requiresUser, userSatisfied)
            };
        }


        /// <summary>
        /// Turns the evaluation into the one fact a device can act on. Lives here, beside the rule it
        /// describes, so the two services cannot drift - the same reason the decision itself is here.
        /// </summary>
        private static MissingAuthFactor ClassifyMissingFactor(
            string? deny, ClaimsPrincipal? principal,
            bool requiresTerminal, bool terminalSatisfied,
            bool requiresUser, bool userSatisfied)
        {
            if (deny == null)
            {
                return MissingAuthFactor.None;
            }

            // The disclosure gate. No terminal identity means an anonymous caller, which learns
            // nothing - see MissingAuthFactor for why this asks about IDENTITY and not validity.
            if (string.IsNullOrEmpty(principal?.GetTerminalId()))
            {
                return MissingAuthFactor.Undisclosed;
            }

            // A terminal id IS present, so "terminal not satisfied" can only mean the session expired:
            // the other two paths in HasLiveTerminalSession both require an absent id.
            if (requiresTerminal && !terminalSatisfied)
            {
                return MissingAuthFactor.TerminalSessionExpired;
            }

            if (requiresUser && !userSatisfied)
            {
                return MissingAuthFactor.User;
            }

            // Refused for a reason this classification does not model. Say nothing rather than
            // guess - a wrong instruction sends the device down a recovery path that cannot work.
            return MissingAuthFactor.Undisclosed;
        }

        /// <summary>
        /// Credential PRESENCE only: is an operator (user) identity on the principal? The user↔actor
        /// authorization ("may this operator act on this Terminal/PDV/Operator chain") is a separate
        /// concern enforced in the flows, not here. The ConditionalAuth scheme strips the POS
        /// NameIdentifier, so a NameIdentifier here always denotes a real user.
        /// </summary>
        public static bool HasUserIdentity(ClaimsPrincipal? principal)
        {
            var userId = principal?.FindFirst(UserIdClaim)?.Value
                         ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return !string.IsNullOrEmpty(userId);
        }

        /// <summary>Is a terminal session present AND not expired?</summary>
        public static bool HasLiveTerminalSession(ClaimsPrincipal? principal, out string reason)
        {
            if (principal == null)
            {
                reason = "Terminal authentication required but no principal present.";
                return false;
            }

            if (string.IsNullOrEmpty(principal.GetTerminalId()))
            {
                reason = "Terminal authentication required but no terminal session present.";
                return false;
            }

            if (principal.IsSessionExpired())
            {
                reason = "Terminal session is expired.";
                return false;
            }

            reason = string.Empty;
            return true;
        }
    }
}
