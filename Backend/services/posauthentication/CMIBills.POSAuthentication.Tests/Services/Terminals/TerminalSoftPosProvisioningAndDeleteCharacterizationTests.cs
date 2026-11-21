// ---------------------------------------------------------------------------------------------
//  CHARACTERIZATION TESTS - S0.3 Terminal CRUD
//  TerminalsAppService.SetSoftPosDeviceCodeAsync + DeleteWithActorAsync
//
//  These tests describe the behaviour that EXISTS TODAY on branch feature/multimerchant-tpe.
//  They are expected to be GREEN. A failure means either a real regression, or a deliberate
//  behaviour change that must be reviewed together with the test - never "fix" the system to make
//  one of these pass.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.Shared.Etos.MerchantConfigs;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;
using TerminalConfigChangedEto = CMIBills.POSAuthentication.Events.Etos.TerminalConfigChangedEto;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalSoftPosProvisioningAndDeleteCharacterizationTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        // ======================================================== B33 the SoftPOS-only gate

        /// <summary>
        /// B33 - the gate reads the PERSISTED IsSoftPos flag, not TerminalTypeId. A row that drifted
        /// (TypeId = SoftPOS but IsSoftPos = false, see B13) can therefore never be activated here.
        /// </summary>
        [Fact]
        public async Task Characterization_SetSoftPosDeviceCode_NonSoftPosTerminal_ThrowsNotSoftPos()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-HW", serialNumber: "SN-HW", isSoftPos: false);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.SetSoftPosDeviceCodeAsync(target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = "ANDROID-9" }));

            ex.Code.ShouldBe("POSAuth:Terminal:NotSoftPos");
            ex.Message.ShouldBe("Device code can only be set on a SoftPOS terminal.");
            target.SerialNumber.ShouldBe("SN-HW");
            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        /// <summary>B33 - a blank device code is refused earlier still, by ABP's Check helper.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Characterization_SetSoftPosDeviceCode_BlankSerialNumber_ThrowsArgumentException(string? serialNumber)
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-SP", serialNumber: string.Empty, isSoftPos: true);

            var ex = await Should.ThrowAsync<ArgumentException>(
                _h.Sut.SetSoftPosDeviceCodeAsync(target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = serialNumber! }));

            ex.ParamName.ShouldBe("SerialNumber");
            ex.Message.ShouldStartWith("SerialNumber can not be null, empty or white space!");
            ex.ShouldNotBeOfType<BusinessException>();
            _h.Updated.ShouldBeEmpty();
        }

        // ============================================================= B34 uniqueness excluding self

        /// <summary>B34 - a device code already held by another terminal is refused.</summary>
        [Fact]
        public async Task Characterization_SetSoftPosDeviceCode_DeviceCodeHeldByAnotherTerminal_ThrowsDuplicateSerialNumber()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-OTHER", serialNumber: "ANDROID-1");
            var target = _h.GivenTerminal(externalTerminalId: "TRM-SP", serialNumber: string.Empty, isSoftPos: true);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.SetSoftPosDeviceCodeAsync(target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = "ANDROID-1" }));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateSerialNumber");
            ex.Message.ShouldBe("A terminal with SerialNumber 'ANDROID-1' already exists");
            target.SerialNumber.ShouldBe(string.Empty);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>B34 - re-setting a terminal's OWN current device code is allowed (the guard excludes self).</summary>
        [Fact]
        public async Task Characterization_SetSoftPosDeviceCode_ReSettingItsOwnDeviceCode_IsAllowed()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-SP", serialNumber: "ANDROID-1", isSoftPos: true, imprint: string.Empty);

            var dto = await _h.Sut.SetSoftPosDeviceCodeAsync(
                target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = "ANDROID-1" });

            dto.SerialNumber.ShouldBe("ANDROID-1");
            target.SerialNumber.ShouldBe("ANDROID-1");
        }

        // ============================================================ B35 what provisioning writes

        /// <summary>
        /// B35 - a successful provisioning writes ONLY the SerialNumber. In particular the Imprint is
        /// NOT regenerated on this path (contrast B27, where UpdateWithActorAsync does regenerate it),
        /// so a SoftPOS keeps its empty imprint.
        /// </summary>
        [Fact]
        public async Task Characterization_SetSoftPosDeviceCode_WritesOnlyTheSerialNumber_AndLeavesTheImprintEmpty()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-SP",
                serialNumber: string.Empty,
                isSoftPos: true,
                macAddress: "AA:AA:AA:AA:AA:AA",
                imprint: string.Empty);

            var originalPdvId = target.PdvId;
            var originalTypeId = target.TerminalTypeId;
            var originalMac = target.MacAddress;
            var originalIp = target.IpAddress;
            var originalConfigurationHash = target.ConfigurationHash;
            var originalPublicKey = target.PublicKey;
            var originalBillGroupId = target.BillGroupId;
            var originalExternalId = target.ExternalTerminalId;
            var originalActorId = target.ActorId;

            var dto = await _h.Sut.SetSoftPosDeviceCodeAsync(
                target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = "ANDROID-1" });

            target.SerialNumber.ShouldBe("ANDROID-1");
            target.Imprint.ShouldBe(string.Empty);
            target.IsSoftPos.ShouldBeTrue();
            _h.Cryptography.DidNotReceive().GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>());

            target.PdvId.ShouldBe(originalPdvId);
            target.TerminalTypeId.ShouldBe(originalTypeId);
            target.MacAddress.ShouldBe(originalMac);
            target.IpAddress.ShouldBe(originalIp);
            target.ConfigurationHash.ShouldBe(originalConfigurationHash);
            target.PublicKey.ShouldBe(originalPublicKey);
            target.BillGroupId.ShouldBe(originalBillGroupId);
            target.ExternalTerminalId.ShouldBe(originalExternalId);
            target.ActorId.ShouldBe(originalActorId);

            dto.SerialNumber.ShouldBe("ANDROID-1");
            dto.Imprint.ShouldBe(string.Empty);
        }

        /// <summary>B31/B35 - provisioning publishes exactly one TerminalConfigChangedEto and no actor event.</summary>
        [Fact]
        public async Task Characterization_SetSoftPosDeviceCode_PublishesExactlyOneTerminalConfigChangedEto()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-SP", serialNumber: string.Empty, isSoftPos: true, imprint: string.Empty);

            await _h.Sut.SetSoftPosDeviceCodeAsync(target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = "ANDROID-1" });

            var eto = _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldHaveSingleItem();
            eto.TerminalId.ShouldBe(target.Id);
            _h.PublishedEvents.OfType<ActorCleanupRequiredEvent>().ShouldBeEmpty();
            _h.PublishedEvents.Count.ShouldBe(1);
        }

        // ================================================================= B36 delete

        /// <summary>
        /// B36 - SURPRISE: DeleteWithActorAsync never reads its own `deleteActor` parameter. Passing
        /// false still publishes ActorCleanupRequiredEvent. The terminal itself is SOFT-deleted
        /// (Terminal is a FullAuditedAggregateRoot), and no TerminalConfigChangedEto is emitted.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Characterization_DeleteWithActor_IgnoresTheDeleteActorFlag_AndAlwaysRequestsActorCleanup(bool deleteActor)
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-D", serialNumber: "SN-D");
            var actorId = target.ActorId;

            await _h.Sut.DeleteWithActorAsync(target.Id, deleteActor);

            _h.Deleted.ShouldHaveSingleItem().ShouldBeSameAs(target);
            target.IsDeleted.ShouldBeTrue();
            _h.Rows.ShouldContain(target); // soft delete: the row stays

            var cleanup = _h.PublishedEvents.OfType<ActorCleanupRequiredEvent>().ShouldHaveSingleItem();
            cleanup.ActorId.ShouldBe(actorId);
            cleanup.Reason.ShouldBe("Terminal Deleted");

            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldBeEmpty();
        }

        /// <summary>B36 - the default is deleteActor: true, and it behaves identically.</summary>
        [Fact]
        public async Task Characterization_DeleteWithActor_DefaultsToDeleteActorTrue()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-D", serialNumber: "SN-D");

            await _h.Sut.DeleteWithActorAsync(target.Id);

            _h.PublishedEvents.OfType<ActorCleanupRequiredEvent>()
                .ShouldHaveSingleItem()
                .Reason.ShouldBe("Terminal Deleted");
        }

        /// <summary>B36 - deleting an unknown terminal fails on the lookup and publishes nothing.</summary>
        [Fact]
        public async Task Characterization_DeleteWithActor_UnknownTerminal_ThrowsEntityNotFoundAndPublishesNothing()
        {
            await Should.ThrowAsync<Volo.Abp.Domain.Entities.EntityNotFoundException>(
                _h.Sut.DeleteWithActorAsync(Guid.NewGuid()));

            _h.Deleted.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }
    }
}
