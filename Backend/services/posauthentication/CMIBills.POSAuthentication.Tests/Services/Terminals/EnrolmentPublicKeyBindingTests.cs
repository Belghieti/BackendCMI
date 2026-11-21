// ---------------------------------------------------------------------------------------------
//  D1 - anonymous public-key overwrite on enrolment (the headline defect), and
//  D3 - the single-terminal leg never checked the terminal's OWN Actor.
//
//  These are NOT characterization tests. They describe behaviour that did not exist before this
//  change and are the acceptance criteria for it.
//
//  THE DEFECT, in one paragraph. verify-reference is ANONYMOUS. The only thing standing in front of
//  it is the hardware imprint, which is Base64(SHA256(version|serial|mac|salt)) over a salt that
//  ships in configuration - so anyone holding a serial and a MAC can compute one. Both enrolment
//  legs then did `terminal.PublicKey = input.PublicKey` unconditionally. That is a complete device
//  impersonation primitive: post your own key, then pass the RSA challenge as that terminal. E4
//  added an activity gate to the host leg and closed a role-disclosure oracle, but neither touched
//  the write.
//
//  The rule these tests pin is trust-on-FIRST-use: bind when there is no key, no-op when it is the
//  same key, refuse when it is a different one - and, in that last case, the stored key is asserted
//  by RE-READING the row, not by looking at the object the call was handed.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class EnrolmentPublicKeyBindingTests
    {
        private readonly HostEnrolmentHarness _h = new();

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        private const string EnrolledKey =
            "-----BEGIN PUBLIC KEY-----THE-KEY-THIS-BOX-ENROLLED-WITH-----END PUBLIC KEY-----";

        private const string AttackerKey =
            "-----BEGIN PUBLIC KEY-----A-KEY-THE-ATTACKER-HOLDS-THE-PRIVATE-HALF-OF-----END PUBLIC KEY-----";

        /// <summary>Re-reads a row from the table, so an assertion cannot be satisfied by a stale object.</summary>
        private Terminal Reread(string externalTerminalId)
            => _h.Rows.Single(r => r.ExternalTerminalId == externalTerminalId);

        // ============================================================ D1, single-terminal leg

        [Fact]
        public async Task SingleTerminal_FirstEnrolment_BindsTheKey()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: "");
            _h.GivenPdv("PDV-A", MerchantA);

            var dto = await _h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: EnrolledKey, pdvCode: "PDV-A"));

            Reread("TRM-001").PublicKey.ShouldBe(EnrolledKey);
            dto.PublicKey.ShouldBe(EnrolledKey);
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(terminal);
        }

        /// <summary>
        /// Re-enrolling with the key already on file is the ordinary case - a terminal that reinstalls
        /// its app re-posts the same key - and it must stay a success. What it must NOT be is a write:
        /// no UpdateAsync, and therefore no movement in the audit columns.
        /// </summary>
        [Fact]
        public async Task SingleTerminal_ReEnrolmentWithTheSameKey_IsASuccessThatWritesNothing()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: EnrolledKey);
            _h.GivenPdv("PDV-A", MerchantA);

            var before = _h.SnapshotRows();

            var dto = await _h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: EnrolledKey, pdvCode: "PDV-A"));

            dto.ExternalTerminalId.ShouldBe("TRM-001");
            dto.PublicKey.ShouldBe(EnrolledKey);

            _h.SnapshotRows().ShouldBe(before);
            _h.Updated.ShouldBeEmpty();
            Reread("TRM-001").LastModificationTime.ShouldBeNull();
        }

        /// <summary>
        /// THE acceptance criterion. An anonymous caller who can compute the imprint - which is anyone
        /// holding the serial and the MAC - presents a key of their own and is refused, with the
        /// stored key untouched. Without this the caller owns the terminal.
        /// </summary>
        [Fact]
        public async Task SingleTerminal_AForeignKey_IsRefused_AndTheStoredKeyIsUnchanged()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: EnrolledKey);
            _h.GivenPdv("PDV-A", MerchantA);

            var before = _h.SnapshotRows();

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: AttackerKey, pdvCode: "PDV-A")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            ex.Data["TerminalCode"].ShouldBe("TRM-001");

            // Re-read: the row still carries the key it was enrolled with, and nothing else moved.
            Reread("TRM-001").PublicKey.ShouldBe(EnrolledKey);
            Reread("TRM-001").LastModificationTime.ShouldBeNull();
            _h.SnapshotRows().ShouldBe(before);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// Whitespace is not a key. A row that was provisioned with a blank PublicKey column - which is
        /// what the back office creates - is un-enrolled, not "enrolled with an empty key", so first
        /// use still binds instead of refusing everything forever.
        /// </summary>
        [Fact]
        public async Task SingleTerminal_AWhitespaceOnlyStoredKey_CountsAsUnenrolled()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: "   ");
            _h.GivenPdv("PDV-A", MerchantA);

            await _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: EnrolledKey, pdvCode: "PDV-A"));

            Reread("TRM-001").PublicKey.ShouldBe(EnrolledKey);
        }

        // ============================================ D1, key IDENTITY vs key SPELLING

        // The release audit against the live fleet (101 terminals, 98 with a key) is what put these
        // here. It found a terminal whose stored PublicKey is bare base64 with NO PEM armour, sitting
        // beside 97 that have it. Under a raw ordinal compare that box is locked out the moment its
        // app sends the armoured form of the very same key - refused as a "rebind attempt", recoverable
        // only by a back-office re-key. A public key has one identity and several legal spellings, and
        // the check has to be about the identity.

        private const string BareBase64Key =
            "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAxxWA0B4WPug4nqYJVbg2";

        private static string Armoured(string body, string newLine = "\n")
            => $"-----BEGIN PUBLIC KEY-----{newLine}{body}{newLine}-----END PUBLIC KEY-----{newLine}";

        public static TheoryData<string, string> SameKeyDifferentSpelling => new()
        {
            // stored (as the audit found it, or as an older app wrote it)   presented now
            { BareBase64Key,                      Armoured(BareBase64Key) },              // armour added
            { Armoured(BareBase64Key),            BareBase64Key },                        // armour removed
            { Armoured(BareBase64Key, "\n"),      Armoured(BareBase64Key, "\r\n") },      // line endings
            { Armoured(BareBase64Key),            Armoured(BareBase64Key) + "\n" },       // trailing newline
            { BareBase64Key,                      "  " + BareBase64Key + "  " },          // padding
        };

        [Theory]
        [MemberData(nameof(SameKeyDifferentSpelling))]
        public async Task ReEnrolment_TheSameKeyWrittenDifferently_IsNotARebind(string stored, string presented)
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: stored);
            _h.GivenPdv("PDV-A", MerchantA);

            var before = _h.SnapshotRows();

            // No refusal...
            await _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: presented, pdvCode: "PDV-A"));

            // ...and no write either: it is the key already on file, so this stays a pure no-op.
            Reread("TRM-001").PublicKey.ShouldBe(stored);
            _h.SnapshotRows().ShouldBe(before);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// The other side of the same coin, and the one that matters for security: normalising spelling
        /// must not normalise away a DIFFERENT key. Same armour, same shape, one character of key
        /// material changed - still refused.
        /// </summary>
        [Fact]
        public async Task ReEnrolment_ADifferentKeyInTheSameFormat_IsStillRefused()
        {
            var stored = Armoured(BareBase64Key);
            var foreignBody = "ZIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAxxWA0B4WPug4nqYJVbg2";

            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: stored);
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: Armoured(foreignBody), pdvCode: "PDV-A")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            Reread("TRM-001").PublicKey.ShouldBe(stored);
        }

        /// <summary>
        /// The audit also found 14 rows whose stored "key" is not key material at all - literal values
        /// like <c>string</c>, <c>qdfdqf</c> and <c>44</c>, left by testing. Those rows are locked to
        /// the re-key endpoint and MUST stay locked: normalisation has nothing to work with, so the
        /// comparison falls back to the ordinal one and a real key is still refused.
        /// </summary>
        [Theory]
        [InlineData("string")]
        [InlineData("qdfdqf")]
        [InlineData("44")]
        public async Task ReEnrolment_OverAStoredValueThatIsNotAKey_IsStillRefused(string junk)
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: junk);
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: Armoured(BareBase64Key), pdvCode: "PDV-A")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            Reread("TRM-001").PublicKey.ShouldBe(junk);
        }

        // ==================================================================== D1, host leg

        [Fact]
        public async Task Host_FirstEnrolment_BindsTheKey()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            var dto = await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: EnrolledKey, hosted: new[] { ("TRM-A", "PDV-A") }));

            Reread(host.ExternalTerminalId).PublicKey.ShouldBe(EnrolledKey);
            dto.HostedTerminals.Select(t => t.ExternalTerminalId).ShouldBe(new[] { "TRM-A" });
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(host);
        }

        [Fact]
        public async Task Host_ReEnrolmentWithTheSameKey_IsASuccessThatWritesNothing()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: EnrolledKey);
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            var before = _h.SnapshotRows();

            var dto = await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: EnrolledKey, hosted: new[] { ("TRM-A", "PDV-A") }));

            // Still a full, useful answer - the box learns its merchants back.
            dto.HostedTerminals.Select(t => t.ExternalTerminalId).ShouldBe(new[] { "TRM-A" });

            _h.SnapshotRows().ShouldBe(before);
            _h.Updated.ShouldBeEmpty();
            Reread(host.ExternalTerminalId).LastModificationTime.ShouldBeNull();
        }

        /// <summary>
        /// The same attack against a box, which is worth strictly more to an attacker: one key gets
        /// them every merchant standing on that hardware. Refused, and the merchants are untouched.
        /// </summary>
        [Fact]
        public async Task Host_AForeignKey_IsRefused_AndNeitherTheBoxNorItsMerchantsMove()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: EnrolledKey);
            var merchantA = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            var merchantB = _h.GivenHostedTerminal(host, "TRM-B", MerchantB);
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenPdv("PDV-B", MerchantB);

            var before = _h.SnapshotRows();

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: AttackerKey,
                    hosted: new[] { ("TRM-A", "PDV-A"), ("TRM-B", "PDV-B") })));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");

            Reread(host.ExternalTerminalId).PublicKey.ShouldBe(EnrolledKey);
            _h.SnapshotRows().ShouldBe(before);
            _h.Updated.ShouldBeEmpty();
            merchantA.ParentTerminalId.ShouldBe(host.Id);
            merchantB.ParentTerminalId.ShouldBe(host.Id);
        }

        /// <summary>
        /// The refusal happens AFTER every declared merchant has been validated, so it cannot be used
        /// to probe the box's merchant list more cheaply than a well-formed request could. Recorded
        /// because the ordering is load-bearing on an anonymous route, not incidental.
        /// </summary>
        [Fact]
        public async Task Host_AForeignKeyOnABadDeclaration_StillReportsTheDeclarationProblemFirst()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: EnrolledKey);
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: AttackerKey, hosted: new[] { ("TRM-NOT-THERE", "PDV-A") })));

            ex.Code.ShouldBe("HOSTED_TERMINAL_NOT_FOUND");
            Reread(host.ExternalTerminalId).PublicKey.ShouldBe(EnrolledKey);
        }

        // ============================================================================ D3

        /// <summary>
        /// THE D3 acceptance criterion. The single-terminal leg checked the PDV's actor and stopped
        /// there, so a terminal the back office had DISABLED could still enrol - and, before D1, still
        /// overwrite its key - as long as its merchant was active. The host leg got this gate in E4
        /// because a host has no PDV at all; the standalone leg has both and only looked at one.
        /// </summary>
        [Fact]
        public async Task SingleTerminal_ADisabledTerminalUnderAnActivePdv_CannotEnrol()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: "");
            _h.GivenPdv("PDV-A", MerchantA, isActive: true);
            _h.GivenCompanionActorDisabled(terminal);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: EnrolledKey, pdvCode: "PDV-A")));

            ex.Code.ShouldBe("TERMINAL_ACTOR_NOT_ACTIVE");
            ex.Data["TerminalCode"].ShouldBe("TRM-001");

            // Nothing was bound: the whole point of gating before the write.
            Reread("TRM-001").PublicKey.ShouldBe(string.Empty);
            _h.Updated.ShouldBeEmpty();

            // It really was the TERMINAL's own actor that was asked about, not the PDV's.
            _h.RequestedActorIds.ShouldContain(terminal.ActorId.ToString());
        }

        /// <summary>
        /// The gate runs after the imprint check, so an anonymous caller who cannot prove it holds the
        /// hardware learns nothing about whether the terminal is disabled. Same non-oracle ordering
        /// E4 established on the host leg.
        /// </summary>
        [Fact]
        public async Task SingleTerminal_ADisabledTerminalWithABadImprint_AnswersImprintNotActorStatus()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: "");
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenCompanionActorDisabled(terminal);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(terminal, publicKey: EnrolledKey, pdvCode: "PDV-A", imprint: "not-the-imprint")));

            ex.Code.ShouldBe("INVALID_TERMINAL_IMPRINT");
        }

        /// <summary>
        /// D2's decision, applied to the enrolment leg: a MerchantConfiguration outage must not stop
        /// the field re-enrolling, so an Actor that cannot be resolved fails OPEN. Kept deliberately -
        /// the observability half is asserted in CompanionActorGateTests.
        /// </summary>
        [Fact]
        public async Task SingleTerminal_WhenTheActorCannotBeResolved_EnrolmentProceeds()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: "");
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenActorLookupIsUnavailable();

            await _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: EnrolledKey, pdvCode: "PDV-A"));

            Reread("TRM-001").PublicKey.ShouldBe(EnrolledKey);
        }
    }
}
