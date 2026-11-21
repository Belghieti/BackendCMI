// =====================================================================================================
// CHARACTERIZATION TESTS — S0.2, RSA challenge issuance
// (TPEAuthenticationAppService.InitiateAuthenticationAsync, POST .../{terminalId}/initiate-auth).
//
// These tests describe the behaviour the production code has TODAY. They are expected to be GREEN.
// Some of them pin behaviour that is known to be surprising and is recorded ON PURPOSE:
//   * the challenge row is inserted TWICE (IA-03);
//   * CreatedAt on the result is default(DateTime) at unit level (IA-04);
//   * the inherited EntityDto Id is always Guid.Empty on the wire (IA-05);
//   * two branches ship a whole SENTENCE as the BusinessException *Code* (IA-06, IA-11);
//   * a malformed/weak PEM escapes as ArgumentException -> HTTP 500, not a 400 (IA-12);
//   * the Actor check FAILS OPEN when MerchantConfig is unreachable (IA-08).
//
// A FAILURE HERE MEANS ONE OF TWO THINGS:
//   (a) a real regression in the challenge-issuance path, or
//   (b) somebody deliberately changed the behaviour — review the change AND this file together.
// Never "fix" a red test here by loosening the assertion.
//
// Covers spec items IA-01..IA-13.
// =====================================================================================================

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Authentication;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class InitiateAuthenticationCharacterizationTests : TpeAuthenticationCharacterizationTestBase
    {
        private static AuthenticationInitiationRequestDto Request(string imprint, string publicKey, string challengeType = "RSA_SIGNATURE")
            => new()
            {
                HardwareImprint = imprint,
                ChallengeType = challengeType,
                PublicKey = publicKey,
                RequestTimestamp = FrozenNow
            };

        private Task AssertNoChallengeInserted() =>
            Challenges.DidNotReceive().InsertAsync(Arg.Any<AuthChallenge>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

        // -----------------------------------------------------------------------------------------------
        // IA-01 / IA-02 / IA-03 / IA-04 / IA-05 — the happy path, field by field.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuth_HappyPath_ReturnsFullyPopulatedChallengeResult()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.InitiateAuthenticationAsync(
                terminal.Id,
                Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            // 256 random bytes + 8-byte unix timestamp + 16-byte Guid nonce = 280 bytes -> 376 Base64 chars.
            result.ChallengeData.Length.ShouldBe(376);
            Convert.FromBase64String(result.ChallengeData).Length.ShouldBe(280);

            // The requested challenge type is echoed back verbatim.
            result.ChallengeType.ShouldBe("RSA_SIGNATURE");

            result.ExpiresAt.ShouldBe(FrozenNow.AddMinutes(5));
            result.SecurityLevel.ShouldBe("HIGH");
            result.Instructions.ShouldBe("Sign the challenge data with your RSA private key using RSA_SIGNATURE");
            result.ChallengeId.ShouldNotBe(Guid.Empty);
        }

        [Fact]
        public async Task Characterization_InitiateAuth_EchoesTheRequestedChallengeTypeIntoInstructionsAndResult()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            // No validation of ChallengeType is performed — whatever is sent comes back.
            var result = await sut.InitiateAuthenticationAsync(
                terminal.Id,
                Request(crypto.GenerateHardwareImprint(Serial, Mac), pem, challengeType: "BIOMETRIC"));

            result.ChallengeType.ShouldBe("BIOMETRIC");
            result.Instructions.ShouldBe("Sign the challenge data with your RSA private key using BIOMETRIC");
        }

        [Fact]
        public async Task Characterization_InitiateAuth_PersistsPendingChallengeWithPlaceholderResponseData()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            AuthChallenge? captured = null;
            await Challenges.InsertAsync(Arg.Do<AuthChallenge>(c => captured = c), Arg.Any<bool>(), Arg.Any<CancellationToken>());
            Challenges.ClearReceivedCalls();

            var result = await sut.InitiateAuthenticationAsync(
                terminal.Id,
                Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            captured.ShouldNotBeNull();
            captured!.Id.ShouldBe(result.ChallengeId);
            captured.TerminalId.ShouldBe(terminal.Id);
            captured.ChallengeType.ShouldBe("RSA_SIGNATURE");
            captured.ChallengeData.ShouldBe(result.ChallengeData);
            captured.Status.ShouldBe("PENDING");
            captured.ExpiresAt.ShouldBe(FrozenNow.AddMinutes(5));

            // "NON" is a placeholder that exists ONLY because AuthChallengeManager.CreateAsync runs
            // Check.NotNullOrWhiteSpace on responseData. It is not a business value.
            captured.ResponseData.ShouldBe("NON");
        }

        [Fact]
        public async Task Characterization_InitiateAuth_InsertsTheChallengeTwice()
        {
            // AuthChallengeManager.CreateAsync already calls InsertAsync, and the app service calls it
            // again immediately afterwards. Harmless against EF (the entity is already tracked as Added)
            // but any repository double must expect TWO calls.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));
            Challenges.ClearReceivedCalls();

            await sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            Challenges.ReceivedCalls()
                      .Count(c => c.GetMethodInfo().Name == nameof(IAuthChallengeRepository.InsertAsync))
                      .ShouldBe(2);
        }

        [Fact]
        public async Task Characterization_InitiateAuth_CreatedAtIsDefaultDateTime_BecauseItComesFromEfAuditingNotTheClock()
        {
            // result.CreatedAt is copied from AuthChallenge.CreationTime, which only EF's audit property
            // setter populates on SaveChanges. At unit level it is therefore 0001-01-01T00:00:00.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.CreatedAt.ShouldBe(default(DateTime));
            result.CreatedAt.ShouldNotBe(FrozenNow);
        }

        [Fact]
        public async Task Characterization_InitiateAuth_InheritedEntityDtoId_IsAlwaysGuidEmpty()
        {
            // AuthenticationInitiationResultDtoBase extends EntityDto<Guid> but the service only sets
            // ChallengeId. Consumers reading `id` off the wire always get an all-zero Guid.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var result = await sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.Id.ShouldBe(Guid.Empty);
            result.ChallengeId.ShouldNotBe(Guid.Empty);
        }

        // -----------------------------------------------------------------------------------------------
        // IA-06 — a soft-deleted terminal is rejected with a SENTENCE as the exception Code.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuth_SoftDeletedTerminal_ThrowsBusinessExceptionWhoseCodeIsASentence()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            terminal.IsDeleted = true;
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem)));

            // BusinessException's single-argument ctor assigns to Code, NOT Message.
            ex.Code.ShouldBe($"Terminal {terminal.Id} is deleted");
            ex.Message.ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");
            DataOf(ex).ShouldBeEmpty();

            await AssertNoChallengeInserted();
        }

        // -----------------------------------------------------------------------------------------------
        // IA-07 / IA-08 — the companion Actor check: fail CLOSED only on a definitive "disabled".
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuth_DefinitivelyDisabledActor_ThrowsTerminalNotActive()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(false));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem)));

            ex.Code.ShouldBe("TERMINAL_NOT_ACTIVE");
            DataOf(ex).Keys.ShouldBe(new[] { "TerminalId" });
            ex.Data["TerminalId"].ShouldBe(terminal.Id);

            await AssertNoChallengeInserted();
        }

        [Fact]
        public async Task Characterization_InitiateAuth_DisabledActorCheckRunsBeforeTheImprintCheck()
        {
            // Both are wrong; the Actor rejection is the one the caller sees.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(false));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request("definitely-not-the-imprint", pem)));

            ex.Code.ShouldBe("TERMINAL_NOT_ACTIVE");
        }

        [Fact]
        public async Task Characterization_InitiateAuth_UnreachableMerchantConfig_FailsOpen_AndStillIssuesAChallenge()
        {
            // A MerchantConfig outage must never brick every terminal login: the warning is logged and
            // the challenge is issued anyway. Only a definitively-resolved IsActive == false blocks.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigUnreachable());

            var result = await sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.ChallengeData.Length.ShouldBe(376);
            result.ChallengeId.ShouldNotBe(Guid.Empty);
        }

        [Fact]
        public async Task Characterization_InitiateAuth_UnresolvableActor_FailsOpen_AndStillIssuesAChallenge()
        {
            // A null Actor (not found) is treated identically to a transport error: it does NOT block.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(null));

            var result = await sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.ChallengeData.Length.ShouldBe(376);
        }

        // -----------------------------------------------------------------------------------------------
        // IA-09 / IA-10 — hardware imprint validation.
        // -----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t")]
        public async Task Characterization_InitiateAuth_BlankHardwareImprint_ThrowsHardwareImprintMissing(string? imprint)
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(imprint!, pem)));

            // Distinct from INVALID_HARDWARE_IMPRINT.
            ex.Code.ShouldBe("HARDWARE_IMPRINT_MISSING");
            DataOf(ex).Keys.ShouldBe(new[] { "TerminalId" });
            ex.Data["TerminalId"].ShouldBe(terminal.Id);

            await AssertNoChallengeInserted();
        }

        [Fact]
        public async Task Characterization_InitiateAuth_NullHardwareImprint_LeaksArgumentNullExceptionFromTheFailureLogger()
        {
            // BASELINE OF A DEFECT, NOT AN ENDORSEMENT. ValidateTerminalAndImprintAsync does raise
            // HARDWARE_IMPRINT_MISSING for a null imprint — but the outer catch in
            // InitiateAuthenticationAsync then builds its security-event payload with
            // ComputeHash(input.HardwareImprint), and ComputeHash does Encoding.UTF8.GetBytes(input)
            // with no null guard. The ArgumentNullException from the LOGGING path therefore replaces
            // the BusinessException the caller should have seen, and ABP maps it to HTTP 500 not 400.
            // (An empty or whitespace imprint hashes fine, which is why only null behaves this way.)
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<ArgumentNullException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(null!, pem)));

            ex.ShouldNotBeOfType<BusinessException>();
            ex.ParamName.ShouldBe("s");

            await AssertNoChallengeInserted();
        }

        [Fact]
        public async Task Characterization_InitiateAuth_WrongHardwareImprint_ThrowsInvalidHardwareImprint()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request("not-the-imprint", pem)));

            ex.Code.ShouldBe("INVALID_HARDWARE_IMPRINT");
            DataOf(ex).Keys.ShouldBe(new[] { "TerminalId" });

            await AssertNoChallengeInserted();
        }

        [Fact]
        public async Task Characterization_InitiateAuth_ImprintIsRecomputed_TheStoredImprintColumnPlaysNoPart()
        {
            // The terminal row's Imprint column holds "ignored". Sending THAT value is rejected...
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            terminal.Imprint.ShouldBe(StoredImprintColumnValue);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(StoredImprintColumnValue, pem)));
            ex.Code.ShouldBe("INVALID_HARDWARE_IMPRINT");

            // ...while the RECOMPUTED value succeeds, even though it differs from the stored column.
            var result = await sut.InitiateAuthenticationAsync(
                terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            result.ChallengeId.ShouldNotBe(Guid.Empty);
            terminal.Imprint.ShouldBe(StoredImprintColumnValue);
        }

        [Fact]
        public async Task Characterization_InitiateAuth_ImprintComparisonIsOrdinal_CaseFlipIsRejected()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var correct = crypto.GenerateHardwareImprint(Serial, Mac);
            var caseFlipped = char.IsUpper(correct[0])
                ? char.ToLowerInvariant(correct[0]) + correct.Substring(1)
                : char.ToUpperInvariant(correct[0]) + correct.Substring(1);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(caseFlipped, pem)));

            ex.Code.ShouldBe("INVALID_HARDWARE_IMPRINT");
        }

        // -----------------------------------------------------------------------------------------------
        // IA-11 — the submitted public key must byte-match the stored one.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuth_PublicKeyDifferentFromStoredKey_ThrowsSentenceCodedBusinessException()
        {
            var crypto = RealCrypto();
            using var storedRsa = RSA.Create(2048);
            using var otherRsa = RSA.Create(2048);
            var terminal = MakeTerminal(publicKey: storedRsa.ExportSubjectPublicKeyInfoPem());
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(sut.InitiateAuthenticationAsync(
                terminal.Id,
                Request(crypto.GenerateHardwareImprint(Serial, Mac), otherRsa.ExportSubjectPublicKeyInfoPem())));

            ex.Code.ShouldBe("Public key does not match stored key");
            ex.Message.ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");
            DataOf(ex).ShouldBeEmpty();

            await AssertNoChallengeInserted();
        }

        [Fact]
        public async Task Characterization_InitiateAuth_PublicKeyComparisonIsRawStringEquality_WhitespaceDifferenceFails()
        {
            // The check is a plain `!=` on the raw strings, so an otherwise identical key with a trailing
            // newline is rejected.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem + "\n")));

            ex.Code.ShouldBe("Public key does not match stored key");
        }

        // -----------------------------------------------------------------------------------------------
        // IA-12 — a malformed or weak PEM escapes as ArgumentException (NOT BusinessException).
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuth_NonPemPublicKey_ThrowsArgumentExceptionNotBusinessException()
        {
            // Consequence: this bypasses every business-error path and ABP maps it to HTTP 500, not 400.
            var crypto = RealCrypto();
            var terminal = MakeTerminal(publicKey: "NOT-A-PEM");
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<ArgumentException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), "NOT-A-PEM")));

            ex.ShouldNotBeOfType<BusinessException>();
            ex.Message.ShouldBe("Public key must be in PEM format");

            await AssertNoChallengeInserted();
        }

        [Fact]
        public async Task Characterization_InitiateAuth_WeakRsaKey_ThrowsArgumentExceptionNotBusinessException()
        {
            var crypto = RealCrypto();
            using var weak = RSA.Create(1024);
            var pem = weak.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<ArgumentException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac), pem)));

            ex.ShouldNotBeOfType<BusinessException>();
            ex.Message.ShouldBe("RSA key size 1024 is below minimum required 2048 bits");

            await AssertNoChallengeInserted();
        }

        // -----------------------------------------------------------------------------------------------
        // IA-13 — a SoftPOS-shaped terminal (blank SerialNumber) cannot initiate auth at all.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_InitiateAuth_TerminalWithBlankSerialNumber_LeaksArgumentException()
        {
            // Unlike verify-reference there is NO catch-all conversion here, so the raw ArgumentException
            // from GenerateHardwareImprint escapes the app service and the controller.
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();
            var terminal = MakeTerminal(serialNumber: string.Empty, macAddress: null, publicKey: pem, isSoftPos: true);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            var ex = await Should.ThrowAsync<ArgumentException>(
                sut.InitiateAuthenticationAsync(terminal.Id, Request("any-imprint", pem)));

            ex.ShouldNotBeOfType<BusinessException>();
            ex.ParamName.ShouldBe("serialNumber");
            ex.Message.ShouldBe("Serial number cannot be empty. (Parameter 'serialNumber')");

            await AssertNoChallengeInserted();
        }
    }
}
