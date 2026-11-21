using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Authentication;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using Shouldly;
using Volo.Abp.Caching;
using Volo.Abp.Timing;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    /// <summary>
    /// Verifies the posauth session token carries the clientType claim, so a terminal-only request can
    /// be classified by clientType downstream.
    ///
    /// IMPORTANT — why these tests do not just call ReadJwtToken: the session token is deliberately a
    /// nested JWE (signed, then encrypted; see SessionTokenService.GenerateSessionTokenAsync, which sets
    /// EncryptingCredentials with Aes256KW + Aes256CbcHmacSha512). A JWE has FIVE compact segments and
    /// its payload is ciphertext. JwtSecurityTokenHandler.ReadJwtToken happily accepts such a token but
    /// can only decode the header, so <c>jwt.Claims</c> comes back EMPTY. The previous version of these
    /// tests read the token that way: one failed outright, and the other silently asserted nothing
    /// because <c>FirstOrDefault(...)?.Value.ShouldBe(...)</c> short-circuits to a no-op when the claim
    /// is absent. Claims are now read back through decryption + full validation, which is the same
    /// contract the service's own DecryptAndValidate applies.
    /// </summary>
    public class SessionTokenClientTypeTests
    {
        private readonly SessionTokenOptions _options = new();
        private readonly Dictionary<string, SessionTokenInfo> _tokenStore = new();
        private readonly IDistributedCache<SessionTokenInfo> _tokenCache =
            Substitute.For<IDistributedCache<SessionTokenInfo>>();

        private SessionTokenService CreateService()
        {
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);

            // A stateful cache fake so the service's OWN validation path (ValidateTokenAsync) can run
            // end to end: it decrypts the JWE and then resolves the session it stored at generation.
            _tokenCache
                .When(c => c.SetAsync(
                    Arg.Any<string>(), Arg.Any<SessionTokenInfo>(), Arg.Any<DistributedCacheEntryOptions>(),
                    Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()))
                .Do(ci => _tokenStore[ci.ArgAt<string>(0)] = ci.ArgAt<SessionTokenInfo>(1));

            _tokenCache
                .GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns<SessionTokenInfo?>(ci =>
                    _tokenStore.TryGetValue(ci.ArgAt<string>(0), out var stored) ? stored : null);

            return new SessionTokenService(
                Substitute.For<ILogger<SessionTokenService>>(),
                _tokenCache,
                Substitute.For<IDistributedCache<string>>(),
                clock,
                Options.Create(_options));
        }

        /// <summary>
        /// Reads the token the way a legitimate relying party must: decrypt the JWE with the key derived
        /// from the shared secret, then validate signature, issuer, audience and lifetime. Mirrors
        /// SessionTokenService.DecryptAndValidate, which is private.
        /// </summary>
        private JwtSecurityToken DecryptAndValidate(string token)
        {
            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
                TokenDecryptionKey = new SymmetricSecurityKey(SHA256.HashData(Encoding.UTF8.GetBytes(_options.SecretKey))),
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = true,
                ValidAudience = _options.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5)
            };

            new JwtSecurityTokenHandler().ValidateToken(token, parameters, out var validated);
            return (JwtSecurityToken)validated;
        }

        private static string? ClaimValue(JwtSecurityToken jwt, string type)
            => jwt.Claims.FirstOrDefault(c => c.Type == type)?.Value;

        [Theory]
        [InlineData(ClientTypeConsts.SoftPos)]
        [InlineData(ClientTypeConsts.ClassicPos)]
        public async Task GeneratedToken_Carries_The_ClientType_Claim(string clientType)
        {
            var service = CreateService();
            var terminalId = Guid.NewGuid();

            var info = await service.GenerateSessionTokenAsync(
                terminalId,
                expirationHours: 8,
                additionalClaims: new Dictionary<string, string>
                {
                    { ClientTypeConsts.ClaimName, clientType }
                });

            info.Token.ShouldNotBeNullOrEmpty();

            var jwt = DecryptAndValidate(info.Token);

            // The claim must be present, not merely "not different" — an absent claim fails here.
            var actual = ClaimValue(jwt, ClientTypeConsts.ClaimName);
            actual.ShouldNotBeNull();
            actual.ShouldBe(clientType);

            // Values the SERVICE produced, correlating the returned envelope with the sealed payload.
            ClaimValue(jwt, JwtRegisteredClaimNames.Jti).ShouldBe(info.Id.ToString());
            ClaimValue(jwt, JwtRegisteredClaimNames.Sub).ShouldBe(terminalId.ToString());
            ClaimValue(jwt, "terminal_id").ShouldBe(terminalId.ToString());
            ClaimValue(jwt, "token_type").ShouldBe(SessionTokenType.Standard);
            ClaimValue(jwt, "scope").ShouldBe("terminal_authentication");
            jwt.Issuer.ShouldBe(_options.Issuer);
            jwt.Audiences.ShouldContain(_options.Audience);
        }

        [Fact]
        public async Task GeneratedToken_IsAnEncryptedJwe_WhosePayloadIsOpaqueToAPlainJwtReader()
        {
            var service = CreateService();

            var info = await service.GenerateSessionTokenAsync(
                Guid.NewGuid(),
                expirationHours: 8,
                additionalClaims: new Dictionary<string, string>
                {
                    { ClientTypeConsts.ClaimName, ClientTypeConsts.SoftPos }
                });

            // JWE compact serialization: header.encryptedKey.iv.ciphertext.tag
            info.Token.Split('.').Length.ShouldBe(5);

            var header = new JwtSecurityTokenHandler().ReadJwtToken(info.Token).Header;
            header.Alg.ShouldBe(SecurityAlgorithms.Aes256KW);
            header.Enc.ShouldBe(SecurityAlgorithms.Aes256CbcHmacSha512);

            // This is the trap the old tests fell into: reading the token without the decryption key
            // yields NO claims at all rather than throwing. Any assertion written as
            // `claims.FirstOrDefault(...)?.Value.ShouldBe(x)` therefore never executes.
            var withoutKey = new JwtSecurityTokenHandler().ReadJwtToken(info.Token);
            withoutKey.Claims.ShouldBeEmpty();
        }

        [Fact]
        public async Task GeneratedToken_IsAcceptedByTheServicesOwnValidationPath_CarryingTheClientType()
        {
            var service = CreateService();
            var terminalId = Guid.NewGuid();

            var info = await service.GenerateSessionTokenAsync(
                terminalId,
                expirationHours: 8,
                additionalClaims: new Dictionary<string, string>
                {
                    { ClientTypeConsts.ClaimName, ClientTypeConsts.SoftPos }
                });

            // ValidateTokenAsync decrypts the JWE, checks signature/issuer/audience/lifetime, screens the
            // blacklist, then resolves the session under the key "session_token:{jti}" — where jti is read
            // out of the DECRYPTED payload. So a non-null, correctly-identified result is proof the
            // service decrypted its own token: a bad decrypt yields a different jti and misses the store.
            // (What the claim CONTAINS is asserted in GeneratedToken_Carries_The_ClientType_Claim, which
            // reads it out of the ciphertext rather than out of this cache.)
            var validated = await service.ValidateTokenAsync(info.Token);

            validated.ShouldNotBeNull();
            validated!.Id.ShouldBe(info.Id);
            validated.TerminalId.ShouldBe(terminalId);
            validated.Status.ShouldBe(SessionTokenStatus.Active);

            // A tampered token is rejected by that same path.
            var tampered = info.Token[..^2] + (info.Token.EndsWith("AA", StringComparison.Ordinal) ? "BB" : "AA");
            (await service.ValidateTokenAsync(tampered)).ShouldBeNull();
        }
    }
}
