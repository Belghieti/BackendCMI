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
    /// <summary>
    /// The single source of truth for the (PDV × mode) rule. Every consumer (Payment, MerchantConfiguration)
    /// calls <see cref="AuthRequirementEvaluator"/>, so this matrix IS the security contract:
    ///   terminal leg = clientType baseline (Terminal bit in the data is ignored),
    ///   user leg     = User bit, and UNCONFIGURED (null) ≡ Both.
    /// Effective: 0 ≡ 2 → terminal only; 1 ≡ 3 ≡ null → terminal + operator.
    /// </summary>
    public class AuthRequirementEvaluatorTests
    {
        // ---- helpers -------------------------------------------------------

        private static ClaimsPrincipal Principal(bool terminal = false, bool user = false, DateTime? expiresAt = null, string clientType = null)
        {
            var claims = new List<Claim>();
            if (terminal) claims.Add(new Claim(POSClaimTypes.TerminalId, Guid.NewGuid().ToString()));
            if (user) claims.Add(new Claim(AuthRequirementEvaluator.UserIdClaim, "u1"));
            if (clientType != null) claims.Add(new Claim(AuthRequirementEvaluator.ClientTypeClaim, clientType));
            // Offset-free: IsSessionExpired uses DateTime.TryParse (a "Z" suffix would shift to local time).
            if (expiresAt.HasValue) claims.Add(new Claim(POSClaimTypes.ExpiresAt, expiresAt.Value.ToString("yyyy-MM-ddTHH:mm:ss")));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        private static readonly ClientTypeRule BothRequired = new() { RequireUserAuth = true, RequireTerminalAuth = true };
        private static readonly ClientTypeRule TerminalNotRequired = new() { RequireUserAuth = true, RequireTerminalAuth = false };

        // ---- the matrix: baseline "terminal required" (ClassicPOS / SoftPOS unified / default) ------

        [Theory]
        // configured | terminal | user | expected satisfied
        [InlineData(null, true,  false, false)]  // null, terminal-only  -> DENY  (null ≡ Both)  <-- the fix
        [InlineData(null, true,  true,  true)]   // null, terminal+user  -> pass
        [InlineData(null, false, true,  false)]  // null, user-only      -> DENY  (terminal baseline)
        [InlineData(null, false, false, false)]  // null, anonymous      -> DENY
        [InlineData(0,    true,  false, true)]   // None, terminal-only  -> pass  (terminal only)
        [InlineData(0,    false, false, false)]  // None, anonymous      -> DENY  (terminal baseline)
        [InlineData(0,    false, true,  false)]  // None, user-only      -> DENY  (terminal baseline)
        [InlineData(1,    true,  false, false)]  // User, terminal-only  -> DENY
        [InlineData(1,    true,  true,  true)]   // User, terminal+user  -> pass
        [InlineData(2,    true,  false, true)]   // Terminal, terminal-only -> pass (bit ignored ⇒ same as 0)
        [InlineData(2,    true,  true,  true)]   // Terminal, both       -> pass
        [InlineData(3,    true,  false, false)]  // Both, terminal-only  -> DENY
        [InlineData(3,    true,  true,  true)]   // Both, both           -> pass
        public void Matrix_TerminalBaselineRequired(int? configured, bool terminal, bool user, bool expected)
        {
            var d = AuthRequirementEvaluator.Evaluate(configured, BothRequired, Principal(terminal, user));
            d.IsSatisfied.ShouldBe(expected, $"configured={configured?.ToString() ?? "null"} terminal={terminal} user={user}: {d.DenyReason}");
            d.RequiresTerminal.ShouldBeTrue();
        }

        // ---- the equivalences the rule promises -----------------------------

        [Theory]
        [InlineData(0, 2)]      // None ≡ Terminal  (terminal bit is dead data)
        [InlineData(1, 3)]      // User ≡ Both
        public void EquivalentValues_ProduceIdenticalDecisions(int a, int b)
        {
            foreach (var p in new[] { Principal(true, false), Principal(true, true), Principal(false, true), Principal(false, false) })
            {
                var da = AuthRequirementEvaluator.Evaluate(a, BothRequired, p);
                var db = AuthRequirementEvaluator.Evaluate(b, BothRequired, p);
                da.IsSatisfied.ShouldBe(db.IsSatisfied);
                da.RequiresUser.ShouldBe(db.RequiresUser);
            }
        }

        [Fact]
        public void Null_BehavesExactlyLike_Both()
        {
            foreach (var p in new[] { Principal(true, false), Principal(true, true), Principal(false, true), Principal(false, false) })
            {
                var dn = AuthRequirementEvaluator.Evaluate(null, BothRequired, p);
                var db = AuthRequirementEvaluator.Evaluate(AuthRequirementFlags.Both, BothRequired, p);
                dn.IsSatisfied.ShouldBe(db.IsSatisfied);
                dn.RequiresUser.ShouldBeTrue();
            }
        }

        [Fact]
        public void Null_RequiresUser_EvenWhenBaselineSaysUserNotRequired()
        {
            // null ≡ Both is independent of appsettings: the legacy RequireUserAuth flag does NOT relax an
            // unconfigured row. (Payment used to fall back to it — that is the behaviour this pins away.)
            var relaxed = new ClientTypeRule { RequireUserAuth = false, RequireTerminalAuth = true };
            var d = AuthRequirementEvaluator.Evaluate(null, relaxed, Principal(terminal: true));
            d.RequiresUser.ShouldBeTrue();
            d.IsSatisfied.ShouldBeFalse();
        }

        // ---- source labels ---------------------------------------------------

        [Fact]
        public void Source_IsUnconfigured_ForNull_And_DataDriven_Otherwise()
        {
            AuthRequirementEvaluator.Evaluate(null, BothRequired, Principal(true, true)).Source.ShouldBe(AuthRequirementEvaluator.SourceUnconfigured);
            AuthRequirementEvaluator.Evaluate(0, BothRequired, Principal(true, true)).Source.ShouldBe(AuthRequirementEvaluator.SourceDataDriven);
        }

        // ---- terminal leg details --------------------------------------------

        [Fact]
        public void ExpiredTerminalSession_Denies_EvenWithUser()
        {
            var d = AuthRequirementEvaluator.Evaluate(0, BothRequired, Principal(true, true, expiresAt: DateTime.UtcNow.AddMinutes(-5)));
            d.IsSatisfied.ShouldBeFalse();
            d.TerminalSatisfied.ShouldBeFalse();
            d.DenyReason.ShouldContain("expired");
        }

        [Fact]
        public void LiveTerminalSession_WithFutureExpiry_Satisfies()
        {
            var d = AuthRequirementEvaluator.Evaluate(0, BothRequired, Principal(true, false, expiresAt: DateTime.UtcNow.AddHours(1)));
            d.IsSatisfied.ShouldBeTrue();
        }

        [Fact]
        public void NullPrincipal_Denies_WhenTerminalRequired()
        {
            var d = AuthRequirementEvaluator.Evaluate(0, BothRequired, null);
            d.IsSatisfied.ShouldBeFalse();
            d.DenyReason.ShouldContain("no principal");
        }

        [Fact]
        public void Baseline_TerminalNotRequired_UserOnly_PassesForNull()
        {
            // Legacy SoftPOS-style rule: terminal leg off, so a user-only call satisfies null (≡ Both's user leg).
            var d = AuthRequirementEvaluator.Evaluate(null, TerminalNotRequired, Principal(terminal: false, user: true));
            d.IsSatisfied.ShouldBeTrue();
            d.RequiresTerminal.ShouldBeFalse();
        }

        [Fact]
        public void NameIdentifier_CountsAsUser()
        {
            var p = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(POSClaimTypes.TerminalId, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, "sub-1")
            }, "Test"));
            AuthRequirementEvaluator.Evaluate(null, BothRequired, p).IsSatisfied.ShouldBeTrue();
        }

        // ---- ResolveBaseline -------------------------------------------------

        private static ConditionalAuthorizationOptions Options(bool enabled = true) => new()
        {
            Enabled = enabled,
            DefaultRule = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
            Rules = new Dictionary<string, ClientTypeRule>
            {
                ["ClassicPOS"] = new ClientTypeRule { RequireUserAuth = true, RequireTerminalAuth = true },
                ["SoftPOS"] = new ClientTypeRule { RequireUserAuth = false, RequireTerminalAuth = false },
            }
        };

        [Fact]
        public void ResolveBaseline_Disabled_IsBothRequired_RegardlessOfRules()
        {
            var r = AuthRequirementEvaluator.ResolveBaseline(Options(enabled: false), "SoftPOS");
            r.RequireUserAuth.ShouldBeTrue();
            r.RequireTerminalAuth.ShouldBeTrue();
        }

        [Fact]
        public void ResolveBaseline_KnownClientType_UsesItsRule()
        {
            AuthRequirementEvaluator.ResolveBaseline(Options(), "SoftPOS").RequireTerminalAuth.ShouldBeFalse();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Unknown")]
        public void ResolveBaseline_MissingOrUnknownClientType_UsesDefault(string clientType)
        {
            var r = AuthRequirementEvaluator.ResolveBaseline(Options(), clientType);
            r.RequireUserAuth.ShouldBeTrue();
            r.RequireTerminalAuth.ShouldBeTrue();
        }

        [Fact]
        public void ResolveBaseline_FromPrincipal_ReadsClientTypeClaim()
        {
            AuthRequirementEvaluator.ResolveBaseline(Options(), Principal(clientType: "SoftPOS")).RequireTerminalAuth.ShouldBeFalse();
            AuthRequirementEvaluator.ResolveBaseline(Options(), (ClaimsPrincipal)null).RequireTerminalAuth.ShouldBeTrue();
        }
    }
}
