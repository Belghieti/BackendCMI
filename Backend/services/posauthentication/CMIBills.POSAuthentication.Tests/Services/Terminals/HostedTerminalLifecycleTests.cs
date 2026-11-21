// ---------------------------------------------------------------------------------------------
//  S3.4 (delete semantics) and S3.6 (the hosted-terminal endpoints), through the real
//  TerminalsAppService on the Epic 0 harness, plus the route/authorization contract of
//  TerminalHostingController.
//
//  The properties these pin, in order of how much they would cost to get wrong:
//    * deleting one merchant leaves its siblings and the box alone;
//    * deleting a box that still carries merchants is refused, not cascaded;
//    * a soft-deleted terminal code can be provisioned again;
//    * attach and detach are exact inverses and never re-provision the box - no actor, no ntfy
//      topic, no change to the host's hardware identity.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Controllers;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.Shared.Etos.MerchantConfigs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Shouldly;
using Volo.Abp;
using Xunit;
using TerminalConfigChangedEto = CMIBills.POSAuthentication.Events.Etos.TerminalConfigChangedEto;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class HostedTerminalLifecycleTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        // ============================================================== S3.4 delete semantics

        /// <summary>
        /// Deleting one merchant removes exactly that merchant. Its sibling and the box are untouched,
        /// and the host is still a host.
        /// </summary>
        [Fact]
        public async Task Delete_AHostedTerminal_LeavesItsSiblingsAndTheHostAlone()
        {
            var host = _h.GivenHost();
            var merchantA = _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-A");
            var merchantB = _h.GivenHostedTerminal(host, MerchantB, externalTerminalId: "TRM-B");

            await _h.Sut.DeleteWithActorAsync(merchantA.Id);

            merchantA.IsDeleted.ShouldBeTrue();
            merchantB.IsDeleted.ShouldBeFalse();
            merchantB.ParentTerminalId.ShouldBe(host.Id);
            host.IsDeleted.ShouldBeFalse();
            host.Role.ShouldBe(TerminalRole.Host);

            _h.LiveRows.Count(r => r.ParentTerminalId == host.Id).ShouldBe(1);

            _h.PublishedEvents.OfType<ActorCleanupRequiredEvent>().ShouldHaveSingleItem()
                .ActorId.ShouldBe(merchantA.ActorId);
        }

        /// <summary>Deleting a box that still carries merchants is refused with a clear message.</summary>
        [Fact]
        public async Task Delete_AHostThatStillCarriesMerchants_IsRefused()
        {
            var host = _h.GivenHost();
            var merchantA = _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-A");

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.DeleteWithActorAsync(host.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:HostHasHostedTerminals");
            ex.Message.ShouldBe(
                "This host still carries hosted terminals. Detach or delete every merchant on the " +
                "box before deleting the box itself.");
            ex.Data["TerminalId"].ShouldBe(host.Id);

            host.IsDeleted.ShouldBeFalse();
            merchantA.IsDeleted.ShouldBeFalse();
            _h.Deleted.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        /// <summary>Once the merchants are gone the box deletes normally.</summary>
        [Fact]
        public async Task Delete_AHostWhoseMerchantsHaveBeenRemoved_Succeeds()
        {
            var host = _h.GivenHost();
            var merchantA = _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-A");

            await _h.Sut.DeleteWithActorAsync(merchantA.Id);
            await _h.Sut.DeleteWithActorAsync(host.Id);

            host.IsDeleted.ShouldBeTrue();
            _h.Deleted.Count.ShouldBe(2);
        }

        /// <summary>
        /// A SOFT-deleted merchant no longer counts against the box: the guard reads through the
        /// ISoftDelete filter, which is the same filter the unique indexes are written to agree with.
        /// </summary>
        [Fact]
        public async Task Delete_AHostWhoseOnlyMerchantWasSoftDeleted_IsNotBlockedByTheDeletedRow()
        {
            var host = _h.GivenHost();
            _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-A", id: Guid.NewGuid())
                .IsDeleted = true;

            await Should.NotThrowAsync(_h.Sut.DeleteWithActorAsync(host.Id));

            host.IsDeleted.ShouldBeTrue();
        }

        /// <summary>An empty box - provisioned but not yet sold - deletes with no extra ceremony.</summary>
        [Fact]
        public async Task Delete_AHostWithNoMerchants_Succeeds()
        {
            var host = _h.GivenHost();

            await _h.Sut.DeleteWithActorAsync(host.Id);

            host.IsDeleted.ShouldBeTrue();
            _h.PublishedEvents.OfType<ActorCleanupRequiredEvent>().ShouldHaveSingleItem()
                .Reason.ShouldBe("Terminal Deleted");
        }

        /// <summary>
        /// The delete is soft and both unique indexes are filtered on IsDeleted = false, so the same
        /// merchant can be re-provisioned on the same box afterwards, keeping its terminal code.
        /// </summary>
        [Fact]
        public async Task Delete_ThenReProvisionTheSameMerchantOnTheSameHost_IsAllowed()
        {
            var host = _h.GivenHost();
            var original = _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-A");

            await _h.Sut.DeleteWithActorAsync(original.Id);
            original.IsDeleted.ShouldBeTrue();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            await Should.NotThrowAsync(_h.Sut.CreateWithActorAsync(input));

            var recreated = _h.Inserted.ShouldHaveSingleItem();
            recreated.ExternalTerminalId.ShouldBe("TRM-A");
            recreated.ParentTerminalId.ShouldBe(host.Id);
            recreated.PdvId.ShouldBe(MerchantA);
            recreated.Id.ShouldNotBe(original.Id);

            _h.LiveRows.Count(r => r.ExternalTerminalId == "TRM-A").ShouldBe(1);
        }

        // ================================================================ S3.6 list the merchants

        /// <summary>The merchants on a box, oldest first, and only that box's.</summary>
        [Fact]
        public async Task GetHosted_ReturnsThisHostsMerchantsOldestFirst()
        {
            var host = _h.GivenHost();
            var otherHost = _h.GivenHost(externalTerminalId: "DEV-SN-OTHER", serialNumber: "SN-OTHER");

            _h.GivenHostedTerminal(host, MerchantB, externalTerminalId: "TRM-B",
                creationTime: new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc));
            _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-A",
                creationTime: new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
            _h.GivenHostedTerminal(otherHost, MerchantA, externalTerminalId: "TRM-ELSEWHERE");

            var result = await _h.Sut.GetHostedTerminalsAsync(host.Id);

            result.Items.Select(i => i.ExternalTerminalId).ShouldBe(new[] { "TRM-A", "TRM-B" });
            result.Items.ShouldAllBe(i => i.ParentTerminalId == host.Id);
            result.Items.ShouldAllBe(i => i.Role == TerminalRole.Hosted);
        }

        /// <summary>A box with no merchants answers with an empty list, not an error.</summary>
        [Fact]
        public async Task GetHosted_OnAnEmptyHost_ReturnsAnEmptyList()
        {
            var host = _h.GivenHost();

            (await _h.Sut.GetHostedTerminalsAsync(host.Id)).Items.ShouldBeEmpty();
        }

        /// <summary>Asking an ordinary terminal for its merchants is refused, not answered empty.</summary>
        [Fact]
        public async Task GetHosted_OnATerminalThatIsNotAHost_IsRefused()
        {
            var standalone = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.GetHostedTerminalsAsync(standalone.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentIsNotAHost");
        }

        // ====================================================================== S3.6 attach

        /// <summary>
        /// Attaching puts an existing terminal on the box and changes nothing else about either row.
        /// In particular the BOX is not re-provisioned: no actor is created, no topic is registered.
        /// </summary>
        [Fact]
        public async Task Attach_PutsTheTerminalOnTheBoxWithoutReProvisioningIt()
        {
            var host = _h.GivenHost();
            var candidate = _h.GivenTerminal(
                externalTerminalId: "TRM-A", serialNumber: string.Empty, pdvId: MerchantA);

            var hostSerialBefore = host.SerialNumber;
            var hostImprintBefore = host.Imprint;

            var dto = await _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id);

            candidate.ParentTerminalId.ShouldBe(host.Id);
            candidate.Role.ShouldBe(TerminalRole.Hosted);
            dto.ParentTerminalId.ShouldBe(host.Id);
            dto.Role.ShouldBe(TerminalRole.Hosted);

            host.SerialNumber.ShouldBe(hostSerialBefore);
            host.Imprint.ShouldBe(hostImprintBefore);
            host.PdvId.ShouldBeNull();
            _h.CapturedActorCreate.ShouldBeNull();
            _h.CapturedNotificationSettings.ShouldBeNull();

            // Only the merchant's own configuration is invalidated: it now resolves through a host.
            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldHaveSingleItem()
                .TerminalId.ShouldBe(candidate.Id);
        }

        /// <summary>Attaching a merchant that is already on this box is a no-op, not an error.</summary>
        [Fact]
        public async Task Attach_ATerminalAlreadyOnThisHost_IsIdempotent()
        {
            var host = _h.GivenHost();
            var hosted = _h.GivenHostedTerminal(host, MerchantA);

            var dto = await _h.Sut.AttachHostedTerminalAsync(host.Id, hosted.Id);

            dto.ParentTerminalId.ShouldBe(host.Id);
            hosted.ParentTerminalId.ShouldBe(host.Id);
            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        /// <summary>A merchant already on another box has to be detached from that one first.</summary>
        [Fact]
        public async Task Attach_ATerminalHostedElsewhere_IsRefused()
        {
            var hostOne = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-1", serialNumber: "SN-BOX-1");
            var hostTwo = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-2", serialNumber: "SN-BOX-2");
            var hosted = _h.GivenHostedTerminal(hostOne, MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(hostTwo.Id, hosted.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:AlreadyHostedElsewhere");
            ex.Data["CurrentHostId"].ShouldBe(hostOne.Id);
            hosted.ParentTerminalId.ShouldBe(hostOne.Id);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>A box cannot be hosted on another box.</summary>
        [Fact]
        public async Task Attach_AHost_IsRefused()
        {
            var hostOne = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-1", serialNumber: "SN-BOX-1");
            var hostTwo = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-2", serialNumber: "SN-BOX-2");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(hostOne.Id, hostTwo.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:HostCannotBeHosted");
            hostTwo.ParentTerminalId.ShouldBeNull();
        }

        /// <summary>A box cannot be hosted on itself.</summary>
        [Fact]
        public async Task Attach_AHostToItself_IsRefused()
        {
            var host = _h.GivenHost();

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(host.Id, host.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:HostCannotBeHosted");
            host.ParentTerminalId.ShouldBeNull();
            host.Role.ShouldBe(TerminalRole.Host);
        }

        /// <summary>
        /// Attach enforces the same one-merchant-per-box rule as create, with the same code — a back
        /// office that has learned this answer from one route recognises it from the other.
        /// </summary>
        [Fact]
        public async Task Attach_AMerchantAlreadyOnThisBox_IsRefusedWithTheCreatePathsCode()
        {
            var host = _h.GivenHost();
            _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-ALREADY-THERE");
            var candidate = _h.GivenTerminal(
                externalTerminalId: "TRM-DUPLICATE", serialNumber: string.Empty, pdvId: MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateHostedMerchant");
            candidate.ParentTerminalId.ShouldBeNull();
        }

        /// <summary>
        /// "No merchant" has TWO spellings in this table, and attach refuses both — but for different
        /// and equally correct reasons, which is worth pinning because only one of them was ever true.
        ///
        /// <para>
        /// A <b>NULL</b> PdvId with no parent is not a merchantless terminal at all: by ADR-008 it IS a
        /// Host, so attach turns it away as <c>HostCannotBeHosted</c> before any merchant question is
        /// asked. That makes the <c>PdvId == null</c> arm of the merchant guard unreachable through this
        /// route — kept as defence in depth, not as the thing doing the work here.
        /// </para>
        ///
        /// <para>
        /// The <b>all-zero Guid</b> is the one that mattered. TerminalManager has been writing it for
        /// years whenever a caller omitted the PDV, it is NOT NULL so the CHECK constraint waves it
        /// through, and <c>Terminal.Role</c> classifies such a row as Standalone — so it sails past the
        /// host guard. Create refuses it (its <c>hasMerchant</c> predicate tests both spellings); attach
        /// did not, and would happily produce a Hosted row that bills for nobody. Now it answers with
        /// create's own code, so the back office recognises the refusal from either route.
        /// </para>
        /// </summary>
        [Theory]
        [InlineData(null, "POSAuth:Terminal:HostCannotBeHosted")]
        [InlineData("00000000-0000-0000-0000-000000000000", "POSAuth:Terminal:HostedMerchantRequired")]
        public async Task Attach_ATerminalWithNoMerchant_IsRefused_ForBothSpellingsOfNone(
            string? pdvId, string expectedCode)
        {
            var host = _h.GivenHost();
            var candidate = _h.GivenTerminal(
                externalTerminalId: "TRM-NO-MERCHANT",
                serialNumber: string.Empty);

            // Assigned after the fact on purpose: GivenTerminal substitutes a fresh Guid for a null
            // pdvId, so asking it for "no merchant" would silently hand back a terminal that HAS one
            // and the theory would assert nothing.
            candidate.PdvId = pdvId == null ? null : Guid.Parse(pdvId);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id));

            ex.Code.ShouldBe(expectedCode);
            candidate.ParentTerminalId.ShouldBeNull();
        }

        /// <summary>Attaching to something that is not a box is refused.</summary>
        [Fact]
        public async Task Attach_ToATerminalThatIsNotAHost_IsRefused()
        {
            var standalone = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");
            var candidate = _h.GivenTerminal(
                externalTerminalId: "TRM-A", serialNumber: string.Empty, pdvId: MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(standalone.Id, candidate.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentIsNotAHost");
            candidate.ParentTerminalId.ShouldBeNull();
        }

        // ====================================================================== S3.6 detach

        /// <summary>
        /// Detach is the exact inverse of attach: it unlinks and deletes nothing, so the merchant can
        /// be re-homed onto another box. The row is left Standalone with an empty serial and therefore
        /// cannot authenticate until it is attached again — deliberately visible rather than gone.
        /// </summary>
        [Fact]
        public async Task Detach_UnlinksTheMerchantAndDeletesNothing()
        {
            var host = _h.GivenHost();
            var hosted = _h.GivenHostedTerminal(host, MerchantA);

            var dto = await _h.Sut.DetachHostedTerminalAsync(host.Id, hosted.Id);

            hosted.ParentTerminalId.ShouldBeNull();
            hosted.IsDeleted.ShouldBeFalse();
            hosted.PdvId.ShouldBe(MerchantA);
            hosted.Role.ShouldBe(TerminalRole.Standalone);

            dto.ParentTerminalId.ShouldBeNull();
            dto.Role.ShouldBe(TerminalRole.Standalone);

            host.IsDeleted.ShouldBeFalse();
            _h.Deleted.ShouldBeEmpty();
            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldHaveSingleItem()
                .TerminalId.ShouldBe(hosted.Id);
        }

        /// <summary>Detach then attach elsewhere: moving a merchant between boxes, reversibly.</summary>
        [Fact]
        public async Task Detach_ThenAttachToAnotherBox_MovesTheMerchant()
        {
            var hostOne = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-1", serialNumber: "SN-BOX-1");
            var hostTwo = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-2", serialNumber: "SN-BOX-2");
            var hosted = _h.GivenHostedTerminal(hostOne, MerchantA);

            await _h.Sut.DetachHostedTerminalAsync(hostOne.Id, hosted.Id);
            await _h.Sut.AttachHostedTerminalAsync(hostTwo.Id, hosted.Id);

            hosted.ParentTerminalId.ShouldBe(hostTwo.Id);
            hosted.Role.ShouldBe(TerminalRole.Hosted);
            hosted.ExternalTerminalId.ShouldBe("TRM-HOSTED");
            hosted.IsDeleted.ShouldBeFalse();

            (await _h.Sut.GetHostedTerminalsAsync(hostOne.Id)).Items.ShouldBeEmpty();
            (await _h.Sut.GetHostedTerminalsAsync(hostTwo.Id)).Items
                .ShouldHaveSingleItem().Id.ShouldBe(hosted.Id);
        }

        /// <summary>Detaching from the wrong box is refused, so a typo cannot unlink someone else's merchant.</summary>
        [Fact]
        public async Task Detach_FromAHostThatIsNotItsOwn_IsRefused()
        {
            var hostOne = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-1", serialNumber: "SN-BOX-1");
            var hostTwo = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-2", serialNumber: "SN-BOX-2");
            var hosted = _h.GivenHostedTerminal(hostOne, MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.DetachHostedTerminalAsync(hostTwo.Id, hosted.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:NotHostedOnThisHost");
            hosted.ParentTerminalId.ShouldBe(hostOne.Id);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>Detaching a terminal that is not hosted at all is refused for the same reason.</summary>
        [Fact]
        public async Task Detach_ATerminalThatIsNotHosted_IsRefused()
        {
            var host = _h.GivenHost();
            var standalone = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.DetachHostedTerminalAsync(host.Id, standalone.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:NotHostedOnThisHost");
            standalone.ParentTerminalId.ShouldBeNull();
        }

        // ============================================== S3.6 the HTTP contract of the endpoints

        /// <summary>
        /// The three routes are exactly the ones the architecture names. They are declared on a
        /// controller rather than derived from method names, so this is the only thing that pins them.
        /// </summary>
        [Theory]
        [InlineData(nameof(TerminalHostingController.GetHostedAsync), "{hostId}/hosted", "GET",
            POSAuthenticationPermissions.Terminals.Default)]
        [InlineData(nameof(TerminalHostingController.AttachHostedAsync), "{hostId}/hosted/{hostedId}", "POST",
            POSAuthenticationPermissions.Terminals.Edit)]
        [InlineData(nameof(TerminalHostingController.DetachHostedAsync), "{hostId}/hosted/{hostedId}", "DELETE",
            POSAuthenticationPermissions.Terminals.Edit)]
        public void Endpoints_AreExposedAtTheNamedRoutes_AndArePermissionGated(
            string methodName,
            string expectedRoute,
            string expectedVerb,
            string expectedPermission)
        {
            var controllerRoute = typeof(TerminalHostingController)
                .GetCustomAttribute<RouteAttribute>()!.Template;
            controllerRoute.ShouldBe("api/posauthentication/terminals");

            var method = typeof(TerminalHostingController).GetMethod(methodName)!;

            method.GetCustomAttribute<RouteAttribute>()!.Template.ShouldBe(expectedRoute);

            method.GetCustomAttributes<HttpMethodAttribute>()
                .SelectMany(a => a.HttpMethods)
                .ShouldHaveSingleItem()
                .ShouldBe(expectedVerb);

            method.GetCustomAttribute<AuthorizeAttribute>()!.Policy.ShouldBe(expectedPermission);
        }

        /// <summary>
        /// The whole controller requires an authenticated back-office caller, and the three
        /// application-service methods behind it are NOT on the public API surface - the controller is
        /// the only way in, so there is one route per operation and one place the permission is
        /// checked.
        /// </summary>
        [Fact]
        public void Endpoints_RequireAuthentication_AndTheAppServiceMethodsAreNotSeparatelyExposed()
        {
            typeof(TerminalHostingController).GetCustomAttribute<AuthorizeAttribute>().ShouldNotBeNull();

            foreach (var methodName in new[]
                     {
                         nameof(TerminalsAppService.GetHostedTerminalsAsync),
                         nameof(TerminalsAppService.AttachHostedTerminalAsync),
                         nameof(TerminalsAppService.DetachHostedTerminalAsync)
                     })
            {
                var method = typeof(TerminalsAppService).GetMethod(methodName)!;

                method.GetCustomAttribute<RemoteServiceAttribute>().ShouldNotBeNull(
                        $"{methodName} must not be auto-exposed alongside the controller route.")
                    .IsEnabledFor(method).ShouldBeFalse();

                // And the permission deliberately does NOT sit here: ABP's interceptor would evaluate
                // it on in-process calls too, which is how terminal and gRPC paths get bricked.
                method.GetCustomAttribute<AuthorizeAttribute>().ShouldBeNull(
                    $"{methodName} must be gated by the controller's HTTP filter, not by the ABP " +
                    "authorization interceptor.");
            }
        }
    }
}
