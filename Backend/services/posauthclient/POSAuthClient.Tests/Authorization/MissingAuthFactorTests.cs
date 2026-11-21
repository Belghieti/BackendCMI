// WHICH factor a conditional-auth refusal is about.
//
// The refusal is a uniform 401 and says nothing more, so the TPE always prompts for operator login.
// That is the right guess most of the time - the user leg is the data-driven one - and it is exactly
// wrong when the TERMINAL session is what died: the operator logs in, is refused again, and has no
// path out. The server knew the answer all along; it wrote it to a log the device cannot read.
//
// Disclosure is gated on TERMINAL IDENTITY, not on session validity. Gating on validity would fold
// the expired case back in with the anonymous one, which is the single case worth telling apart.
using System;
using System.Collections.Generic;
using System.Security.Claims;
using CMIBills.Authentication.POS.Authentication;
using POSAuthClient.Authorization;
using POSAuthClient.Models;
using Shouldly;
using Xunit;

namespace POSAuthClient.Tests.Authorization
{
    public class MissingAuthFactorTests
    {
        private static ClaimsPrincipal Principal(bool terminal = false, bool user = false, DateTime? expiresAt = null)
        {
            var claims = new List<Claim>();
            if (terminal) claims.Add(new Claim(POSClaimTypes.TerminalId, Guid.NewGuid().ToString()));
            if (user) claims.Add(new Claim(AuthRequirementEvaluator.UserIdClaim, "u1"));
            if (expiresAt.HasValue) claims.Add(new Claim(POSClaimTypes.ExpiresAt, expiresAt.Value.ToString("yyyy-MM-ddTHH:mm:ss")));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        private static readonly ClientTypeRule BothRequired =
            new() { RequireUserAuth = true, RequireTerminalAuth = true };

        private static readonly DateTime Live = DateTime.UtcNow.AddHours(1);
        private static readonly DateTime Expired = DateTime.UtcNow.AddMinutes(-5);

        // ------------------------------------------------------------------ the three states

        /// <summary>
        /// THE CASE THAT MOTIVATED THIS. A provisioned device whose session lapsed. Before, this was
        /// indistinguishable from "operator missing", so the TPE prompted for a login that could not
        /// possibly fix it. It must now say: re-run the terminal login, silently.
        /// </summary>
        [Fact]
        public void AProvisionedDeviceWhoseSessionExpired_IsToldTheSessionExpired()
        {
            var decision = AuthRequirementEvaluator.Evaluate(
                configuredFlags: 0, BothRequired, Principal(terminal: true, user: true, expiresAt: Expired));

            decision.IsSatisfied.ShouldBeFalse();
            decision.MissingFactor.ShouldBe(MissingAuthFactor.TerminalSessionExpired,
                "prompting the operator cannot revive a dead terminal session");
        }

        /// <summary>The common case, and the one the TPE already handles - now because it was told.</summary>
        [Fact]
        public void ALiveDeviceWithNoOperator_IsToldTheOperatorIsMissing()
        {
            var decision = AuthRequirementEvaluator.Evaluate(
                configuredFlags: AuthRequirementFlags.User, BothRequired,
                Principal(terminal: true, user: false, expiresAt: Live));

            decision.IsSatisfied.ShouldBeFalse();
            decision.MissingFactor.ShouldBe(MissingAuthFactor.User);
        }

        /// <summary>
        /// An unconfigured row is treated as Both, so the operator is still required. The
        /// classification has to follow the RULE, not the stored value.
        /// </summary>
        [Fact]
        public void AnUnconfiguredRow_StillNamesTheOperatorAsTheMissingFactor()
        {
            AuthRequirementEvaluator.Evaluate(
                    configuredFlags: null, BothRequired, Principal(terminal: true, user: false, expiresAt: Live))
                .MissingFactor.ShouldBe(MissingAuthFactor.User);
        }

        // ------------------------------------------------------------------ the gate

        /// <summary>
        /// An anonymous caller learns nothing. This is the whole reason the classification is gated:
        /// without it, the refusal would describe how the endpoint is protected to anyone who asks.
        /// </summary>
        [Fact]
        public void ACallerWithNoTerminalIdentity_IsToldNothing()
        {
            AuthRequirementEvaluator.Evaluate(null, BothRequired, Principal(terminal: false, user: false))
                .MissingFactor.ShouldBe(MissingAuthFactor.Undisclosed);
        }

        /// <summary>No principal at all is the same: opaque.</summary>
        [Fact]
        public void ACallerWithNoPrincipalAtAll_IsToldNothing()
        {
            AuthRequirementEvaluator.Evaluate(null, BothRequired, principal: null)
                .MissingFactor.ShouldBe(MissingAuthFactor.Undisclosed);
        }

        /// <summary>
        /// A logged-in OPERATOR with no terminal identity is still anonymous as far as this gate is
        /// concerned - the gate is about the DEVICE. Pinned because "has some identity" is the
        /// tempting and wrong reading of it.
        /// </summary>
        [Fact]
        public void AnOperatorWithoutADevice_IsStillToldNothing()
        {
            AuthRequirementEvaluator.Evaluate(null, BothRequired, Principal(terminal: false, user: true))
                .MissingFactor.ShouldBe(MissingAuthFactor.Undisclosed);
        }

        // ------------------------------------------------------------------ the non-refusals

        /// <summary>A satisfied request has no missing factor to describe.</summary>
        [Fact]
        public void ASatisfiedRequest_HasNoMissingFactor()
        {
            var decision = AuthRequirementEvaluator.Evaluate(
                AuthRequirementFlags.User, BothRequired, Principal(terminal: true, user: true, expiresAt: Live));

            decision.IsSatisfied.ShouldBeTrue();
            decision.MissingFactor.ShouldBe(MissingAuthFactor.None);
        }

        /// <summary>
        /// The server-side reason must stay exactly as detailed as it was. The classification is an
        /// ADDITION for the client, not a replacement for the audit trail.
        /// </summary>
        [Fact]
        public void TheServerSideReason_IsUnchangedByTheClassification()
        {
            AuthRequirementEvaluator.Evaluate(
                    0, BothRequired, Principal(terminal: true, user: true, expiresAt: Expired))
                .DenyReason.ShouldBe("Terminal session is expired.");
        }
    }
}
