// =====================================================================================================
// CHARACTERIZATION TESTS — S0.2 (enrolment & authentication), cryptographic primitives.
//
// These tests describe the behaviour the production code has TODAY. They are expected to be GREEN.
// They are NOT a specification of desired behaviour: several of the values pinned below (the imprint
// composite format, the "sign the Base64 TEXT" signature contract, ArgumentException-instead-of-
// BusinessException on a blank serial) are recorded exactly as they behave right now.
//
// A FAILURE HERE MEANS ONE OF TWO THINGS:
//   (a) a real regression was introduced in CryptographyService, or
//   (b) somebody deliberately changed the behaviour — in which case the change AND this file must be
//       reviewed together, and the new expectation written down consciously.
// Never "fix" a red test here by loosening the assertion.
//
// Covers spec items CR-01..CR-05 and CA-14.
// =====================================================================================================

using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class CryptographyServiceCharacterizationTests
    {
        private const string TestVersion = "v1.0";
        private const string TestSalt = "unit-test-salt";

        /// <summary>Base64(SHA-256("v1.0|TPE-001|AA:BB:CC:DD:EE:FF|unit-test-salt")).</summary>
        private const string ImprintWithMac = "cmypR7ttrl4oY7wetcnM25ZVvvXe8V60f4t34QJcF5A=";

        /// <summary>Base64(SHA-256("v1.0|TPE-001||unit-test-salt")) — note the EMPTY third segment.</summary>
        private const string ImprintWithoutMac = "IpA2W5aDg93LRNx7X40XdgwiD7NSFNAvN9nBDwPbJRg=";

        private static CryptographyService CreateSut(string salt = TestSalt, string version = TestVersion)
            => new CryptographyService(
                Substitute.For<ILogger<CryptographyService>>(),
                Options.Create(new HardwareImprintOptions { Version = version, Salt = salt }));

        private static string Sha256Base64(string s)
            => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

        // -------------------------------------------------------------------------------------------
        // CR-01 — the imprint formula, pinned to literal output.
        // -------------------------------------------------------------------------------------------

        [Fact]
        public void Characterization_GenerateHardwareImprint_IsBase64Sha256OfPipeJoinedVersionSerialMacSalt()
        {
            var sut = CreateSut();

            var imprint = sut.GenerateHardwareImprint("TPE-001", "AA:BB:CC:DD:EE:FF");

            // The exact wire value a terminal must reproduce.
            imprint.ShouldBe(ImprintWithMac);

            // ...and the formula that produces it, written out so the shape is documented, not just the hash.
            imprint.ShouldBe(Sha256Base64("v1.0|TPE-001|AA:BB:CC:DD:EE:FF|unit-test-salt"));

            // Base64 of a 32-byte SHA-256 digest.
            imprint.Length.ShouldBe(44);
            Convert.FromBase64String(imprint).Length.ShouldBe(32);
        }

        [Fact]
        public void Characterization_GenerateHardwareImprint_SeparatorIsPipe_AndFieldOrderIsVersionSerialMacSalt()
        {
            var sut = CreateSut();

            // Swapping any two fields must produce a different digest — proves the order is load-bearing.
            var canonical = sut.GenerateHardwareImprint("TPE-001", "AA:BB:CC:DD:EE:FF");

            canonical.ShouldNotBe(Sha256Base64("v1.0|AA:BB:CC:DD:EE:FF|TPE-001|unit-test-salt"));
            canonical.ShouldNotBe(Sha256Base64("TPE-001|v1.0|AA:BB:CC:DD:EE:FF|unit-test-salt"));
            canonical.ShouldNotBe(Sha256Base64("v1.0-TPE-001-AA:BB:CC:DD:EE:FF-unit-test-salt"));
        }

        // -------------------------------------------------------------------------------------------
        // CR-02 — a null/whitespace MAC collapses to an EMPTY SEGMENT, it is not removed.
        // -------------------------------------------------------------------------------------------

        [Fact]
        public void Characterization_GenerateHardwareImprint_NullMacBecomesEmptySegment_NotRemovedSegment()
        {
            var sut = CreateSut();

            var withNullMac = sut.GenerateHardwareImprint("TPE-001", null!);

            withNullMac.ShouldBe(ImprintWithoutMac);
            withNullMac.ShouldBe(Sha256Base64("v1.0|TPE-001||unit-test-salt"));

            // If the segment were dropped instead of emptied this would have been the value:
            withNullMac.ShouldNotBe(Sha256Base64("v1.0|TPE-001|unit-test-salt"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t")]
        public void Characterization_GenerateHardwareImprint_NullEmptyAndWhitespaceMacAllProduceTheSameImprint(string? mac)
        {
            var sut = CreateSut();

            sut.GenerateHardwareImprint("TPE-001", mac!).ShouldBe(ImprintWithoutMac);
        }

        // -------------------------------------------------------------------------------------------
        // CR-03 — serial / MAC / salt are trimmed; the version is interpolated verbatim.
        // -------------------------------------------------------------------------------------------

        [Fact]
        public void Characterization_GenerateHardwareImprint_TrimsSerialAndMac()
        {
            var sut = CreateSut();

            sut.GenerateHardwareImprint("  TPE-001  ", "  AA:BB:CC:DD:EE:FF  ").ShouldBe(ImprintWithMac);
            sut.GenerateHardwareImprint("TPE-001\t", "\nAA:BB:CC:DD:EE:FF").ShouldBe(ImprintWithMac);
        }

        [Fact]
        public void Characterization_GenerateHardwareImprint_TrimsSalt()
        {
            CreateSut(salt: "   unit-test-salt   ")
                .GenerateHardwareImprint("TPE-001", "AA:BB:CC:DD:EE:FF")
                .ShouldBe(ImprintWithMac);
        }

        [Fact]
        public void Characterization_GenerateHardwareImprint_DoesNotTrimTheVersion()
        {
            // Version is interpolated verbatim, so a padded version changes the digest.
            CreateSut(version: " v1.0 ")
                .GenerateHardwareImprint("TPE-001", "AA:BB:CC:DD:EE:FF")
                .ShouldBe(Sha256Base64(" v1.0 |TPE-001|AA:BB:CC:DD:EE:FF|unit-test-salt"));
        }

        // -------------------------------------------------------------------------------------------
        // CR-04 — a blank serial throws ArgumentException, NOT BusinessException.
        // -------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Characterization_GenerateHardwareImprint_BlankSerial_ThrowsArgumentExceptionNotBusinessException(string? serial)
        {
            var sut = CreateSut();

            var ex = Should.Throw<ArgumentException>(() => sut.GenerateHardwareImprint(serial!, "AA:BB:CC:DD:EE:FF"));

            ex.ParamName.ShouldBe("serialNumber");
            ex.Message.ShouldBe("Serial number cannot be empty. (Parameter 'serialNumber')");
            ex.ShouldNotBeOfType<Volo.Abp.BusinessException>();
        }

        // -------------------------------------------------------------------------------------------
        // CR-05 — VerifyTerminalImprint recomputes and compares with ordinal string equality.
        // -------------------------------------------------------------------------------------------

        [Fact]
        public void Characterization_VerifyTerminalImprint_ReturnsTrueOnlyForTheRecomputedValue()
        {
            var sut = CreateSut();

            sut.VerifyTerminalImprint("TPE-001", "AA:BB:CC:DD:EE:FF", ImprintWithMac).ShouldBeTrue();
            sut.VerifyTerminalImprint("TPE-001", "AA:BB:CC:DD:EE:FF", ImprintWithoutMac).ShouldBeFalse();
            sut.VerifyTerminalImprint("TPE-001", "AA:BB:CC:DD:EE:FF", "not-the-imprint").ShouldBeFalse();
            sut.VerifyTerminalImprint("TPE-001", "AA:BB:CC:DD:EE:FF", string.Empty).ShouldBeFalse();
            sut.VerifyTerminalImprint("TPE-001", "AA:BB:CC:DD:EE:FF", null!).ShouldBeFalse();
        }

        [Fact]
        public void Characterization_VerifyTerminalImprint_ComparisonIsCaseSensitiveOrdinal()
        {
            var sut = CreateSut();

            // Same Base64 with a single letter case-flipped must NOT match.
            var flipped = char.IsUpper(ImprintWithMac[0])
                ? char.ToLowerInvariant(ImprintWithMac[0]) + ImprintWithMac.Substring(1)
                : char.ToUpperInvariant(ImprintWithMac[0]) + ImprintWithMac.Substring(1);

            sut.VerifyTerminalImprint("TPE-001", "AA:BB:CC:DD:EE:FF", flipped).ShouldBeFalse();
        }

        [Fact]
        public void Characterization_VerifyTerminalImprint_InheritsTheBlankSerialThrow_ItDoesNotReturnFalse()
        {
            var sut = CreateSut();

            Should.Throw<ArgumentException>(() => sut.VerifyTerminalImprint(string.Empty, "AA:BB:CC:DD:EE:FF", "anything"))
                  .Message.ShouldBe("Serial number cannot be empty. (Parameter 'serialNumber')");
        }

        // -------------------------------------------------------------------------------------------
        // CA-14 — the RSA signature contract: SHA256withRSA (PKCS#1 v1.5) over the UTF-8 bytes of the
        //         Base64 challenge STRING (not over the decoded challenge bytes).
        // -------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyRSASignature_AcceptsSha256RsaPkcs1OverUtf8BytesOfTheBase64Text()
        {
            var sut = CreateSut();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var challengeData = await sut.GenerateRandomChallengeAsync(256);
            var signature = Convert.ToBase64String(
                rsa.SignData(Encoding.UTF8.GetBytes(challengeData), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

            // A 2048-bit PKCS#1 signature is 256 bytes -> 344 Base64 characters.
            signature.Length.ShouldBe(344);
            Convert.FromBase64String(signature).Length.ShouldBe(256);

            (await sut.VerifyRSASignatureAsync(challengeData, signature, pem)).ShouldBeTrue();
        }

        [Fact]
        public async Task Characterization_VerifyRSASignature_SigningTheDecodedBytesInsteadOfTheBase64TextFails()
        {
            var sut = CreateSut();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var challengeData = await sut.GenerateRandomChallengeAsync(256);

            var signatureOverDecodedBytes = Convert.ToBase64String(
                rsa.SignData(Convert.FromBase64String(challengeData), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

            (await sut.VerifyRSASignatureAsync(challengeData, signatureOverDecodedBytes, pem)).ShouldBeFalse();
        }

        [Fact]
        public async Task Characterization_VerifyRSASignature_AcceptsBothSpkiAndPkcs1PemHeaders()
        {
            var sut = CreateSut();
            using var rsa = RSA.Create(2048);

            var spkiPem = rsa.ExportSubjectPublicKeyInfoPem();   // -----BEGIN PUBLIC KEY-----
            var pkcs1Pem = rsa.ExportRSAPublicKeyPem();          // -----BEGIN RSA PUBLIC KEY-----

            spkiPem.ShouldStartWith("-----BEGIN PUBLIC KEY-----");
            pkcs1Pem.ShouldStartWith("-----BEGIN RSA PUBLIC KEY-----");

            var challengeData = await sut.GenerateRandomChallengeAsync(256);
            var signature = Convert.ToBase64String(
                rsa.SignData(Encoding.UTF8.GetBytes(challengeData), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

            (await sut.VerifyRSASignatureAsync(challengeData, signature, spkiPem)).ShouldBeTrue();
            (await sut.VerifyRSASignatureAsync(challengeData, signature, pkcs1Pem)).ShouldBeTrue();
        }

        [Fact]
        public async Task Characterization_VerifyRSASignature_RejectsTamperedDataAndForeignKey()
        {
            var sut = CreateSut();
            using var rsa = RSA.Create(2048);
            using var otherRsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var challengeData = await sut.GenerateRandomChallengeAsync(256);
            var signature = Convert.ToBase64String(
                rsa.SignData(Encoding.UTF8.GetBytes(challengeData), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

            // Same signature, different payload.
            var tampered = await sut.GenerateRandomChallengeAsync(256);
            (await sut.VerifyRSASignatureAsync(tampered, signature, pem)).ShouldBeFalse();

            // Same payload, signature from a different private key.
            var foreignSignature = Convert.ToBase64String(
                otherRsa.SignData(Encoding.UTF8.GetBytes(challengeData), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
            (await sut.VerifyRSASignatureAsync(challengeData, foreignSignature, pem)).ShouldBeFalse();
        }

        [Fact]
        public async Task Characterization_VerifyRSASignature_NonBase64Signature_ReturnsFalseInsteadOfThrowing()
        {
            var sut = CreateSut();
            using var rsa = RSA.Create(2048);

            var challengeData = await sut.GenerateRandomChallengeAsync(256);

            (await sut.VerifyRSASignatureAsync(challengeData, "!!!not-base64!!!", rsa.ExportSubjectPublicKeyInfoPem()))
                .ShouldBeFalse();
        }

        [Theory]
        [InlineData(null, "sig", "pem")]
        [InlineData("", "sig", "pem")]
        [InlineData("data", null, "pem")]
        [InlineData("data", "", "pem")]
        [InlineData("data", "sig", null)]
        [InlineData("data", "sig", "")]
        public async Task Characterization_VerifyRSASignature_NullOrEmptyArguments_ReturnFalseRatherThanThrow(
            string? data, string? signature, string? pem)
        {
            var sut = CreateSut();

            (await sut.VerifyRSASignatureAsync(data!, signature!, pem!)).ShouldBeFalse();
        }

        [Fact]
        public async Task Characterization_VerifyRSASignature_UnparseablePem_ReturnsFalse()
        {
            var sut = CreateSut();

            (await sut.VerifyRSASignatureAsync("data", Convert.ToBase64String(new byte[256]), "NOT-A-PEM"))
                .ShouldBeFalse();
        }

        // -------------------------------------------------------------------------------------------
        // Challenge generation byte layout (backs IA-01: 256 random + 8 timestamp + 16 nonce = 280 bytes).
        // -------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_GenerateRandomChallenge_AppendsEightByteTimestampAndSixteenByteNonce()
        {
            var sut = CreateSut();

            var challenge = await sut.GenerateRandomChallengeAsync(256);

            challenge.Length.ShouldBe(376);
            Convert.FromBase64String(challenge).Length.ShouldBe(256 + 8 + 16);

            // Two consecutive challenges never collide (random block + Guid nonce).
            (await sut.GenerateRandomChallengeAsync(256)).ShouldNotBe(challenge);
        }

        [Theory]
        [InlineData(15)]
        [InlineData(1025)]
        public async Task Characterization_GenerateRandomChallenge_OutOfRangeLength_ThrowsArgumentException(int length)
        {
            var sut = CreateSut();

            var ex = await Should.ThrowAsync<ArgumentException>(sut.GenerateRandomChallengeAsync(length));
            ex.ParamName.ShouldBe("lengthInBytes");
        }

        // -------------------------------------------------------------------------------------------
        // IA-12 backing: public-key validation failures are ArgumentException, not BusinessException.
        // -------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_ValidateRSAPublicKey_NonPem_ThrowsArgumentExceptionWithExactMessage()
        {
            var sut = CreateSut();

            var ex = await Should.ThrowAsync<ArgumentException>(sut.ValidateRSAPublicKeyAsync("NOT-A-PEM"));

            ex.Message.ShouldBe("Public key must be in PEM format");
            ex.ShouldNotBeOfType<Volo.Abp.BusinessException>();
        }

        [Fact]
        public async Task Characterization_ValidateRSAPublicKey_BlankKey_ThrowsArgumentExceptionNamingThePemParameter()
        {
            var sut = CreateSut();

            var ex = await Should.ThrowAsync<ArgumentException>(sut.ValidateRSAPublicKeyAsync("   "));

            ex.ParamName.ShouldBe("publicKeyPem");
            ex.Message.ShouldBe("Public key PEM cannot be null or empty (Parameter 'publicKeyPem')");
        }

        [Fact]
        public async Task Characterization_ValidateRSAPublicKey_KeyBelowTwoThousandFortyEightBits_ThrowsArgumentException()
        {
            var sut = CreateSut();
            using var weak = RSA.Create(1024);

            var ex = await Should.ThrowAsync<ArgumentException>(
                sut.ValidateRSAPublicKeyAsync(weak.ExportSubjectPublicKeyInfoPem()));

            ex.Message.ShouldBe("RSA key size 1024 is below minimum required 2048 bits");
        }

        [Fact]
        public async Task Characterization_ValidateRSAPublicKey_TwoThousandFortyEightBitKey_IsAccepted()
        {
            var sut = CreateSut();
            using var rsa = RSA.Create(2048);

            await sut.ValidateRSAPublicKeyAsync(rsa.ExportSubjectPublicKeyInfoPem());
        }
    }
}
