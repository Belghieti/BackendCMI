// =====================================================================================================
// CHARACTERIZATION TESTS — S0.2, RSA challenge completion and session-token issuance
// (TPEAuthenticationAppService.CompleteAuthenticationAsync, POST .../{terminalId}/complete-auth).
//
// These tests describe the behaviour the production code has TODAY. They are expected to be GREEN.
// Behaviour pinned here that is deliberately surprising:
//   * EVERY failure collapses into one indistinguishable 200-OK DTO (CA-06..CA-13); the persisted
//     challenge Status is the only externally observable discriminator;
//   * the Actor re-check FAILS OPEN when MerchantConfig is unreachable and still mints a token (CA-12);
//   * the session token is a 5-segment JWE, so ReadJwtToken sees ZERO claims (CA-03).
//
// A FAILURE HERE MEANS ONE OF TWO THINGS:
//   (a) a real regression in the completion path, or
//   (b) somebody deliberately changed the behaviour — review the change AND this file together.
// Never "fix" a red test here by loosening the assertion.
//
// Covers spec items CA-01..CA-13 (CA-14 lives in CryptographyServiceCharacterizationTests,
// CA-15 in Controllers/TpeAuthenticationControllerCharacterizationTests).
// =====================================================================================================

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Terminals;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class CompleteAuthenticationCharacterizationTests : TpeAuthenticationCharacterizationTestBase
    {
        private static AuthenticationCompletionRequestDto Request(Guid challengeId, string signature)
            => new()
            {
                ChallengeId = challengeId,
                Signature = signature,
                ResponseTimestamp = FrozenNow,
                ProtocolVersion = "1.0"
            };

        // -----------------------------------------------------------------------------------------------
        // CA-01 / CA-05 — the happy path: exact result fields and the challenge mutation.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CompleteAuth_ValidSignature_ReturnsSuccessDtoWithExactFieldValues()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var options = new SessionTokenOptions();
            var sut = BuildSut(crypto, RealSessionTokenService(Clock, options), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeTrue();

            // The Id carried back is the CHALLENGE id — not the terminal id and not the session id.
            result.Id.ShouldBe(challenge.Id);
            result.Id.ShouldNotBe(terminal.Id);

            result.SessionToken.ShouldNotBeNullOrEmpty();
            result.ExpiresAt.ShouldBe(FrozenNow.AddHours(8));
            result.TrustLevel.ShouldBe("HIGH");
            result.AuthenticatedAt.ShouldBe(FrozenNow);
            result.NextAction.ShouldBe("READY_FOR_OPERATIONS");
            result.ErrorCode.ShouldBeNull();
            result.ErrorMessage.ShouldBeNull();

            // Hard-coded permission list, in this exact order.
            result.Permissions.ShouldBe(new List<string> { "terminal.basic_operations", "terminal.transaction_processing" });

            // TerminalCode / PdvCode are SoftPOS-login-only fields; the physical flow never fills them.
            result.TerminalCode.ShouldBeNull();
            result.PdvCode.ShouldBeNull();

            // SessionId is the token's jti.
            result.SessionId.ShouldNotBeNull();
            DecryptSessionToken(result.SessionToken!, options)
                .Claims.Single(c => c.Type == "jti").Value
                .ShouldBe(result.SessionId!.Value.ToString());
        }

        [Fact]
        public async Task Characterization_CompleteAuth_ValidSignature_MarksChallengeCompletedAndStoresTheSignature()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);
            challenge.ResponseData.ShouldBe("NON");

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));
            var signature = SignChallenge(rsa, challengeData);

            await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, signature));

            challenge.Status.ShouldBe("COMPLETED");
            challenge.ResponseData.ShouldBe(signature);
            await Challenges.Received().UpdateAsync(challenge, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Characterization_CompleteAuth_ChallengeIsSingleUse_ReplayingItFails()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            tokens.GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                  .Returns(Task.FromResult(new SessionTokenInfo { Id = Guid.NewGuid(), Token = "t", ExpiresAt = FrozenNow.AddHours(8) }));

            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(true));
            var signature = SignChallenge(rsa, challengeData);

            (await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, signature))).Success.ShouldBeTrue();

            // Same challenge id, same valid signature: refused, because the challenge is no longer PENDING.
            var replay = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, signature));

            replay.Success.ShouldBeFalse();
            replay.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            challenge.Status.ShouldBe("COMPLETED");

            // Exactly one token was ever minted for this challenge.
            await tokens.Received(1).GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        // -----------------------------------------------------------------------------------------------
        // CA-02 / CA-03 — the issued session token: exact claim set, and it is a JWE.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CompleteAuth_SessionTokenCarriesExactlyElevenClaims()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var options = new SessionTokenOptions();
            var sut = BuildSut(crypto, RealSessionTokenService(Clock, options), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));
            var jwt = DecryptSessionToken(result.SessionToken!, options);

            jwt.Claims.Select(c => c.Type).OrderBy(t => t, StringComparer.Ordinal).ShouldBe(new[]
            {
                "aud", "clientType", "exp", "iat", "iss", "jti", "nbf", "scope", "sub", "terminal_id", "token_type"
            });

            jwt.Claims.Single(c => c.Type == "sub").Value.ShouldBe(terminal.Id.ToString());
            jwt.Claims.Single(c => c.Type == "terminal_id").Value.ShouldBe(terminal.Id.ToString());
            jwt.Claims.Single(c => c.Type == "token_type").Value.ShouldBe("standard");   // lowercase
            jwt.Claims.Single(c => c.Type == "scope").Value.ShouldBe("terminal_authentication");
            jwt.Claims.Single(c => c.Type == "clientType").Value.ShouldBe("ClassicPOS");

            // iat is a unix-seconds integer. NOTE the two-clock split recorded in the test below: the
            // service does add its own IClock-derived iat, but the JWT handler overwrites it because the
            // descriptor leaves IssuedAt unset.
            long.TryParse(jwt.Claims.Single(c => c.Type == "iat").Value, out _).ShouldBeTrue();

            jwt.Issuer.ShouldBe("CMIBills.POSAuthentication");
            jwt.Audiences.Single().ShouldBe("CMIBills.TPE.Terminals");

            // There is NO role, tenant, pdv or permission claim in the terminal session token.
            jwt.Claims.ShouldNotContain(c => c.Type == "role");
            jwt.Claims.ShouldNotContain(c => c.Type == "tenantid");
            jwt.Claims.ShouldNotContain(c => c.Type == "pdv");
            jwt.Claims.ShouldNotContain(c => c.Type == "permission");
        }

        [Fact]
        public async Task Characterization_CompleteAuth_SessionTokenExpiresEightHoursAfterTheClock()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var options = new SessionTokenOptions();
            var sut = BuildSut(crypto, RealSessionTokenService(Clock, options), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));
            var jwt = DecryptSessionToken(result.SessionToken!, options);

            jwt.ValidTo.ShouldBe(FrozenNow.AddHours(8), TimeSpan.FromSeconds(1));
            result.ExpiresAt.ShouldBe(FrozenNow.AddHours(8));
        }

        [Fact]
        public async Task Characterization_SessionToken_MixesTwoClocks_ExpFromIClockButNbfAndIatFromTheWallClock()
        {
            // BASELINE OF A TRAP, NOT AN ENDORSEMENT. SecurityTokenDescriptor.Expires is set from
            // IClock.Now, but NotBefore/IssuedAt are left unset, so JwtSecurityTokenHandler defaults
            // nbf/iat to the REAL wall clock — overwriting the IClock-derived iat claim the service adds
            // itself. Consequence for anyone writing tests here: freezing IClock more than
            // DefaultSessionExpirationHours (8h) in the past makes CreateToken throw IDX12401 and
            // complete-auth silently returns the opaque failure DTO instead of a token.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var options = new SessionTokenOptions();
            var sut = BuildSut(crypto, RealSessionTokenService(Clock, options), MerchantConfigWithActor(true));

            var before = DateTime.UtcNow;
            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));
            var after = DateTime.UtcNow;

            var jwt = DecryptSessionToken(result.SessionToken!, options);

            // exp is IClock-driven, exactly.
            jwt.ValidTo.ShouldBe(FrozenNow.AddHours(8), TimeSpan.FromSeconds(1));

            // nbf and iat are wall-clock driven: they land inside the window this test just measured,
            // which FrozenNow (captured at static init) generally is NOT.
            jwt.ValidFrom.ShouldBeInRange(before.AddSeconds(-1), after.AddSeconds(1));

            var iat = DateTimeOffset.FromUnixTimeSeconds(long.Parse(jwt.Claims.Single(c => c.Type == "iat").Value)).UtcDateTime;
            iat.ShouldBeInRange(before.AddSeconds(-1), after.AddSeconds(1));
        }

        [Fact]
        public async Task Characterization_CompleteAuth_SessionTokenIsAFiveSegmentJwe_ReadJwtTokenSeesNoClaims()
        {
            // The payload is encrypted (Aes256KW + Aes256CbcHmacSha512 over SHA256(SecretKey)). Any claim
            // assertion MUST go through ValidateToken with TokenDecryptionKey set — ReadJwtToken alone
            // silently returns an EMPTY claim set, which makes naive assertions vacuously pass or fail.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var options = new SessionTokenOptions();
            var sut = BuildSut(crypto, RealSessionTokenService(Clock, options), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.SessionToken!.Split('.').Length.ShouldBe(5);

            var read = new JwtSecurityTokenHandler().ReadJwtToken(result.SessionToken);
            read.InnerToken.ShouldBeNull();
            read.Claims.Count().ShouldBe(0);

            // ...whereas decrypting reveals the real claim set.
            DecryptSessionToken(result.SessionToken, options).Claims.Count().ShouldBe(11);
        }

        // -----------------------------------------------------------------------------------------------
        // CA-04 — clientType comes from the persisted Terminal.IsSoftPos flag, not from the flow.
        // -----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData(false, "ClassicPOS")]
        [InlineData(true, "SoftPOS")]
        public async Task Characterization_CompleteAuth_ClientTypeClaimIsDerivedFromTheIsSoftPosFlag(bool isSoftPos, string expectedClientType)
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem(), isSoftPos: isSoftPos);
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            Dictionary<string, string>? capturedClaims = null;
            int capturedHours = -1;
            tokens.GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                  .Returns(ci =>
                  {
                      capturedHours = ci.ArgAt<int>(1);
                      capturedClaims = ci.Arg<Dictionary<string, string>>();
                      return Task.FromResult(new SessionTokenInfo { Id = Guid.NewGuid(), Token = "t", ExpiresAt = FrozenNow.AddHours(8) });
                  });

            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeTrue();
            capturedHours.ShouldBe(8);
            capturedClaims.ShouldNotBeNull();
            capturedClaims!.Count.ShouldBe(1);
            capturedClaims[ClientTypeConsts.ClaimName].ShouldBe(expectedClientType);
        }

        // -----------------------------------------------------------------------------------------------
        // CA-06 / CA-07 — a bad signature yields the opaque failure DTO and burns the challenge.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CompleteAuth_SignatureFromAnotherKey_ReturnsOpaqueFailureDtoAndMarksChallengeFailed()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            using var attacker = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(
                terminal.Id, Request(challenge.Id, SignChallenge(attacker, challengeData)));

            // No exception reaches the caller; the action returns a DTO, so the HTTP status is 200.
            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            result.ErrorMessage.ShouldBe("Authentication process failed");
            result.TrustLevel.ShouldBe("LOW");
            result.AuthenticatedAt.ShouldBe(FrozenNow);
            result.SessionToken.ShouldBeNull();
            result.ExpiresAt.ShouldBeNull();
            result.SessionId.ShouldBeNull();
            result.NextAction.ShouldBeNull();
            result.Permissions.ShouldBeEmpty();
            result.Id.ShouldBe(Guid.Empty);

            challenge.Status.ShouldBe("FAILED");
            await tokens.DidNotReceive().GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        [Fact]
        public async Task Characterization_CompleteAuth_NonBase64Signature_IsIndistinguishableFromAWrongSignature()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, "!!!not-base64!!!"));

            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            result.TrustLevel.ShouldBe("LOW");
            challenge.Status.ShouldBe("FAILED");
        }

        // -----------------------------------------------------------------------------------------------
        // CA-08 / CA-09 / CA-10 / CA-11 — the remaining rejections, and what each does to the challenge.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CompleteAuth_ChallengeBelongingToAnotherTerminal_IsRefusedWithoutBurningTheChallenge()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminalId: Guid.NewGuid(), challengeData: challengeData);   // someone else's

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");

            // This branch does NOT burn the challenge — its status is left untouched.
            challenge.Status.ShouldBe("PENDING");
        }

        [Fact]
        public async Task Characterization_CompleteAuth_ExpiredChallenge_IsPersistedAsExpiredAndRefused()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData, expiresAt: FrozenNow.AddSeconds(-1));

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            challenge.Status.ShouldBe("EXPIRED");
            await Challenges.Received().UpdateAsync(challenge, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Characterization_CompleteAuth_ExpiryIsStrictlyLessThanClockNow_WithNoSkewAllowance()
        {
            // ExpiresAt exactly equal to IClock.Now is still considered VALID (the comparison is `<`).
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData, expiresAt: FrozenNow);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            tokens.GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                  .Returns(Task.FromResult(new SessionTokenInfo { Id = Guid.NewGuid(), Token = "t", ExpiresAt = FrozenNow.AddHours(8) }));

            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeTrue();
            challenge.Status.ShouldBe("COMPLETED");
        }

        [Theory]
        [InlineData("COMPLETED")]
        [InlineData("FAILED")]
        [InlineData("EXPIRED")]
        [InlineData("CANCELLED")]
        public async Task Characterization_CompleteAuth_NonPendingChallenge_IsRefusedAndItsStatusIsLeftUnchanged(string status)
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData, status: status);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            challenge.Status.ShouldBe(status);
            await tokens.DidNotReceive().GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        [Fact]
        public async Task Characterization_CompleteAuth_ActorDisabledBetweenInitiateAndComplete_IsRefusedBeforeTheSignatureIsChecked()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(false));

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            result.TrustLevel.ShouldBe("LOW");

            // Rejected BEFORE the signature check, so the (perfectly valid) challenge is left PENDING.
            challenge.Status.ShouldBe("PENDING");
            await tokens.DidNotReceive().GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());
        }

        // -----------------------------------------------------------------------------------------------
        // CA-12 — the Actor re-check fails OPEN: a MerchantConfig outage still mints a token.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_CompleteAuth_UnreachableMerchantConfig_FailsOpen_AndStillIssuesASessionToken()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            tokens.GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                  .Returns(Task.FromResult(new SessionTokenInfo { Id = Guid.NewGuid(), Token = "t", ExpiresAt = FrozenNow.AddHours(8) }));

            var sut = BuildSut(crypto, tokens, MerchantConfigUnreachable());

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeTrue();
            result.SessionToken.ShouldBe("t");
            challenge.Status.ShouldBe("COMPLETED");
        }

        [Fact]
        public async Task Characterization_CompleteAuth_UnresolvableActor_FailsOpen_AndStillIssuesASessionToken()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            var tokens = Substitute.For<ISessionTokenService>();
            tokens.GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                  .Returns(Task.FromResult(new SessionTokenInfo { Id = Guid.NewGuid(), Token = "t", ExpiresAt = FrozenNow.AddHours(8) }));

            var sut = BuildSut(crypto, tokens, MerchantConfigWithActor(null));

            (await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, SignChallenge(rsa, challengeData))))
                .Success.ShouldBeTrue();
        }

        // -----------------------------------------------------------------------------------------------
        // CA-13 — every failure collapses into ONE indistinguishable response.
        // -----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("bad-signature")]
        [InlineData("non-base64-signature")]
        [InlineData("wrong-terminal")]
        [InlineData("expired")]
        [InlineData("not-pending")]
        [InlineData("actor-disabled")]
        [InlineData("unknown-terminal")]
        [InlineData("unknown-challenge")]
        public async Task Characterization_CompleteAuth_EveryFailureReturnsTheSameOpaqueDto(string scenario)
        {
            // The specific reason exists ONLY in the server log and in the "AUTHENTICATION_COMPLETION_FAILED"
            // security event. The persisted challenge status is the only externally observable discriminator.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            using var attacker = RSA.Create(2048);

            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);

            var owner = scenario == "wrong-terminal" ? Guid.NewGuid() : terminal.Id;
            var expiresAt = scenario == "expired" ? FrozenNow.AddMinutes(-1) : FrozenNow.AddMinutes(5);
            var status = scenario == "not-pending" ? "COMPLETED" : AuthChallengeStatus.Pending;
            var challenge = MakeChallenge(owner, challengeData, status, expiresAt);

            var signature = scenario switch
            {
                "bad-signature" => SignChallenge(attacker, challengeData),
                "non-base64-signature" => "!!!not-base64!!!",
                _ => SignChallenge(rsa, challengeData)
            };

            if (scenario != "unknown-terminal")
            {
                GivenTerminal(terminal);
            }
            else
            {
                Terminals.GetAsync(terminal.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                         .Returns<Terminal>(_ => throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(Terminal), terminal.Id));
            }

            if (scenario != "unknown-challenge")
            {
                GivenChallenge(challenge);
            }
            else
            {
                Challenges.GetAsync(challenge.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                          .Returns<AuthChallenge>(_ => throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(AuthChallenge), challenge.Id));
            }

            var mcs = scenario == "actor-disabled" ? MerchantConfigWithActor(false) : MerchantConfigWithActor(true);
            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), mcs);

            var result = await sut.CompleteAuthenticationAsync(terminal.Id, Request(challenge.Id, signature));

            result.Success.ShouldBeFalse();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");
            result.ErrorMessage.ShouldBe("Authentication process failed");
            result.TrustLevel.ShouldBe("LOW");
            result.AuthenticatedAt.ShouldBe(FrozenNow);
            result.SessionToken.ShouldBeNull();
            result.ExpiresAt.ShouldBeNull();
            result.SessionId.ShouldBeNull();
            result.NextAction.ShouldBeNull();
            result.TerminalCode.ShouldBeNull();
            result.PdvCode.ShouldBeNull();
            result.Permissions.ShouldBeEmpty();
            result.Id.ShouldBe(Guid.Empty);
        }
    }
}
