// ---------------------------------------------------------------------------------------------
//  S3.1 / S3.5 - creating each of the three terminal roles through the real
//  TerminalsAppService.CreateWithActorAsync, on the Epic 0 harness.
//
//  These are NOT characterization tests: Host and Hosted are new. What they do carry is the one
//  no-regression property this story turns on - a create that names no PDV and no host is STILL a
//  Standalone terminal, exactly as it was before multi-merchant existed. "No PDV" already meant
//  "the back office did not send one" long before it could have meant "provision a box", so a Host
//  has to be asked for. The first group below is what proves that reading did not change.
//
//  S3.5, the one-socket guarantee, is asserted here rather than assumed: a hosted row must register
//  NO ntfy topic, because a TPE holds exactly one WebSocket and it belongs to the box.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.Shared.Etos.Notifications;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalRoleCreationTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        // ==================================================== the fleet shape, unchanged (AC-Z1)

        /// <summary>
        /// THE NO-REGRESSION ASSERTION. A create that names a PDV and no host is Standalone and is
        /// indistinguishable from the same create before Epic 3: real merchant, no parent, one ntfy
        /// topic.
        /// </summary>
        [Fact]
        public async Task Create_WithAMerchantAndNoHost_IsStandaloneAndRegistersOneTopic()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest();
            input.PdvId = MerchantA;

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.PdvId.ShouldBe(MerchantA);
            stored.ParentTerminalId.ShouldBeNull();
            stored.Role.ShouldBe(TerminalRole.Standalone);

            _h.CapturedNotificationSettings.ShouldNotBeNull();
            _h.CapturedNotificationSettings!.UserId.ShouldBe(stored.ActorId.ToString());
        }

        /// <summary>
        /// The reading that must NOT have changed, and the reason Host is opt-in. A create with no PDV
        /// at all still produces a Standalone row carrying the pre-existing Guid.Empty coercion — NOT
        /// a Host. Every mis-filled back-office form takes this path; turning it into a box would have
        /// been a silent, fleet-wide change of meaning.
        /// </summary>
        [Fact]
        public async Task Create_WithNoMerchantAndNoDeclaredRole_IsStillStandalone_NotAHost()
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.PdvId.ShouldBe(Guid.Empty);
            stored.PdvId.ShouldNotBeNull();
            stored.ParentTerminalId.ShouldBeNull();
            stored.Role.ShouldBe(TerminalRole.Standalone);
            stored.Role.ShouldNotBe(TerminalRole.Host);

            // ...and it still gets its own topic, because a Standalone terminal IS its own box.
            _h.CapturedNotificationSettings.ShouldNotBeNull();
        }

        /// <summary>Declaring Standalone explicitly changes nothing about the row that is written.</summary>
        [Fact]
        public async Task Create_WithRoleDeclaredStandalone_ProducesTheSameRowAsOmittingIt()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest();
            input.PdvId = MerchantA;
            input.Role = TerminalRole.Standalone;

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.Role.ShouldBe(TerminalRole.Standalone);
            stored.PdvId.ShouldBe(MerchantA);
            stored.ParentTerminalId.ShouldBeNull();
            stored.SerialNumber.ShouldBe("SN-001");
        }

        /// <summary>A Standalone that also names a host is a contradiction, not a hint.</summary>
        [Fact]
        public async Task Create_DeclaredStandaloneButNamingAHost_IsRejected()
        {
            var host = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest();
            input.PdvId = MerchantA;
            input.Role = TerminalRole.Standalone;
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:StandaloneCannotHaveParent");
            _h.Inserted.ShouldBeEmpty();
            _h.CapturedActorCreate.ShouldBeNull();
        }

        // ==================================================================== HOST - the box itself

        /// <summary>
        /// A Host: no merchant (a real NULL, which is what makes the role readable), no parent, the
        /// box's serial, and a terminal code synthesised as DEV-{serial} because CMI never issued the
        /// box one.
        /// </summary>
        [Fact]
        public async Task Create_AsHost_StoresANullMerchantAndDefaultsTheTerminalCodeToDevSerial()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: null, serialNumber: "SN-BOX-1");
            input.Role = TerminalRole.Host;

            var dto = await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.PdvId.ShouldBeNull();
            stored.ParentTerminalId.ShouldBeNull();
            stored.Role.ShouldBe(TerminalRole.Host);
            stored.SerialNumber.ShouldBe("SN-BOX-1");
            stored.ExternalTerminalId.ShouldBe("DEV-SN-BOX-1");
            stored.ExternalTerminalId.ShouldStartWith(TerminalConsts.HostExternalTerminalIdPrefix);

            // The box has real hardware, so it gets a real imprint like any other physical terminal.
            stored.Imprint.ShouldBe(_h.ExpectedImprint("SN-BOX-1", "AA:BB:CC:DD:EE:FF"));

            dto.Role.ShouldBe(TerminalRole.Host);
            dto.ParentTerminalId.ShouldBeNull();
        }

        /// <summary>An explicit terminal code on a Host is respected, not overwritten by the default.</summary>
        [Fact]
        public async Task Create_AsHost_KeepsAnExplicitTerminalCode()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "BOX-CHOSEN-BY-THE-OPERATOR", serialNumber: "SN-BOX-2");
            input.Role = TerminalRole.Host;

            await _h.Sut.CreateWithActorAsync(input);

            _h.Inserted.ShouldHaveSingleItem().ExternalTerminalId.ShouldBe("BOX-CHOSEN-BY-THE-OPERATOR");
        }

        /// <summary>S3.5 - a Host IS a box, so it registers exactly one ntfy topic.</summary>
        [Fact]
        public async Task Create_AsHost_RegistersExactlyOneNtfyTopic()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: null, serialNumber: "SN-BOX-3");
            input.Role = TerminalRole.Host;

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            _h.CapturedNotificationSettings.ShouldNotBeNull();
            _h.CapturedNotificationSettings!.UserId.ShouldBe(stored.ActorId.ToString());
            _h.CapturedNotificationSettings.NtfyUri.ShouldBe("https://ntfy.example.com/" + stored.ActorId);
            _h.CapturedNotificationSettings.IsActive.ShouldBeTrue();
        }

        /// <summary>A box has no merchant of its own — naming one is refused, before any I/O.</summary>
        [Fact]
        public async Task Create_AsHost_NamingAMerchant_IsRejectedBeforeAnyIo()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(serialNumber: "SN-BOX-4");
            input.Role = TerminalRole.Host;
            input.PdvId = MerchantA;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostCannotHaveMerchant");
            _h.Inserted.ShouldBeEmpty();
            _h.CapturedActorCreate.ShouldBeNull();
            _h.CapturedNotificationSettings.ShouldBeNull();
        }

        /// <summary>A Guid.Empty PDV is "no merchant", so it does not trip the guard.</summary>
        [Fact]
        public async Task Create_AsHost_WithAnAllZeroMerchantId_IsAcceptedAndStoredAsNull()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: null, serialNumber: "SN-BOX-5");
            input.Role = TerminalRole.Host;
            input.PdvId = Guid.Empty;

            await _h.Sut.CreateWithActorAsync(input);

            _h.Inserted.ShouldHaveSingleItem().PdvId.ShouldBeNull();
        }

        /// <summary>The serial is the box's identity; a Host without one is refused with a coded error.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Create_AsHost_WithoutASerialNumber_IsRejected(string? serialNumber)
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: null, serialNumber: serialNumber);
            input.Role = TerminalRole.Host;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostSerialNumberRequired");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>A box cannot be hosted on a box.</summary>
        [Fact]
        public async Task Create_AsHost_NamingAParent_IsRejected()
        {
            var otherHost = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(serialNumber: "SN-BOX-6");
            input.Role = TerminalRole.Host;
            input.ParentTerminalId = otherHost.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostCannotHaveParent");
            _h.Inserted.ShouldBeEmpty();
        }

        // ============================================================= HOSTED - one merchant on a box

        /// <summary>
        /// Naming a parent is enough: the field is new, so it can only mean "host me on that box". The
        /// row carries the merchant and no hardware identity of its own.
        /// </summary>
        [Fact]
        public async Task Create_NamingAHost_IsHostedAndCarriesNoHardwareIdentity()
        {
            var host = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            var dto = await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.Role.ShouldBe(TerminalRole.Hosted);
            stored.PdvId.ShouldBe(MerchantA);
            stored.ParentTerminalId.ShouldBe(host.Id);
            stored.SerialNumber.ShouldBe(string.Empty);
            stored.Imprint.ShouldBe(string.Empty);
            stored.ExternalTerminalId.ShouldBe("TRM-MERCHANT-A");

            // No hardware imprint is computed for a row that has no hardware.
            _h.Cryptography.DidNotReceive().GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>());

            dto.Role.ShouldBe(TerminalRole.Hosted);
            dto.ParentTerminalId.ShouldBe(host.Id);
        }

        /// <summary>
        /// S3.5, THE ONE-SOCKET GUARANTEE - asserted, not assumed. A hosted row registers no ntfy
        /// topic at all, and queues no retry either: the box's single topic carries its notifications.
        /// It still gets its own Actor, because that is what its configuration overrides hang off.
        /// </summary>
        [Fact]
        public async Task Create_AsHosted_RegistersNoNtfyTopicAtAll()
        {
            var host = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            await _h.Sut.CreateWithActorAsync(input);

            _h.CapturedNotificationSettings.ShouldBeNull();
            _h.PublishedEvents.OfType<NotificationCreationRetryEvent>().ShouldBeEmpty();

            // The Actor is still created - only the topic is skipped.
            _h.CapturedActorCreate.ShouldNotBeNull();
            _h.Inserted.ShouldHaveSingleItem().ActorId.ShouldNotBe(Guid.Empty);
        }

        /// <summary>A hosted row inherits the host's terminal type, overwriting whatever was sent.</summary>
        [Fact]
        public async Task Create_AsHosted_InheritsTheHostsTerminalTypeId_OverwritingTheRequestedOne()
        {
            var hostTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var callerTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var host = _h.GivenHost(terminalTypeId: hostTypeId);

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;
            input.TerminalTypeId = callerTypeId;

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.TerminalTypeId.ShouldBe(hostTypeId);
            stored.TerminalTypeId.ShouldNotBe(callerTypeId);
        }

        /// <summary>
        /// A hosted row is never a SoftPOS, whatever the request says. IsSoftPos drives the SoftPOS
        /// login flow and gates the device-code setter, and a hosted row must neither authenticate nor
        /// acquire a serial number.
        /// </summary>
        [Fact]
        public async Task Create_AsHosted_IsNeverMarkedSoftPos_EvenWhenTheRequestSaysSoftPos()
        {
            var host = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null, terminalTypeCode: "SoftPOS");
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            await _h.Sut.CreateWithActorAsync(input);

            _h.Inserted.ShouldHaveSingleItem().IsSoftPos.ShouldBeFalse();
        }

        /// <summary>The hardware identity belongs to the host, so a supplied serial is refused.</summary>
        [Fact]
        public async Task Create_AsHosted_WithASerialNumber_IsRejected()
        {
            var host = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: "SN-NOT-MINE");
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostedSerialNumberNotAllowed");
            _h.Inserted.ShouldBeEmpty();
            _h.CapturedActorCreate.ShouldBeNull();
        }

        /// <summary>A hosted row exists to bill for one merchant, so the PDV is mandatory.</summary>
        [Theory]
        [InlineData(false)] // PdvId omitted entirely
        [InlineData(true)]  // PdvId present but all-zero, which is the same "no merchant"
        public async Task Create_AsHosted_WithoutAMerchant_IsRejected(bool sendAllZeroPdvId)
        {
            var host = _h.GivenHost();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.ParentTerminalId = host.Id;
            input.PdvId = sendAllZeroPdvId ? Guid.Empty : null;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostedMerchantRequired");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>Declaring Hosted without naming a host is refused.</summary>
        [Fact]
        public async Task Create_DeclaredHostedWithNoParent_IsRejected()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.Role = TerminalRole.Hosted;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostedParentRequired");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>The named host must exist. A deleted one does not count.</summary>
        [Fact]
        public async Task Create_AsHosted_OnAnUnknownHost_IsRejected()
        {
            var unknownHostId = Guid.Parse("99999999-9999-9999-9999-999999999999");

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = unknownHostId;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentNotFound");
            ex.Data["HostId"].ShouldBe(unknownHostId);
            _h.Inserted.ShouldBeEmpty();
            _h.CapturedActorCreate.ShouldBeNull();
        }

        /// <summary>A soft-deleted box cannot take new merchants.</summary>
        [Fact]
        public async Task Create_AsHosted_OnASoftDeletedHost_IsRejectedAsUnknown()
        {
            var host = _h.GivenHost(isDeleted: true);

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentNotFound");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// Only a Host can carry merchants. Pointing at an ordinary terminal is a distinct answer from
        /// "that host does not exist" — the caller has named something real, just not a box.
        /// </summary>
        [Fact]
        public async Task Create_AsHosted_OnAStandaloneTerminal_IsRejectedAsNotAHost()
        {
            var standalone = _h.GivenTerminal(externalTerminalId: "TRM-ORDINARY", serialNumber: "SN-ORDINARY");

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-MERCHANT-A", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = standalone.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentIsNotAHost");
            ex.Data["Role"].ShouldBe(nameof(TerminalRole.Standalone));
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// The distinct code S3.1 asks for: one merchant may appear at most once on a given box. This
        /// is the application half of IX_Terminals_ParentTerminalId_PdvId_Active.
        /// </summary>
        [Fact]
        public async Task Create_AsHosted_ForAMerchantAlreadyOnThatHost_IsRejectedWithADistinctCode()
        {
            var host = _h.GivenHost();
            _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-FIRST");

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-SECOND", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateHostedMerchant");
            ex.Code.ShouldNotBe("POSAuth:Terminal:DuplicateExternalId");
            ex.Data["HostId"].ShouldBe(host.Id);
            ex.Data["PdvId"].ShouldBe(MerchantA);
            _h.Inserted.ShouldBeEmpty();
            _h.CapturedActorCreate.ShouldBeNull();
        }

        /// <summary>Two DIFFERENT merchants on one box is the whole point, and is allowed.</summary>
        [Fact]
        public async Task Create_TwoDifferentMerchantsOnOneHost_BothSucceed_AndNeitherGetsATopic()
        {
            var host = _h.GivenHost();
            _h.GivenHostedTerminal(host, MerchantA, externalTerminalId: "TRM-FIRST");

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-SECOND", serialNumber: null);
            input.PdvId = MerchantB;
            input.ParentTerminalId = host.Id;

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.PdvId.ShouldBe(MerchantB);
            stored.ParentTerminalId.ShouldBe(host.Id);
            _h.CapturedNotificationSettings.ShouldBeNull();

            _h.LiveRows.Count(r => r.ParentTerminalId == host.Id).ShouldBe(2);
        }

        /// <summary>The same merchant on two DIFFERENT boxes is allowed: the index is per (host, PDV).</summary>
        [Fact]
        public async Task Create_TheSameMerchantOnADifferentHost_IsAllowed()
        {
            var hostOne = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-1", serialNumber: "SN-BOX-1");
            var hostTwo = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-2", serialNumber: "SN-BOX-2");
            _h.GivenHostedTerminal(hostOne, MerchantA, externalTerminalId: "TRM-ON-BOX-1");

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-ON-BOX-2", serialNumber: null);
            input.PdvId = MerchantA;
            input.ParentTerminalId = hostTwo.Id;

            await _h.Sut.CreateWithActorAsync(input);

            _h.Inserted.ShouldHaveSingleItem().ParentTerminalId.ShouldBe(hostTwo.Id);
        }
    }
}
