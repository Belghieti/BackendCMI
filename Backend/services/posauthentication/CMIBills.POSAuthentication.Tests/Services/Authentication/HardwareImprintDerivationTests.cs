// The hardware imprint is DERIVED, never read from the stored column.
//
// VerifyHardwareAsync was the one place in this service where Terminal.Imprint decided anything, and
// comparing against it was wrong twice over:
//
//   STALE - SetSoftPosDeviceCodeAsync changes SerialNumber without recomputing the stored imprint, so
//   a legitimately re-provisioned device reported "hardware imprint mismatch" forever after. A
//   tampering signal that fires on an ordinary admin action trains people to ignore it.
//
//   INCONSISTENT - four paths write that column in three different formats (44-char Base64 SHA-256
//   from the back office, 64-char hex from the AuthServer's SoftPOS binding, and a literal
//   IMPRINT_xxxxxxxx from the Excel importer), so the equality test compared values that were never
//   comparable with one another.
//
// The first test FAILS against the pre-change code. The base class already names the problem: its
// seeded column value is the constant StoredImprintColumnValue = "ignored", because every path that
// decides anything recomputes. VerifyHardwareAsync was the exception, and now is not.
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class HardwareImprintDerivationTests : TpeAuthenticationCharacterizationTestBase
    {
        private const string ImprintMismatch = "Hardware imprint mismatch";

        private TPEAuthenticationAppService BuildSutWithRealCrypto(out CryptographyService crypto)
        {
            crypto = RealCrypto();
            return BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));
        }

        /// <summary>
        /// A request whose device characteristics MATCH the seeded terminal, so the only thing these
        /// tests can move is the imprint verdict. ValidateDeviceCharacteristics dereferences this
        /// without a null check, so it must be supplied.
        /// </summary>
        private static HardwareVerificationRequestDto Request(
            string currentImprint, string serial = Serial, string? mac = Mac)
            => new()
            {
                CurrentImprint = currentImprint,
                DeviceCharacteristics = new DeviceCharacteristicsDto
                {
                    SerialNumber = serial,
                    MacAddress = mac
                }
            };

        /// <summary>
        /// A device re-provisioned through <c>SetSoftPosDeviceCodeAsync</c> has a SerialNumber that no
        /// longer matches its stored imprint. Presenting the imprint its hardware really produces must
        /// be accepted: nothing about that device was tampered with.
        ///
        /// <para>
        /// The seeded row carries <c>StoredImprintColumnValue</c> ("ignored"), which is exactly the
        /// stale-and-incomparable state the column is in across the fleet.
        /// </para>
        /// </summary>
        [Fact]
        public async Task AStoredImprintThatWentStale_DoesNotReportTampering()
        {
            var sut = BuildSutWithRealCrypto(out var crypto);
            var terminal = MakeTerminal();
            GivenTerminal(terminal);

            var result = await sut.VerifyHardwareAsync(
                terminal.Id, Request(crypto.GenerateHardwareImprint(Serial, Mac)));

            result.Discrepancies.ShouldNotContain(ImprintMismatch,
                "the imprint must be recomputed from SerialNumber + MacAddress rather than read from " +
                "the stored column, or every re-provisioned device reports tampering");
        }

        /// <summary>Genuinely different hardware still reports a mismatch - the signal is kept, not removed.</summary>
        [Fact]
        public async Task AnImprintFromDifferentHardware_StillReportsTampering()
        {
            var sut = BuildSutWithRealCrypto(out var crypto);
            var terminal = MakeTerminal();
            GivenTerminal(terminal);

            var result = await sut.VerifyHardwareAsync(
                terminal.Id, Request(crypto.GenerateHardwareImprint("A-DIFFERENT-SERIAL", Mac)));

            result.Discrepancies.ShouldContain(ImprintMismatch);
        }

        /// <summary>
        /// A SoftPOS row carries an empty serial by design, so there is no imprint to compare. Skipped
        /// rather than counted as a mismatch - otherwise every SoftPOS device would look tampered with,
        /// which is the same false signal wearing a different costume.
        /// </summary>
        [Fact]
        public async Task ARowWithNoSerialNumber_IsSkippedRatherThanReportedAsAMismatch()
        {
            var sut = BuildSutWithRealCrypto(out _);
            var terminal = MakeTerminal(serialNumber: string.Empty, isSoftPos: true);
            GivenTerminal(terminal);

            var result = await sut.VerifyHardwareAsync(
                terminal.Id, Request("ANYTHING-AT-ALL", serial: string.Empty));

            result.Discrepancies.ShouldNotContain(ImprintMismatch);
        }
    }
}
