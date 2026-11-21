using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authentication;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using CMIBills.Payment.Localization;
using CMIBills.Payment.Services.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using POSAuthClient.Models;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Authorization
{
    /// <summary>
    /// Security-critical matrix for the conditional-auth enforcer:
    /// terminal leg = clientType baseline (physical always / SoftPOS never),
    /// user leg = data-driven per (actor × mode); UNCONFIGURED (null) ≡ Both — the operator is
    /// required regardless of the legacy clientType rule (decision shared via POSAuthClient's
    /// AuthRequirementEvaluator, so Payment and MerchantConfiguration agree by construction).
    /// </summary>
    public class AuthRequirementEnforcerTests
    {
        // ---- null ≡ Both, independent of appsettings ------------------------

        [Fact]
        public async Task Unconfigured_LegacyUserAuthFalse_TerminalOnly_StillDenies()
        {
            // Even when the clientType rule says "user not required", an UNCONFIGURED row still demands
            // the operator. This is the behaviour the old legacy fallback would have opened; pinned shut.
            var opts = LegacyOptions();
            opts.Rules["ClassicPOS"] = new ClientTypeRule { RequireUserAuth = false, RequireTerminalAuth = true };
            var e = CreateEnforcer(Principal("ClassicPOS", terminalId: "t1"), configured: null, options: opts);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task ConfiguredTerminal_BehavesAsNone_TerminalOnly_Passes()
        {
            // The stored Terminal bit is never read (terminal leg is baseline-only): 2 ≡ 0.
            var e = CreateEnforcer(Principal("ClassicPOS", terminalId: "t1"), configured: PaymentAuthRequirement.Terminal);
            await Should.NotThrowAsync(Act(e));
        }

        private static readonly Guid Pdv = Guid.NewGuid();
        private static readonly Guid Op = Guid.NewGuid();
        private static readonly Guid Term = Guid.NewGuid();
        private const string Mode = "EXTRACTIVE";

        // ---- helpers -------------------------------------------------------

        private static ClaimsPrincipal Principal(string clientType = null, string userId = null,
            string terminalId = null, DateTime? expiresAt = null)
        {
            var claims = new List<Claim>();
            if (clientType != null) claims.Add(new Claim("clientType", clientType));
            if (userId != null) claims.Add(new Claim("user_id", userId));
            if (terminalId != null) claims.Add(new Claim(POSClaimTypes.TerminalId, terminalId));
            // Offset-free format: POSClaimsPrincipalExtensions.IsSessionExpired uses a plain
            // DateTime.TryParse, which would shift a "Z"-suffixed string into local time.
            if (expiresAt.HasValue) claims.Add(new Claim(POSClaimTypes.ExpiresAt, expiresAt.Value.ToString("yyyy-MM-ddTHH:mm:ss")));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        private static ConditionalAuthorizationOptions LegacyOptions() => new()
        {
            Enabled = true,
            AuditLoggingEnabled = false,
            DefaultRule = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
            Rules = new Dictionary<string, ClientTypeRule>
            {
                ["ClassicPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
                ["SoftPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = false },
            }
        };

        private static AuthRequirementEnforcer CreateEnforcer(
            ClaimsPrincipal principal,
            PaymentAuthRequirement? configured,
            ConditionalAuthorizationOptions options = null)
        {
            var resolver = new Mock<IAuthRequirementResolver>();
            resolver.Setup(r => r.ResolveAsync(It.IsAny<ActorType>(), It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string>()))
                .ReturnsAsync(configured);

            var principalAccessor = new Mock<ICurrentPrincipalAccessor>();
            principalAccessor.SetupGet(p => p.Principal).Returns(principal);

            var monitor = new Mock<IOptionsMonitor<ConditionalAuthorizationOptions>>();
            monitor.SetupGet(m => m.CurrentValue).Returns(options ?? LegacyOptions());

            var localizer = new Mock<IStringLocalizer<PaymentResource>>();
            localizer.Setup(l => l[It.IsAny<string>()]).Returns(new LocalizedString("k", "denied"));

            return new AuthRequirementEnforcer(resolver.Object, principalAccessor.Object,
                monitor.Object, localizer.Object, NullLogger<AuthRequirementEnforcer>.Instance);
        }

        private static Task Act(AuthRequirementEnforcer e) =>
            e.EnsureSatisfiedAsync(ActorType.Terminal, Term, Pdv, Op, Mode);

        // ---- legacy fallback (unconfigured) -------------------------------

        [Fact]
        public async Task Unconfigured_ClassicPOS_BothPresent_Passes()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", userId: "u1", terminalId: "t1"), configured: null);
            await Should.NotThrowAsync(Act(e));
        }

        [Fact]
        public async Task Unconfigured_ClassicPOS_MissingUser_Denies()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", terminalId: "t1"), configured: null);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task Unconfigured_ClassicPOS_MissingTerminal_Denies()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", userId: "u1"), configured: null);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task Unconfigured_SoftPOS_UserOnly_Passes()
        {
            // SoftPOS legacy rule: user required, terminal not.
            var e = CreateEnforcer(Principal("SoftPOS", userId: "u1"), configured: null);
            await Should.NotThrowAsync(Act(e));
        }

        // ---- data-driven user leg -----------------------------------------

        [Fact]
        public async Task ConfiguredNone_PhysicalTerminalOnly_Passes()
        {
            // No user token (=> no clientType) but a valid terminal session; None => user not required,
            // terminal baseline (default rule) satisfied by the present terminal.
            var e = CreateEnforcer(Principal(terminalId: "t1"), configured: PaymentAuthRequirement.None);
            await Should.NotThrowAsync(Act(e));
        }

        [Fact]
        public async Task ConfiguredUser_ClassicPOS_MissingUser_Denies()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", terminalId: "t1"), configured: PaymentAuthRequirement.User);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task ConfiguredUser_ClassicPOS_BothPresent_Passes()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", userId: "u1", terminalId: "t1"), configured: PaymentAuthRequirement.User);
            await Should.NotThrowAsync(Act(e));
        }

        [Fact]
        public async Task ConfiguredNone_SoftPOS_NoTerminal_Passes()
        {
            var e = CreateEnforcer(Principal("SoftPOS", userId: "u1"), configured: PaymentAuthRequirement.None);
            await Should.NotThrowAsync(Act(e));
        }

        [Fact]
        public async Task ConfiguredBoth_ClassicPOS_MissingTerminal_Denies()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", userId: "u1"), configured: PaymentAuthRequirement.Both);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        // ---- terminal session validity ------------------------------------

        [Fact]
        public async Task ExpiredTerminalSession_Denies()
        {
            var e = CreateEnforcer(
                Principal("ClassicPOS", userId: "u1", terminalId: "t1", expiresAt: DateTime.UtcNow.AddMinutes(-5)),
                configured: null);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task NonExpiredTerminalSession_WithUser_Passes()
        {
            var e = CreateEnforcer(
                Principal("ClassicPOS", userId: "u1", terminalId: "t1", expiresAt: DateTime.UtcNow.AddHours(1)),
                configured: null);
            await Should.NotThrowAsync(Act(e));
        }

        // ---- legacy disabled => both required ------------------------------

        [Fact]
        public async Task LegacyDisabled_TerminalOnly_Denies()
        {
            var opts = LegacyOptions();
            opts.Enabled = false; // disabled => backward-compatible both-required
            var e = CreateEnforcer(Principal("ClassicPOS", terminalId: "t1"), configured: null, options: opts);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        // ---- unified model: SoftPOS terminal leg ALWAYS required -----------
        // In the unified model a SoftPOS carries the SAME session token as a physical terminal, so the
        // terminal leg is always required (RequireTerminalAuth=true). Only the USER leg stays
        // conditional per (PDV x mode). These tests pin that behavior for SoftPOS.

        private static ConditionalAuthorizationOptions UnifiedOptions() => new()
        {
            Enabled = true,
            AuditLoggingEnabled = false,
            DefaultRule = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
            Rules = new Dictionary<string, ClientTypeRule>
            {
                ["ClassicPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
                // Unified: SoftPOS now REQUIRES the terminal token too.
                ["SoftPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
            }
        };

        [Fact]
        public async Task Unified_SoftPos_MissingTerminal_Denies()
        {
            // User present, terminal absent. Terminal leg is baseline-required for SoftPOS now => deny.
            var e = CreateEnforcer(Principal("SoftPOS", userId: "u1"), configured: null, options: UnifiedOptions());
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task Unified_SoftPos_BothPresent_Passes()
        {
            var e = CreateEnforcer(Principal("SoftPOS", userId: "u1", terminalId: "t1"), configured: null, options: UnifiedOptions());
            await Should.NotThrowAsync(Act(e));
        }

        [Fact]
        public async Task Unified_SoftPos_UserLegNone_ButTerminalMissing_StillDenies()
        {
            // Even when the data-driven user leg says "None", the terminal leg is still required.
            var e = CreateEnforcer(Principal("SoftPOS"), configured: PaymentAuthRequirement.None, options: UnifiedOptions());
            await Should.ThrowAsync<BusinessException>(Act(e));
        }

        [Fact]
        public async Task Unified_SoftPos_UserLegNone_TerminalOnly_Passes()
        {
            // User leg conditional (None) + terminal present, no user token => allowed.
            var e = CreateEnforcer(Principal("SoftPOS", terminalId: "t1"), configured: PaymentAuthRequirement.None, options: UnifiedOptions());
            await Should.NotThrowAsync(Act(e));
        }

        // ---- session <-> terminal binding (Finding 4) ---------------------
        // The transacted terminal (body-resolved, passed as `Term` by Act) must equal the AUTHENTICATED
        // terminal (the claim). The claim is trusted; a mismatch is denied. A real Guid claim is used so
        // the binding engages — the "t1" principals above intentionally don't parse and fall back to body.

        [Fact]
        public async Task ClaimTerminal_MatchesBody_Passes()
        {
            var e = CreateEnforcer(
                Principal("ClassicPOS", userId: "u1", terminalId: Term.ToString()),
                configured: null);
            await Should.NotThrowAsync(Act(e));
        }

        [Fact]
        public async Task ClaimTerminal_DiffersFromBody_Denies()
        {
            // Token for terminal X, request body names terminal `Term` (Y) => deny (no A-authorizes-B).
            var e = CreateEnforcer(
                Principal("ClassicPOS", userId: "u1", terminalId: Guid.NewGuid().ToString()),
                configured: null);
            await Should.ThrowAsync<BusinessException>(Act(e));
        }
        // ---- WHICH factor the refusal is about ----------------------------
        //
        // The refusal was a uniform 401 with one opaque code, so the TPE always prompted for operator
        // login. Right most of the time - the user leg is the data-driven one - and exactly wrong when
        // the TERMINAL session was what died: the operator logs in, is refused again, no path out.
        // The decision carried the answer and it went only to the log.
        //
        // Additive by design: the opaque code stays for anonymous callers and for TPE builds that do
        // not know the new ones, and all three map to the same 401.

        /// <summary>
        /// THE CASE THAT MOTIVATED THIS. A provisioned device whose session lapsed, with a perfectly
        /// good operator on the principal. Prompting that operator again cannot possibly help.
        /// </summary>
        [Fact]
        public async Task AnExpiredTerminalSession_TellsTheDeviceToReLogin()
        {
            var e = CreateEnforcer(
                Principal("ClassicPOS", userId: "u1", terminalId: "t1",
                    expiresAt: DateTime.UtcNow.AddMinutes(-5)),
                configured: PaymentAuthRequirement.None);

            var ex = await Should.ThrowAsync<BusinessException>(Act(e));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_SESSION_EXPIRED,
                "prompting the operator cannot revive a dead terminal session");
        }

        /// <summary>The common case - now said out loud rather than guessed by the device.</summary>
        [Fact]
        public async Task ALiveDeviceMissingItsOperator_AsksForOperatorLogin()
        {
            var e = CreateEnforcer(
                Principal("ClassicPOS", terminalId: "t1", expiresAt: DateTime.UtcNow.AddHours(1)),
                configured: PaymentAuthRequirement.User);

            var ex = await Should.ThrowAsync<BusinessException>(Act(e));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_USER_AUTH_REQUIRED);
        }

        /// <summary>
        /// THE GATE. A caller that never presented a terminal identity learns nothing - otherwise the
        /// refusal would describe how the endpoint is protected to anyone who asks. It keeps the code
        /// it has always received, which is also what makes this change additive.
        /// </summary>
        [Fact]
        public async Task ACallerWithNoTerminalIdentity_KeepsTheOpaqueRefusal()
        {
            var e = CreateEnforcer(Principal("ClassicPOS", userId: "u1"), configured: null);

            var ex = await Should.ThrowAsync<BusinessException>(Act(e));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED,
                "an anonymous caller must not be told which factor is missing");
        }

        /// <summary>
        /// A body/claim terminal mismatch is not a missing FACTOR - nothing the device can obtain
        /// fixes it - so it must stay opaque rather than borrow a recovery instruction that cannot work.
        /// </summary>
        [Fact]
        public async Task ABodyTerminalThatIsNotTheCaller_KeepsTheOpaqueRefusal()
        {
            var e = CreateEnforcer(
                Principal("ClassicPOS", userId: "u1", terminalId: Guid.NewGuid().ToString(),
                    expiresAt: DateTime.UtcNow.AddHours(1)),
                configured: PaymentAuthRequirement.None);

            var ex = await Should.ThrowAsync<BusinessException>(Act(e));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED);
        }
    }
}
