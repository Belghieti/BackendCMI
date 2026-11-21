// ---------------------------------------------------------------------------------------------
//  D1, second half - the AUTHORISED way to change a terminal's public key.
//
//  Enrolment binding once and then refusing (EnrolmentPublicKeyBindingTests) is only a defensible
//  rule if the legitimate case - replaced hardware, a re-imaged device, a key rotation - has a real
//  route. If it did not, the first field failure would be "fixed" by deleting and recreating the
//  terminal, or by putting the overwrite back.
//
//  What makes this route safe is precisely what verify-reference does not have, and the last three
//  tests here assert each of them on the ROUTE rather than trusting the prose:
//    * it is authenticated,
//    * it carries Terminals.Edit,
//    * it is actor-scoped to the caller's own operator,
//  and, the other half of the same rule, that NONE of those attributes sit on the app-service method
//  - an [Authorize(permission)] there is evaluated by ABP's interceptor on in-process calls too and
//  is how terminal and gRPC paths get bricked.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Controllers;
using CMIBills.POSAuthentication.Events.Etos;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Services.Authorization;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalRekeyTests
    {
        private const string OldKey = "-----BEGIN PUBLIC KEY-----THE-OLD-DEVICES-KEY-----END PUBLIC KEY-----";
        private const string NewKey = "-----BEGIN PUBLIC KEY-----THE-REPLACEMENT-DEVICES-KEY-----END PUBLIC KEY-----";

        private readonly TerminalCrudCharacterizationHarness _h = new();

        // ------------------------------------------------------------------------------- behaviour

        /// <summary>
        /// The case the endpoint exists for: the box was replaced, so its key changes. The write
        /// happens, the RSA key is validated on the way in, and the terminal's configuration is
        /// re-resolved downstream.
        /// </summary>
        [Fact]
        public async Task Rekey_ReplacesTheStoredKey_ValidatesIt_AndAnnouncesTheChange()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = OldKey;

            var dto = await _h.Sut.RekeyTerminalAsync(terminal.Id, new RekeyTerminalDto { PublicKey = NewKey });

            dto.PublicKey.ShouldBe(NewKey);
            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBe(NewKey);
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(terminal);

            // A malformed key must be refused at the back office, not discovered at the terminal's
            // next login, so the same validation the login path runs happens here.
            await _h.Cryptography.Received(1).ValidateRSAPublicKeyAsync(NewKey);

            _h.PublishedEvents
                .OfType<TerminalConfigChangedEto>()
                .ShouldHaveSingleItem()
                .TerminalId.ShouldBe(terminal.Id);
        }

        /// <summary>
        /// A terminal that never enrolled can be given its key here too - the endpoint sets the
        /// column, it does not require a previous value to replace.
        /// </summary>
        [Fact]
        public async Task Rekey_OnATerminalThatNeverEnrolled_SetsTheKey()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = string.Empty;

            await _h.Sut.RekeyTerminalAsync(terminal.Id, new RekeyTerminalDto { PublicKey = NewKey });

            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBe(NewKey);
        }

        /// <summary>Same key in, nothing written - the same idempotence rule enrolment follows.</summary>
        [Fact]
        public async Task Rekey_WithTheKeyAlreadyOnFile_WritesNothing()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = OldKey;

            var dto = await _h.Sut.RekeyTerminalAsync(terminal.Id, new RekeyTerminalDto { PublicKey = OldKey });

            dto.PublicKey.ShouldBe(OldKey);
            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldBeEmpty();
        }

        /// <summary>
        /// A hosted row holds no key pair - its box does - so re-keying one is naming the wrong row,
        /// and saying so is more useful than silently writing a column nothing reads.
        /// </summary>
        [Fact]
        public async Task Rekey_OnAHostedRow_IsRefused_BecauseTheBoxOwnsTheKeyPair()
        {
            var host = _h.GivenHost(externalTerminalId: "DEV-SN-HOST", serialNumber: "SN-HOST");
            var hosted = _h.GivenHostedTerminal(host, pdvId: Guid.NewGuid(), externalTerminalId: "TRM-HOSTED");
            hosted.PublicKey = OldKey;

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.RekeyTerminalAsync(hosted.Id, new RekeyTerminalDto { PublicKey = NewKey }));

            ex.Code.ShouldBe(TerminalHostingErrorCodes.HostedTerminalHasNoKeyPair);
            _h.Rows.Single(r => r.Id == hosted.Id).PublicKey.ShouldBe(OldKey);
            _h.Updated.ShouldBeEmpty();
        }

        [Fact]
        public async Task Rekey_WithAnEmptyKey_IsRefusedBeforeAnythingIsRead()
        {
            var terminal = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");
            terminal.PublicKey = OldKey;

            await Should.ThrowAsync<ArgumentException>(
                _h.Sut.RekeyTerminalAsync(terminal.Id, new RekeyTerminalDto { PublicKey = "   " }));

            _h.Rows.Single(r => r.Id == terminal.Id).PublicKey.ShouldBe(OldKey);
            _h.Updated.ShouldBeEmpty();
        }

        // ----------------------------------------------------------------- the route, not the prose

        /// <summary>
        /// The three properties that make this endpoint safe to have at all. Asserted by reflection
        /// over the controller action, because a re-key route that lost any one of them would be a
        /// bigger hole than the one D1 closed - it hands device impersonation to every holder of a
        /// back-office session instead of to nobody.
        /// </summary>
        [Fact]
        public void TheRekeyRoute_IsAuthenticated_PermissionGated_AndActorScoped()
        {
            var action = typeof(TerminalPublicKeyController)
                .GetMethod(nameof(TerminalPublicKeyController.RekeyAsync))
                .ShouldNotBeNull();

            // Authenticated: the controller itself carries a bare [Authorize].
            typeof(TerminalPublicKeyController)
                .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .ShouldContain(a => a.Policy == null);

            // Permission-gated, with the terminal EDIT permission.
            action.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                  .Cast<AuthorizeAttribute>()
                  .ShouldContain(a => a.Policy == POSAuthenticationPermissions.Terminals.Edit);

            // Actor-scoped, on the route id it actually declares.
            var gate = action
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .SingleOrDefault()
                .ShouldNotBeNull("the re-key route is not actor-scoped");

            gate.TerminalIdArguments.ShouldBe(new[] { "terminalId" });
            action.GetParameters().Select(p => p.Name).ShouldContain("terminalId");
        }

        /// <summary>
        /// And the other half of the rule: none of that sits on the app-service method. An
        /// [Authorize(permission)] there fires on in-process calls too.
        /// </summary>
        [Fact]
        public void TheAppServiceMethod_CarriesNeitherThePermissionNorTheScopeGate()
        {
            var method = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.RekeyTerminalAsync))
                .ShouldNotBeNull();

            method.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).ShouldBeEmpty();
            method.GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true).ShouldBeEmpty();

            // ...and it is not separately published by ABP's conventional routing, so the controller
            // above really is the only way in.
            method.GetCustomAttributes(typeof(RemoteServiceAttribute), inherit: true)
                  .Cast<RemoteServiceAttribute>()
                  .ShouldContain(a => !a.IsEnabled);
        }
    }
}
