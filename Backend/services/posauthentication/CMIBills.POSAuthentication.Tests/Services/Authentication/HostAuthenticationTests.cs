// =====================================================================================================
// EPIC 4 - S4.3, "authentication unchanged": one box, one challenge, one token, and never a token for
// a merchant standing on somebody else's hardware.
//
// The model this pins is the whole reason the multi-merchant design is affordable. A HOST is the only
// row on the box with a hardware identity, so it is the only row that can answer an RSA challenge, and
// the token it gets carries ITS terminal_id. A HOSTED row is named per request inside that session; it
// holds no keys, never authenticates and must never be handed a session of its own - otherwise every
// merchant on a box would be a separately revocable identity and revoking the box would stop meaning
// anything.
//
// Built on TpeAuthenticationCharacterizationTestBase, the same harness the S0.2 characterization tests
// use, so "unchanged for a standalone terminal" is measured against the same wiring that pinned it.
// =====================================================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Terminals;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class HostAuthenticationTests : TpeAuthenticationCharacterizationTestBase
    {
        private static AuthenticationInitiationRequestDto InitiationRequest(string imprint, string publicKey)
            => new()
            {
                HardwareImprint = imprint,
                ChallengeType = "RSA_SIGNATURE",
                PublicKey = publicKey,
                RequestTimestamp = FrozenNow
            };

        private static AuthenticationCompletionRequestDto CompletionRequest(Guid challengeId, string signature)
            => new()
            {
                ChallengeId = challengeId,
                Signature = signature,
                ResponseTimestamp = FrozenNow,
                ProtocolVersion = "1.0"
            };

        /// <summary>A box: hardware identity, no merchant of its own.</summary>
        private static Terminal MakeHost(string publicKey, string serialNumber = Serial)
        {
            var host = MakeTerminal(serialNumber: serialNumber, publicKey: publicKey);
            host.PdvId = null;
            host.Role.ShouldBe(TerminalRole.Host);
            return host;
        }

        /// <summary>
        /// One merchant on <paramref name="host"/>. Serial and imprint deliberately empty, which is the
        /// shape S3.1/S3.6 normalise a hosted row to.
        /// </summary>
        private static Terminal MakeHostedTerminal(Terminal host, string publicKey = "")
        {
            var hosted = MakeTerminal(serialNumber: string.Empty, macAddress: null, publicKey: publicKey);
            hosted.ParentTerminalId = host.Id;
            hosted.Role.ShouldBe(TerminalRole.Hosted);
            return hosted;
        }

        private Task AssertNoChallengeInserted() =>
            Challenges.DidNotReceive().InsertAsync(Arg.Any<AuthChallenge>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

        // ============================================================ the two roles that DO authenticate

        /// <summary>
        /// Restates locally what the S0.2 suite guards globally: a Standalone terminal - the entire
        /// fleet today - reaches the challenge exactly as it did before Epic 4. The hosted guard sits on
        /// a branch it never takes.
        /// </summary>
        [Fact]
        public async Task InitiateAuth_ForAStandaloneTerminal_StillYieldsAChallenge()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var terminal = MakeTerminal(publicKey: pem);
            terminal.Role.ShouldBe(TerminalRole.Standalone);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.InitiateAuthenticationAsync(
                terminal.Id, InitiationRequest(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.ChallengeId.ShouldNotBe(Guid.Empty);
            result.ExpiresAt.ShouldBe(FrozenNow.AddMinutes(5));
        }

        /// <summary>
        /// A HOST authenticates like any other box, and its null PdvId is not in the way: the login path
        /// has never looked at the merchant, only at the hardware.
        /// </summary>
        [Fact]
        public async Task InitiateAuth_ForAHost_YieldsAChallengeBoundToTheHost()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var host = MakeHost(pem);
            GivenTerminal(host);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            AuthChallenge? captured = null;
            await Challenges.InsertAsync(Arg.Do<AuthChallenge>(c => captured = c), Arg.Any<bool>(), Arg.Any<CancellationToken>());
            Challenges.ClearReceivedCalls();

            var result = await sut.InitiateAuthenticationAsync(
                host.Id, InitiationRequest(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.ChallengeId.ShouldNotBe(Guid.Empty);
            captured.ShouldNotBeNull();
            captured!.TerminalId.ShouldBe(host.Id);
        }

        // ============================================================ the role that must NEVER get a token

        /// <summary>
        /// A hosted row asking for a challenge is refused with a code that says why, and no challenge row
        /// is written - so complete-auth has nothing to complete.
        /// </summary>
        [Fact]
        public async Task InitiateAuth_ForAHostedTerminal_IsRefused_AndWritesNoChallenge()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var host = MakeHost(pem);
            var hosted = MakeHostedTerminal(host, publicKey: pem);
            GivenTerminal(hosted);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(sut.InitiateAuthenticationAsync(
                hosted.Id, InitiationRequest(crypto.GenerateHardwareImprint(Serial, Mac), pem)));

            ex.Code.ShouldBe("TERMINAL_IS_HOSTED");
            DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalId"] = hosted.Id,
                ["HostTerminalId"] = host.Id
            });

            await AssertNoChallengeInserted();
        }

        /// <summary>
        /// The refusal is about the ROLE, not about the empty serial a hosted row happens to carry.
        ///
        /// <para>
        /// Without the explicit guard this request would still fail - GenerateHardwareImprint throws on
        /// an empty serial - and it would look like the rule was being enforced. Give the hosted row a
        /// serial and a correct imprint and that accidental protection evaporates; this test is what
        /// stops anyone from deleting the guard on the grounds that "it already fails anyway".
        /// </para>
        /// </summary>
        [Fact]
        public async Task InitiateAuth_ForAHostedTerminalThatSomehowCarriesHardware_IsStillRefused()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var host = MakeHost(pem, serialNumber: "SN-BOX");
            var hosted = MakeHostedTerminal(host, publicKey: pem);
            hosted.SerialNumber = "SN-DRIFTED";
            hosted.MacAddress = Mac;
            GivenTerminal(hosted);

            // A perfectly valid imprint for the drifted hardware: the imprint check would have passed.
            var validImprint = crypto.GenerateHardwareImprint("SN-DRIFTED", Mac);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(hosted.Id, InitiationRequest(validImprint, pem)));

            ex.Code.ShouldBe("TERMINAL_IS_HOSTED");
            await AssertNoChallengeInserted();
        }

        /// <summary>
        /// THE hole the initiate-auth guard alone does not close, and the reason complete-auth checks the
        /// role again: a Standalone terminal takes a challenge, the back office then attaches it to a box
        /// (S3.6), and it comes back to complete the challenge it already holds. No token is minted.
        /// </summary>
        [Fact]
        public async Task CompleteAuth_ForATerminalAttachedToAHostAfterItsChallengeWasIssued_MintsNoToken()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);

            var host = MakeHost(rsa.ExportSubjectPublicKeyInfoPem(), serialNumber: "SN-BOX");
            var terminal = MakeTerminal(publicKey: rsa.ExportSubjectPublicKeyInfoPem());
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(terminal.Id, challengeData);

            GivenTerminal(terminal);
            GivenChallenge(challenge);

            // ... and between initiate and complete, the back office puts it on a box.
            terminal.ParentTerminalId = host.Id;
            terminal.Role.ShouldBe(TerminalRole.Hosted);

            var sessionTokens = Substitute.For<ISessionTokenService>();
            var sut = BuildSut(crypto, sessionTokens, MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(
                terminal.Id, CompletionRequest(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeFalse();
            result.SessionToken.ShouldBeNull();
            result.ErrorCode.ShouldBe("AUTHENTICATION_FAILED");

            await sessionTokens.DidNotReceive().GenerateSessionTokenAsync(
                Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>());

            // Refused BEFORE the challenge was consumed, so nothing about it was mutated either.
            challenge.Status.ShouldBe(AuthChallengeStatus.Pending);
            challenge.ResponseData.ShouldBe("NON");
        }

        // ============================================================ one box, one token

        /// <summary>
        /// One challenge, one response, one token - and the identity inside it is the HOST's. Every
        /// merchant on the box transacts inside this single session, named per request.
        /// </summary>
        [Fact]
        public async Task CompleteAuth_ForAHost_IssuesOneTokenWhoseTerminalIdIsTheHost()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);

            var host = MakeHost(rsa.ExportSubjectPublicKeyInfoPem());
            var hosted = MakeHostedTerminal(host);
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(host.Id, challengeData);

            GivenTerminal(host);
            GivenChallenge(challenge);

            var options = new SessionTokenOptions();
            var sut = BuildSut(crypto, RealSessionTokenService(Clock, options), MerchantConfigWithActor(true));

            var result = await sut.CompleteAuthenticationAsync(
                host.Id, CompletionRequest(challenge.Id, SignChallenge(rsa, challengeData)));

            result.Success.ShouldBeTrue();
            result.SessionToken.ShouldNotBeNullOrEmpty();

            var jwt = DecryptSessionToken(result.SessionToken!, options);
            jwt.Claims.Single(c => c.Type == "terminal_id").Value.ShouldBe(host.Id.ToString());
            jwt.Claims.Single(c => c.Type == "terminal_id").Value.ShouldNotBe(hosted.Id.ToString());

            // A box, not a phone: the clientType is still derived from IsSoftPos, untouched by hosting.
            jwt.Claims.Single(c => c.Type == "clientType").Value.ShouldBe(ClientTypeConsts.ClassicPos);
        }

        // ============================================================ revoking the box revokes everyone

        /// <summary>
        /// The consequence the model buys: because the box holds the only session, revoking it denies
        /// every merchant standing on it. Proven against a session store rather than a call count -
        /// after the revoke the host's own token no longer validates, and no merchant ever had one to
        /// fall back on.
        /// </summary>
        [Fact]
        public async Task RevokingTheHostsSession_LeavesNoSessionForAnyMerchantOnTheBox()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);

            var host = MakeHost(rsa.ExportSubjectPublicKeyInfoPem());
            var merchantA = MakeHostedTerminal(host);
            var merchantB = MakeHostedTerminal(host);
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(host.Id, challengeData);

            GivenTerminal(host);
            GivenChallenge(challenge);

            var store = new FakeSessionStore();
            var sut = BuildSut(crypto, store.Service, MerchantConfigWithActor(true));

            var authenticated = await sut.CompleteAuthenticationAsync(
                host.Id, CompletionRequest(challenge.Id, SignChallenge(rsa, challengeData)));

            authenticated.Success.ShouldBeTrue();
            var boxToken = authenticated.SessionToken!;

            // Exactly one session exists on the whole box, and it belongs to the host.
            store.LiveSessions.ShouldHaveSingleItem().TerminalId.ShouldBe(host.Id);

            (await sut.ValidateSessionAsync(host.Id, boxToken)).Success.ShouldBeTrue();

            (await sut.RevokeAllSessionsAsync(host.Id)).ShouldBe(1);

            // The box is out, and with it both merchants: neither ever had a session of its own.
            (await sut.ValidateSessionAsync(host.Id, boxToken)).ErrorCode.ShouldBe("INVALID_SESSION");
            store.LiveSessions.ShouldBeEmpty();
            store.LiveSessions.ShouldNotContain(s => s.TerminalId == merchantA.Id || s.TerminalId == merchantB.Id);
        }

        /// <summary>
        /// A merchant cannot borrow the box's token under its own id. The token names the host, and
        /// ValidateSessionAsync compares that name to the terminal being asked about - which is what
        /// forces the payment layer to identify a merchant per request instead of per session.
        /// </summary>
        [Fact]
        public async Task AHostedTerminal_CannotValidateTheBoxsTokenUnderItsOwnId()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);

            var host = MakeHost(rsa.ExportSubjectPublicKeyInfoPem());
            var merchant = MakeHostedTerminal(host);
            var challengeData = await crypto.GenerateRandomChallengeAsync(256);
            var challenge = MakeChallenge(host.Id, challengeData);

            GivenTerminal(host);
            GivenChallenge(challenge);

            var store = new FakeSessionStore();
            var sut = BuildSut(crypto, store.Service, MerchantConfigWithActor(true));

            var boxToken = (await sut.CompleteAuthenticationAsync(
                host.Id, CompletionRequest(challenge.Id, SignChallenge(rsa, challengeData)))).SessionToken!;

            var asMerchant = await sut.ValidateSessionAsync(merchant.Id, boxToken);

            asMerchant.Success.ShouldBeFalse();
            asMerchant.ErrorCode.ShouldBe("INVALID_SESSION");
        }

        /// <summary>
        /// A tiny session store behind a substituted <see cref="ISessionTokenService"/>: issue, look up,
        /// revoke-all. Enough to ask "does a session still exist?", which counting calls cannot answer.
        /// </summary>
        private sealed class FakeSessionStore
        {
            private readonly List<SessionTokenInfo> _sessions = new();

            public readonly ISessionTokenService Service = Substitute.For<ISessionTokenService>();

            public FakeSessionStore()
            {
                Service.GenerateSessionTokenAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Dictionary<string, string>>())
                       .Returns(ci =>
                       {
                           var issued = new SessionTokenInfo
                           {
                               Id = Guid.NewGuid(),
                               Token = "session-" + Guid.NewGuid().ToString("N"),
                               TerminalId = ci.ArgAt<Guid>(0),
                               CreatedAt = FrozenNow,
                               ExpiresAt = FrozenNow.AddHours(ci.ArgAt<int>(1))
                           };

                           _sessions.Add(issued);
                           return issued;
                       });

                Service.ValidateTokenAsync(Arg.Any<string>())
                       .Returns(ci => _sessions.SingleOrDefault(s => s.Token == ci.Arg<string>()));

                Service.RevokeAllTokensForTerminalAsync(Arg.Any<Guid>())
                       .Returns(ci =>
                       {
                           var terminalId = ci.Arg<Guid>();
                           var revoked = _sessions.RemoveAll(s => s.TerminalId == terminalId);
                           return revoked;
                       });
            }

            public IReadOnlyList<SessionTokenInfo> LiveSessions => _sessions;
        }
    }
}
