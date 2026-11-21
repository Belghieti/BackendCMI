// ---------------------------------------------------------------------------------------------
//  S3.2 - PdvId, ExternalTerminalId and ParentTerminalId are fixed at creation.
//
//  The three of them are what a row uses to say what it IS. Letting the generic back-office patch
//  move any of them would let a live box change role - or change merchant - underneath a session
//  that is already open, and a payment in flight would settle to somebody else.
//
//  The other half of this story is just as important and is asserted here too: EVERYTHING ELSE
//  stays updatable, and re-sending the CURRENT value of an immutable field is still a no-op, so a
//  client that round-trips the whole terminal is unaffected. Two Epic 0 characterization tests were
//  re-baselined for this - see the header of TerminalUpdateWithActorCharacterizationTests.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Volo.Abp;
using Xunit;
using TerminalConfigChangedEto = CMIBills.POSAuthentication.Events.Etos.TerminalConfigChangedEto;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalImmutabilityTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        /// <summary>An update DTO whose ActorIsActive MATCHES the fetched actor, so the actor is left alone.</summary>
        private UpdateTerminalWithActorDto NoActorChange() => new()
        {
            ActorId = Guid.Parse(_h.ActorReturnedByGet.Id),
            ActorIsActive = _h.ActorReturnedByGet.IsActive
        };

        // ================================================================================== PdvId

        /// <summary>Moving a terminal to another merchant is refused, and nothing is written.</summary>
        [Fact]
        public async Task Update_ChangingThePdvId_IsRefused()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y", pdvId: MerchantA);

            var input = NoActorChange();
            input.PdvId = MerchantB;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(target.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:PdvIdIsImmutable");
            ex.Message.ShouldBe("A terminal's merchant is fixed when the terminal is created.");
            ex.Data["TerminalId"].ShouldBe(target.Id);

            target.PdvId.ShouldBe(MerchantA);
            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        /// <summary>Re-sending the merchant a terminal already has is a no-op, not a rejection.</summary>
        [Fact]
        public async Task Update_ResendingTheSamePdvId_IsAccepted()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y", pdvId: MerchantA);

            var input = NoActorChange();
            input.PdvId = MerchantA;

            await Should.NotThrowAsync(_h.Sut.UpdateWithActorAsync(target.Id, input));

            target.PdvId.ShouldBe(MerchantA);
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(target);
        }

        /// <summary>
        /// A HOST has a null merchant, and giving it one - even the all-zero Guid, which would quietly
        /// turn the box into a merchant-less Standalone row - is refused. This is the case a
        /// "compare against Guid.Empty" implementation would have let through.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Update_GivingAHostAMerchant_IsRefused(bool sendAllZeroPdvId)
        {
            var host = _h.GivenHost();
            host.Role.ShouldBe(TerminalRole.Host);

            var input = NoActorChange();
            input.PdvId = sendAllZeroPdvId ? Guid.Empty : MerchantA;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(host.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:PdvIdIsImmutable");
            host.PdvId.ShouldBeNull();
            host.Role.ShouldBe(TerminalRole.Host);
            _h.Updated.ShouldBeEmpty();
        }

        // ==================================================================== ExternalTerminalId

        /// <summary>Re-sending the terminal's own code is a no-op.</summary>
        [Fact]
        public async Task Update_ResendingTheSameExternalTerminalId_IsAccepted()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var input = NoActorChange();
            input.ExternalTerminalId = "TRM-Y";

            await Should.NotThrowAsync(_h.Sut.UpdateWithActorAsync(target.Id, input));

            target.ExternalTerminalId.ShouldBe("TRM-Y");
        }

        // ===================================================================== ParentTerminalId

        /// <summary>Re-homing a merchant through the generic update is refused: use detach/attach.</summary>
        [Fact]
        public async Task Update_ChangingTheHost_IsRefused()
        {
            var hostOne = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-1", serialNumber: "SN-BOX-1");
            var hostTwo = _h.GivenHost(externalTerminalId: "DEV-SN-BOX-2", serialNumber: "SN-BOX-2");
            var hosted = _h.GivenHostedTerminal(hostOne, MerchantA);

            var input = NoActorChange();
            input.ParentTerminalId = hostTwo.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(hosted.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentTerminalIdIsImmutable");
            ex.Message.ShouldContain("hosted/{hostedId}");

            hosted.ParentTerminalId.ShouldBe(hostOne.Id);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>Hosting a Standalone terminal through the generic update is refused too.</summary>
        [Fact]
        public async Task Update_GivingAStandaloneTerminalAHost_IsRefused()
        {
            var host = _h.GivenHost();
            var standalone = _h.GivenTerminal(
                externalTerminalId: "TRM-Y", serialNumber: "SN-Y", pdvId: MerchantA);

            var input = NoActorChange();
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(standalone.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:ParentTerminalIdIsImmutable");
            standalone.ParentTerminalId.ShouldBeNull();
            standalone.Role.ShouldBe(TerminalRole.Standalone);
        }

        /// <summary>Re-sending a hosted terminal's current host is a no-op.</summary>
        [Fact]
        public async Task Update_ResendingTheSameHost_IsAccepted()
        {
            var host = _h.GivenHost();
            var hosted = _h.GivenHostedTerminal(host, MerchantA);

            var input = NoActorChange();
            input.ParentTerminalId = host.Id;
            input.PdvId = MerchantA;
            input.ExternalTerminalId = hosted.ExternalTerminalId;

            await Should.NotThrowAsync(_h.Sut.UpdateWithActorAsync(hosted.Id, input));

            hosted.ParentTerminalId.ShouldBe(host.Id);
            hosted.Role.ShouldBe(TerminalRole.Hosted);
        }

        // =========================================================== the hosted terminal's type

        /// <summary>A hosted row's type belongs to its host and cannot be set independently.</summary>
        [Fact]
        public async Task Update_ChangingAHostedTerminalsType_IsRefused()
        {
            var hostTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var host = _h.GivenHost(terminalTypeId: hostTypeId);
            var hosted = _h.GivenHostedTerminal(host, MerchantA);

            var input = NoActorChange();
            input.TerminalTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(hosted.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:HostedTerminalTypeIsInherited");
            hosted.TerminalTypeId.ShouldBe(hostTypeId);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// The same change on a STANDALONE terminal is still allowed - the inheritance rule is about
        /// hosted rows only, and Epic 0's B32 already records that changing the type never changes
        /// IsSoftPos.
        /// </summary>
        [Fact]
        public async Task Update_ChangingAStandaloneTerminalsType_IsStillAllowed()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y", pdvId: MerchantA);
            var newTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333");

            var input = NoActorChange();
            input.TerminalTypeId = newTypeId;

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.TerminalTypeId.ShouldBe(newTypeId);
        }

        // ==================================================== everything else stays updatable

        /// <summary>
        /// The other half of S3.2: the fields the back office actually edits day to day are untouched
        /// by the immutability rule, in a single request that changes all of them at once.
        /// </summary>
        [Fact]
        public async Task Update_TheEditableFields_AreStillEditable_InOneRequest()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y", pdvId: MerchantA);
            var newStatusId = Guid.Parse("44444444-4444-4444-4444-444444444444");
            var newBrandId = Guid.Parse("55555555-5555-5555-5555-555555555555");
            var newModelId = Guid.Parse("66666666-6666-6666-6666-666666666666");

            var input = NoActorChange();
            input.PdvId = MerchantA;                       // unchanged, therefore allowed
            input.ExternalTerminalId = "TRM-Y";            // unchanged, therefore allowed
            input.TerminalStatusId = newStatusId;
            input.TerminalBrandId = newBrandId;
            input.TerminalModelId = newModelId;
            input.BillGroupId = "BG-NEW";
            input.IpAddress = "172.16.0.1";
            input.BatteryLevel = 12;

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.TerminalStatusId.ShouldBe(newStatusId);
            target.TerminalBrandId.ShouldBe(newBrandId);
            target.TerminalModelId.ShouldBe(newModelId);
            target.BillGroupId.ShouldBe("BG-NEW");
            target.IpAddress.ShouldBe("172.16.0.1");
            target.BatteryLevel.ShouldBe(12);

            target.PdvId.ShouldBe(MerchantA);
            target.ExternalTerminalId.ShouldBe("TRM-Y");

            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldHaveSingleItem()
                .TerminalId.ShouldBe(target.Id);
        }

        // ============================================ the Suite-generated CRUD route, same rules

        /// <summary>
        /// The generated <c>PUT /terminals/{id}</c> writes every field unconditionally, so without a
        /// guard it would be a way around the rule <c>with-actor</c> enforces. It is not.
        /// </summary>
        [Fact]
        public async Task GeneratedUpdate_ChangingThePdvId_IsRefusedToo()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y", pdvId: MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.UpdateAsync(target.Id, GeneratedUpdateDto(target, MerchantB)));

            ex.Code.ShouldBe("POSAuth:Terminal:PdvIdIsImmutable");
            target.PdvId.ShouldBe(MerchantA);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// And a Host cannot be edited through it at all: TerminalUpdateDto.PdvId is a non-nullable
        /// Guid, so every request the route can express would give the box a merchant.
        /// </summary>
        [Fact]
        public async Task GeneratedUpdate_OnAHost_IsAlwaysRefused()
        {
            var host = _h.GivenHost();

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.UpdateAsync(host.Id, GeneratedUpdateDto(host, Guid.Empty)));

            ex.Code.ShouldBe("POSAuth:Terminal:PdvIdIsImmutable");
            host.PdvId.ShouldBeNull();
            host.Role.ShouldBe(TerminalRole.Host);
        }

        /// <summary>The generated delete refuses a host that still carries merchants, like the other one.</summary>
        [Fact]
        public async Task GeneratedDelete_OfAHostWithMerchants_IsRefusedToo()
        {
            var host = _h.GivenHost();
            _h.GivenHostedTerminal(host, MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.DeleteAsync(host.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:HostHasHostedTerminals");
            host.IsDeleted.ShouldBeFalse();
        }

        /// <summary>
        /// The host guard must not change what DELETE answers for an id that is not there.
        ///
        /// <para>
        /// The generated base is a find-then-return-if-null no-op, so <c>DELETE</c> on an unknown id
        /// has always been a 2xx. Fetching the row with <c>GetAsync</c> to feed the guard would throw
        /// <c>EntityNotFoundException</c> and turn that into a 404 for every caller — a public contract
        /// change nobody asked for, arriving as a side effect of a guard that only has anything to do
        /// when the row exists. No row, nothing to guard.
        /// </para>
        /// </summary>
        [Fact]
        public async Task GeneratedDelete_OfAnUnknownId_IsStillASilentNoOp_NotA404()
        {
            await Should.NotThrowAsync(_h.Sut.DeleteAsync(Guid.NewGuid()));
        }

        private static TerminalUpdateDto GeneratedUpdateDto(Terminal current, Guid pdvId) => new()
        {
            ActorId = current.ActorId,
            PdvId = pdvId,
            SerialNumber = current.SerialNumber,
            ConfigurationHash = current.ConfigurationHash,
            Imprint = current.Imprint,
            PublicKey = current.PublicKey,
            InstallationDate = current.InstallationDate,
            LastActivity = current.LastActivity,
            LastRebootTime = current.LastRebootTime
        };

        /// <summary>
        /// S3.2 explicitly: the SoftPOS device-code setter is unaffected. It writes SerialNumber, which
        /// is not one of the three immutable columns, and it never touches them.
        /// </summary>
        [Fact]
        public async Task SetSoftPosDeviceCode_IsUnaffectedByTheImmutabilityRule()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-SP",
                serialNumber: string.Empty,
                isSoftPos: true,
                pdvId: MerchantA,
                imprint: string.Empty);

            var dto = await _h.Sut.SetSoftPosDeviceCodeAsync(
                target.Id, new SetSoftPosDeviceCodeDto { SerialNumber = "ANDROID-1" });

            dto.SerialNumber.ShouldBe("ANDROID-1");
            target.SerialNumber.ShouldBe("ANDROID-1");
            target.PdvId.ShouldBe(MerchantA);
            target.ExternalTerminalId.ShouldBe("TRM-SP");
            target.ParentTerminalId.ShouldBeNull();
        }
    }
}
