using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CMIBills.Authentication.POS.Authentication;
using Shouldly;
using Xunit;

namespace POSAuthClient.Tests.Authentication
{
    /// <summary>
    /// Unit tests for <see cref="ClientTypeClaimReader"/>, the logic both POS authentication handlers
    /// use to surface clientType into the merged principal. This is the core of Phase 2 step 2:
    /// a terminal-only session (no Bearer) must still yield clientType, and the terminal/session
    /// token must win over the Bearer.
    /// </summary>
    public class ClientTypeClaimReaderTests
    {
        private static string Jwt(string claimType, string value)
        {
            var token = new JwtSecurityToken(claims: new List<Claim> { new(claimType, value) });
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [Fact]
        public void ExtractFromToken_Reads_ClientType()
        {
            ClientTypeClaimReader.ExtractFromToken(Jwt("clientType", "SoftPOS")).ShouldBe("SoftPOS");
        }

        [Fact]
        public void ExtractFromToken_Reads_Alt_ClientType_Spelling()
        {
            ClientTypeClaimReader.ExtractFromToken(Jwt("client_type", "ClassicPOS")).ShouldBe("ClassicPOS");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-jwt")]
        public void ExtractFromToken_Returns_Null_For_Unreadable(string token)
        {
            ClientTypeClaimReader.ExtractFromToken(token).ShouldBeNull();
        }

        [Fact]
        public void Resolve_TerminalOnlySession_YieldsClientType_WithoutBearer()
        {
            // The terminal-only case that used to leave the enforcer blind: no Bearer at all.
            var sessionToken = Jwt("clientType", "SoftPOS");

            ClientTypeClaimReader.Resolve(sessionToken, bearerToken: null).ShouldBe("SoftPOS");
        }

        [Fact]
        public void Resolve_PrefersTerminalSessionOverBearer()
        {
            var sessionToken = Jwt("clientType", "SoftPOS");
            var bearerToken = Jwt("clientType", "ClassicPOS");

            // Terminal/session token is authoritative; it must win.
            ClientTypeClaimReader.Resolve(sessionToken, bearerToken).ShouldBe("SoftPOS");
        }

        [Fact]
        public void Resolve_FallsBackToBearer_WhenSessionHasNone()
        {
            var bearerToken = Jwt("clientType", "ClassicPOS");

            ClientTypeClaimReader.Resolve(sessionToken: null, bearerToken).ShouldBe("ClassicPOS");
        }
    }
}
