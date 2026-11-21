// ---------------------------------------------------------------------------------------------
//  The authenticated public-key RESET: confirm the key on file, then clear it so a replaced device
//  can enrol the key it generated itself.
//
//  ACCEPTANCE tests — this behaviour did not exist before the change. Split across two harnesses on
//  purpose: the reset itself is a CRUD-side action and sits with its sibling rekey; what the reset
//  is FOR is an enrolment-side fact and is proven against the enrolment harness at the bottom.
//
//  The design in one line: reset writes the empty string, which is precisely what the pre-existing
//  trust-on-first-use branch already tests for. No enrolment code was touched.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Controllers;
using CMIBills.POSAuthentication.Events.Etos;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Services.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Reflection;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalResetPublicKeyTests
    {
        private const string DeviceKey =
            "-----BEGIN PUBLIC KEY-----THE-KEY-THIS-BOX-ENROLLED-WITH-----END PUBLIC KEY-----";
        private const string ReplacementKey =
            "-----BEGIN PUBLIC KEY-----THE-KEY-THE-REPLACEMENT-GENERATED-----END PUBLIC KEY-----";

        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static ResetTerminalPublicKeyDto Confirming(string key)
            => new() { CurrentPublicKey = key };

        [Fact]
        public async Task The_key_on_file_clears_it_and_announces_the_change()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = DeviceKey;

            await _h.Sut.ResetPublicKeyAsync(terminal.Id, Confirming(DeviceKey));

            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBeNullOrWhiteSpace(
                "cleared is what puts the terminal back on the bind-on-first-use branch");
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(terminal);

            _h.PublishedEvents
                .OfType<TerminalConfigChangedEto>()
                .ShouldHaveSingleItem()
                .TerminalId.ShouldBe(terminal.Id);
        }

        [Fact]
        public async Task A_key_that_is_not_the_one_on_file_changes_nothing()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = DeviceKey;

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                _h.Sut.ResetPublicKeyAsync(terminal.Id, Confirming(ReplacementKey)));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBe(DeviceKey,
                "a wrong confirmation must not unbind anything");
            _h.Updated.ShouldBeEmpty();
        }

        [Fact]
        public async Task The_confirmation_compares_key_material_not_formatting()
        {
            // The estate holds the same key written both ways — the release audit found a row stored as
            // bare base64 next to 97 with PEM armour. A raw compare would refuse a legitimate reset on
            // spelling alone, which is the bug D1's IsTheSamePublicKey already exists to avoid.
            const string bare = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8A";
            const string armoured =
                "-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8A\n-----END PUBLIC KEY-----";

            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = bare;

            await _h.Sut.ResetPublicKeyAsync(terminal.Id, Confirming(armoured));

            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBeNullOrWhiteSpace();
        }

        [Fact]
        public async Task Resetting_one_that_is_already_clear_is_not_an_error()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = string.Empty;

            await _h.Sut.ResetPublicKeyAsync(terminal.Id, Confirming(DeviceKey));

            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBeNullOrWhiteSpace();
            _h.Updated.ShouldBeEmpty("a retry after a dropped response must not read as a mismatch");
        }

        [Fact]
        public async Task A_hosted_row_has_no_key_pair_to_reset()
        {
            var host = _h.GivenTerminal(externalTerminalId: "BOX-001", serialNumber: "SN-BOX");
            host.PdvId = null;
            var hosted = _h.GivenHostedTerminal(host, Guid.NewGuid(), externalTerminalId: "TRM-H");

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                _h.Sut.ResetPublicKeyAsync(hosted.Id, Confirming(DeviceKey)));

            ex.Code.ShouldBe(TerminalHostingErrorCodes.HostedTerminalHasNoKeyPair);
        }

        // ------------------------------------------------------------------ where the gates live

        /// <summary>
        /// The route carries the permission and the actor scope. Written because the sibling rekey has
        /// the same pair of tests, and one of them caught this method being inserted between rekey's
        /// [RemoteService(false)] and its signature — which silently published rekey and de-published
        /// this one. Attribute placement is not self-evident; assert it.
        /// </summary>
        [Fact]
        public void TheRoute_CarriesThePermissionAndTheActorScope()
        {
            var action = typeof(TerminalPublicKeyController)
                .GetMethod(nameof(TerminalPublicKeyController.ResetPublicKeyAsync))
                .ShouldNotBeNull();

            action.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .ShouldContain(a => a.Policy == POSAuthenticationPermissions.Terminals.Edit,
                    "an unbind must need the same permission as a re-key");

            var gate = action
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .SingleOrDefault()
                .ShouldNotBeNull("the reset route is not actor-scoped");

            gate.TerminalIdArguments.ShouldBe(new[] { "terminalId" });
        }

        /// <summary>
        /// And none of it on the app-service method, which ABP would also enforce on in-process calls —
        /// plus [RemoteService(false)] so the controller really is the only way in.
        /// </summary>
        [Fact]
        public void TheAppServiceMethod_CarriesNeitherThePermissionNorTheScopeGate()
        {
            var method = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.ResetPublicKeyAsync))
                .ShouldNotBeNull();

            method.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).ShouldBeEmpty();
            method.GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true).ShouldBeEmpty();

            method.GetCustomAttributes(typeof(RemoteServiceAttribute), inherit: true)
                  .Cast<RemoteServiceAttribute>()
                  .ShouldContain(a => !a.IsEnabled);
        }
    }

    /// <summary>
    /// What the reset is FOR, proven on the enrolment side. A reset terminal is just a terminal with
    /// no key on file, so these start from that state rather than calling the CRUD action: the claim
    /// under test is about <c>verify-reference</c>, not about who cleared the column.
    /// </summary>
    public class EnrolmentAfterResetTests
    {
        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        private const string DeviceKey =
            "-----BEGIN PUBLIC KEY-----THE-KEY-THIS-BOX-ENROLLED-WITH-----END PUBLIC KEY-----";
        private const string ReplacementKey =
            "-----BEGIN PUBLIC KEY-----THE-KEY-THE-REPLACEMENT-GENERATED-----END PUBLIC KEY-----";

        private readonly HostEnrolmentHarness _h = new();

        [Fact]
        public async Task Without_a_reset_the_replacement_is_refused()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001",
                publicKey: DeviceKey);
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: ReplacementKey, pdvCode: "PDV-A")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
        }

        [Fact]
        public async Task After_a_reset_the_replacement_enrols_its_own_key()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001",
                publicKey: string.Empty);          // the post-reset state
            _h.GivenPdv("PDV-A", MerchantA);

            await _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: ReplacementKey, pdvCode: "PDV-A"));

            _h.Rows.Single(r => r.ExternalTerminalId == "TRM-001").PublicKey.ShouldBe(ReplacementKey);
        }

        [Fact]
        public async Task And_the_door_shuts_again_behind_it()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001",
                publicKey: string.Empty);
            _h.GivenPdv("PDV-A", MerchantA);

            await _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: ReplacementKey, pdvCode: "PDV-A"));

            const string attackerKey =
                "-----BEGIN PUBLIC KEY-----SOMEONE-ELSE-ARRIVING-SECOND-----END PUBLIC KEY-----";

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                _h.Sut.VerifyTerminalAsync(_h.Request(terminal, publicKey: attackerKey, pdvCode: "PDV-A")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            _h.Rows.Single(r => r.ExternalTerminalId == "TRM-001").PublicKey.ShouldBe(ReplacementKey,
                "whoever enrols first keeps it — the reset opens the door once, it does not hold it open");
        }
    }
}
