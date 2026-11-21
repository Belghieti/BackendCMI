using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authentication;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Services.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using POSAuthClient.Authorization;
using POSAuthClient.Models;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Authorization
{
    /// <summary>
    /// The MerchantConfiguration gate on the TPE catalogue (extractive billers/bills/forms, declarative).
    /// The DECISION is the shared POSAuthClient AuthRequirementEvaluator; these tests pin that this
    /// service feeds it the right inputs (view-resolved value, baseline options, principal) and maps a
    /// refusal to the MerchantConfiguration error code. The null row was never covered before — it is now.
    /// </summary>
    public class ConditionalAuthEnforcerTests
    {
        private const string Mode = "EXTRACTIVE";
        private static readonly Guid TerminalId = Guid.NewGuid();

        // ---- helpers -------------------------------------------------------

        private static ClaimsPrincipal Principal(bool terminal = true, bool user = false, DateTime? expiresAt = null, string clientType = "ClassicPOS")
        {
            var claims = new List<Claim>();
            if (terminal) claims.Add(new Claim(POSClaimTypes.TerminalId, TerminalId.ToString()));
            if (user) claims.Add(new Claim(AuthRequirementEvaluator.UserIdClaim, "u1"));
            if (clientType != null) claims.Add(new Claim(AuthRequirementEvaluator.ClientTypeClaim, clientType));
            if (expiresAt.HasValue) claims.Add(new Claim(POSClaimTypes.ExpiresAt, expiresAt.Value.ToString("yyyy-MM-ddTHH:mm:ss")));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        /// <summary>vw_terminal_configuration2.payment_modes_data as the view emits it (snake_case DTO).</summary>
        private static string ModesJson(int? extractiveAuth, bool includeExtractive = true) =>
            includeExtractive
                ? "[{\"mode_id\":1,\"mode_code\":\"EXTRACTIVE\",\"mode_name\":\"Extractive\",\"auth_requirement\":" + (extractiveAuth?.ToString() ?? "null") + "}," +
                  "{\"mode_id\":2,\"mode_code\":\"DECLARATIVE\",\"mode_name\":\"Declarative\",\"auth_requirement\":1}]"
                : "[{\"mode_id\":2,\"mode_code\":\"DECLARATIVE\",\"mode_name\":\"Declarative\",\"auth_requirement\":1}]";

        private static ConditionalAuthorizationOptions Options(bool enabled = true) => new()
        {
            Enabled = enabled,
            AuditLoggingEnabled = false,
            DefaultRule = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
            Rules = new Dictionary<string, ClientTypeRule>
            {
                ["ClassicPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
                ["SoftPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
            }
        };

        private static ConditionalAuthEnforcer Create(ClaimsPrincipal principal, string paymentModesData, ConditionalAuthorizationOptions options = null, bool viewMissing = false)
        {
            var accessor = Substitute.For<ICurrentPrincipalAccessor>();
            accessor.Principal.Returns(principal);

            var repo = Substitute.For<ITerminalConfigurationRepository>();
            repo.GetByTerminalIdAsync(Arg.Any<Guid>())
                .Returns(Task.FromResult(viewMissing ? null : new TerminalConfigurationView { TerminalInternalId = TerminalId, PaymentModesData = paymentModesData }));

            var monitor = Substitute.For<IOptionsMonitor<ConditionalAuthorizationOptions>>();
            monitor.CurrentValue.Returns(options ?? Options());

            return new ConditionalAuthEnforcer(accessor, repo, monitor, NullLogger<ConditionalAuthEnforcer>.Instance);
        }

        /// <summary>
        /// Asserts the request is DENIED. The matrix below is about the rule - deny or allow - so it
        /// accepts any of the three refusal codes.
        ///
        /// <para>
        /// It used to require the single opaque code, and went red across eight cases the moment the
        /// refusal started naming which factor is missing. That was the test binding the rule to one
        /// wording of the answer. WHICH code is a separate question with its own tests further down,
        /// where a change to it reads as a change to the client contract rather than as eight
        /// unrelated rule failures.
        /// </para>
        /// </summary>
        private static async Task ShouldDeny(ConditionalAuthEnforcer e)
        {
            var ex = await Should.ThrowAsync<BusinessException>(e.EnsureSatisfiedAsync(Mode));

            ex.Code.ShouldBeOneOf(
                MerchantConfigurationDomainErrorCodes.AuthRequirementNotSatisfied,
                MerchantConfigurationDomainErrorCodes.UserAuthRequired,
                MerchantConfigurationDomainErrorCodes.TerminalSessionExpired);
        }

        private static async Task ShouldDenyWith(ConditionalAuthEnforcer e, string expectedCode)
        {
            var ex = await Should.ThrowAsync<BusinessException>(e.EnsureSatisfiedAsync(Mode));
            ex.Code.ShouldBe(expectedCode);
        }

        // ---- THE FIX: unconfigured (null) ≡ Both ----------------------------

        [Fact]
        public async Task Null_TerminalOnly_Denies()
        {
            // Was 200 before (fail-open); parity with Payment now: operator required.
            await ShouldDeny(Create(Principal(terminal: true, user: false), ModesJson(null)));
        }

        [Fact]
        public async Task Null_TerminalAndUser_Passes()
        {
            await Should.NotThrowAsync(Create(Principal(terminal: true, user: true), ModesJson(null)).EnsureSatisfiedAsync(Mode));
        }

        // ---- data-driven values ----------------------------------------------

        [Theory]
        [InlineData(0, false, true)]   // None,     terminal-only -> pass (terminal only)
        [InlineData(2, false, true)]   // Terminal, terminal-only -> pass (bit ignored ⇒ same as 0)
        [InlineData(1, false, false)]  // User,     terminal-only -> deny
        [InlineData(3, false, false)]  // Both,     terminal-only -> deny
        [InlineData(1, true,  true)]   // User,     terminal+user -> pass
        [InlineData(3, true,  true)]   // Both,     terminal+user -> pass
        public async Task ConfiguredValue_TerminalSession(int configured, bool withUser, bool expectPass)
        {
            var e = Create(Principal(terminal: true, user: withUser), ModesJson(configured));
            if (expectPass) await Should.NotThrowAsync(e.EnsureSatisfiedAsync(Mode));
            else await ShouldDeny(e);
        }

        // ---- terminal leg (baseline) ----------------------------------------

        [Fact]
        public async Task Anonymous_Denies()
        {
            await ShouldDeny(Create(Principal(terminal: false, user: false, clientType: null), ModesJson(0)));
        }

        [Fact]
        public async Task UserOnly_NoTerminal_Denies()
        {
            // A Bearer alone never satisfies a TPE-initiated catalogue call.
            await ShouldDeny(Create(Principal(terminal: false, user: true), ModesJson(0)));
        }

        [Fact]
        public async Task ExpiredTerminalSession_Denies_EvenWithUser()
        {
            await ShouldDeny(Create(Principal(terminal: true, user: true, expiresAt: DateTime.UtcNow.AddMinutes(-5)), ModesJson(0)));
        }

        // Kill-switch (Enabled=false) semantics, identical to what Payment has always shipped: the TERMINAL
        // baseline is forced on and the UNCONFIGURED path stays closed (null ≡ Both) — but an explicitly
        // configured user leg is still honoured. It is a baseline switch, not a data override.

        [Fact]
        public async Task ConditionalAuthDisabled_UserOnly_Denies_TerminalForced()
        {
            await ShouldDeny(Create(Principal(terminal: false, user: true, clientType: "SoftPOS"), ModesJson(0), Options(enabled: false)));
        }

        [Fact]
        public async Task ConditionalAuthDisabled_Null_TerminalOnly_Denies()
        {
            await ShouldDeny(Create(Principal(terminal: true, user: false), ModesJson(null), Options(enabled: false)));
        }

        [Fact]
        public async Task ConditionalAuthDisabled_ConfiguredNone_TerminalOnly_Passes()
        {
            // Explicit 0 still means "no operator" even with the switch off — same as Payment's enforcer.
            await Should.NotThrowAsync(Create(Principal(terminal: true, user: false), ModesJson(0), Options(enabled: false)).EnsureSatisfiedAsync(Mode));
        }

        // ---- view edge cases resolve to "unconfigured" (≡ Both) --------------

        [Fact]
        public async Task ModeAbsentFromView_TreatedAsUnconfigured_TerminalOnly_Denies()
        {
            await ShouldDeny(Create(Principal(terminal: true), ModesJson(0, includeExtractive: false)));
        }

        [Fact]
        public async Task MalformedPaymentModesData_TreatedAsUnconfigured_TerminalOnly_Denies()
        {
            await ShouldDeny(Create(Principal(terminal: true), "{not json"));
        }

        [Fact]
        public async Task ViewMissing_TreatedAsUnconfigured_TerminalOnly_Denies()
        {
            await ShouldDeny(Create(Principal(terminal: true), null, viewMissing: true));
        }

        [Fact]
        public async Task ViewMissing_TerminalAndUser_Passes()
        {
            // Unconfigured ≡ Both: with both legs present the call goes through.
            await Should.NotThrowAsync(Create(Principal(terminal: true, user: true), null, viewMissing: true).EnsureSatisfiedAsync(Mode));
        }
        // ---- WHICH factor the refusal is about -----------------------------
        //
        // The refusal was a uniform 401 with one opaque code, so the TPE always prompted for operator
        // login - right most of the time, and exactly wrong when the TERMINAL session was what died:
        // the operator logs in, is refused again, and has no path out. The decision already carried
        // the answer and it went only to the log.
        //
        // Additive: the opaque code remains for anonymous callers and for TPE builds that do not know
        // the new ones, and all three map to the same 401, so nothing deployed changes until it opts in.

        /// <summary>
        /// THE CASE THAT MOTIVATED THIS. A provisioned device whose session lapsed, with a perfectly
        /// good operator present - so prompting that operator again cannot possibly help.
        /// </summary>
        [Fact]
        public async Task AnExpiredTerminalSession_TellsTheDeviceToReLogin()
        {
            await ShouldDenyWith(
                Create(Principal(terminal: true, user: true, expiresAt: DateTime.UtcNow.AddMinutes(-5)),
                       ModesJson(0)),
                MerchantConfigurationDomainErrorCodes.TerminalSessionExpired);
        }

        /// <summary>The common case - now stated rather than guessed by the device.</summary>
        [Fact]
        public async Task ALiveDeviceMissingItsOperator_AsksForOperatorLogin()
        {
            await ShouldDenyWith(
                Create(Principal(terminal: true, user: false, expiresAt: DateTime.UtcNow.AddHours(1)),
                       ModesJson(1)),
                MerchantConfigurationDomainErrorCodes.UserAuthRequired);
        }

        /// <summary>
        /// THE GATE. A caller that presented no terminal identity learns nothing - otherwise the
        /// refusal describes how the endpoint is protected to anyone who asks. Keeping the old code
        /// here is also what makes the change additive.
        /// </summary>
        [Fact]
        public async Task ACallerWithNoTerminalIdentity_KeepsTheOpaqueRefusal()
        {
            await ShouldDenyWith(
                Create(Principal(terminal: false, user: true), ModesJson(null)),
                MerchantConfigurationDomainErrorCodes.AuthRequirementNotSatisfied);
        }

        /// <summary>
        /// An unconfigured row is treated as Both, so the operator is still required - the code has
        /// to follow the RULE rather than the stored value.
        /// </summary>
        [Fact]
        public async Task AnUnconfiguredRow_StillAsksForOperatorLogin()
        {
            await ShouldDenyWith(
                Create(Principal(terminal: true, user: false, expiresAt: DateTime.UtcNow.AddHours(1)),
                       ModesJson(null)),
                MerchantConfigurationDomainErrorCodes.UserAuthRequired);
        }
    }
}
