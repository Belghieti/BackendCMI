// ---------------------------------------------------------------------------------------------
//  CHARACTERIZATION TESTS - S0.3 Terminal CRUD / TerminalsAppService.UpdateWithActorAsync
//
//  These tests describe the behaviour that EXISTS TODAY on branch feature/multimerchant-tpe.
//  They are expected to be GREEN. A failure means either a real regression, or a deliberate
//  behaviour change that must be reviewed together with the test - never "fix" the system to make
//  one of these pass.
//
//  The update path carries the largest number of recorded-but-not-endorsed behaviours in S0.3
//  (silent actor deactivation, an unwrapped 500 after a committed actor change, a different error
//  code than the create path for the same concept). Each is flagged SURPRISE.
//
//  TWO TESTS IN THIS FILE WERE RE-BASELINED BY EPIC 3 / S3.2, ON PURPOSE:
//    * Characterization_UpdateWithActor_SuppliedFieldsOverwriteTheStoredValues - PdvId and
//      ExternalTerminalId were removed from the "supplied values overwrite" set;
//    * Characterization_UpdateWithActor_DuplicateExternalTerminalId_UsesADifferentCodeThanCreate ->
//      ..._AnyExternalTerminalIdChange_IsRefusedAsImmutable.
//  Both because PdvId / ExternalTerminalId / ParentTerminalId became immutable after creation. Each
//  method's doc comment states what it used to record and why that stopped being true.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.Shared.Etos.MerchantConfigs;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Xunit;
using TerminalConfigChangedEto = CMIBills.POSAuthentication.Events.Etos.TerminalConfigChangedEto;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalUpdateWithActorCharacterizationTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        /// <summary>An update DTO whose ActorIsActive MATCHES the fetched actor, so the actor is left alone.</summary>
        private UpdateTerminalWithActorDto NoActorChange() => new()
        {
            ActorId = Guid.Parse(_h.ActorReturnedByGet.Id),
            ActorIsActive = _h.ActorReturnedByGet.IsActive
        };

        // ================================================================== B22 unknown terminal

        /// <summary>B22 - an unknown terminal id fails at the very first statement, before any validation.</summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_UnknownTerminalId_ThrowsEntityNotFoundBeforeAnyValidation()
        {
            await Should.ThrowAsync<EntityNotFoundException>(
                _h.Sut.UpdateWithActorAsync(Guid.NewGuid(), new UpdateTerminalWithActorDto
                {
                    ActorId = Guid.NewGuid(),
                    SerialNumber = "SN-WHATEVER",
                    ExternalTerminalId = "TRM-WHATEVER"
                }));

            _h.CapturedActorUpdate.ShouldBeNull();
            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        // ============================================================== B23 / B24 / B25 clashes

        /// <summary>
        /// B23 - a SerialNumber already held by ANOTHER terminal is refused. SURPRISE: unlike the
        /// create path, this overload supplies only a code, so .Message is the .NET default.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_SerialNumberHeldByAnotherTerminal_ThrowsDuplicateSerialNumberWithDefaultMessage()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-X", serialNumber: "SN-X");
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var input = NoActorChange();
            input.SerialNumber = "SN-X";

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(target.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateSerialNumber");
            ex.Message.ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");

            target.SerialNumber.ShouldBe("SN-Y");
            _h.CapturedActorUpdate.ShouldBeNull();
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// B24 - a terminal may KEEP its own SerialNumber: the short-circuit means the clash query is
        /// never even executed, and the imprint is left exactly as it was.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_KeepingItsOwnSerialNumber_SkipsTheClashQueryAndLeavesTheImprint()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y", imprint: "ORIGINAL-IMPRINT");

            var input = NoActorChange();
            input.SerialNumber = "SN-Y";
            input.ExternalTerminalId = "TRM-Y";

            await Should.NotThrowAsync(_h.Sut.UpdateWithActorAsync(target.Id, input));

            // AnyAsync goes through GetQueryableAsync; neither guard ran.
            _ = _h.Repository.DidNotReceive().GetQueryableAsync();
            target.SerialNumber.ShouldBe("SN-Y");
            target.Imprint.ShouldBe("ORIGINAL-IMPRINT");
            _h.Cryptography.DidNotReceive().GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>());
        }

        /// <summary>
        /// B25 - <b>RE-BASELINED BY S3.2, DELIBERATELY.</b>
        ///
        /// <para>
        /// It used to record that renaming a terminal onto a code another terminal already held was
        /// refused as "POSAuth:Terminal:DuplicateExternalTerminalId" - spelled differently from the
        /// create path's "POSAuth:Terminal:DuplicateExternalId", which clients had to handle twice.
        /// </para>
        ///
        /// <para>
        /// S3.2 makes ExternalTerminalId immutable, so that comparison no longer describes anything:
        /// the rename is refused because it is a rename, whether or not the new code is free. The old
        /// duplicate query could only ever run on a request that changed the code, so it was removed
        /// rather than left as unreachable defence - keeping it would have meant reporting the same
        /// refusal two different ways depending on an irrelevant property of the value. Uniqueness
        /// itself never lived there: it lives in the create path and in
        /// IX_Terminals_ExternalTerminalId_Active.
        /// </para>
        ///
        /// <para>
        /// What is recorded now: BOTH the colliding rename and the free-code rename are refused,
        /// identically, and the create path's code is untouched.
        /// </para>
        /// </summary>
        [Theory]
        [InlineData("TRM-X")]  // a code another live terminal already holds
        [InlineData("TRM-FREE")] // a code nobody holds
        public async Task Characterization_UpdateWithActor_AnyExternalTerminalIdChange_IsRefusedAsImmutable(
            string requestedExternalTerminalId)
        {
            _h.GivenTerminal(externalTerminalId: "TRM-X", serialNumber: "SN-X");
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var input = NoActorChange();
            input.ExternalTerminalId = requestedExternalTerminalId;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.UpdateWithActorAsync(target.Id, input));

            ex.Code.ShouldBe("POSAuth:Terminal:ExternalTerminalIdIsImmutable");
            ex.Code.ShouldNotBe("POSAuth:Terminal:DuplicateExternalTerminalId");
            ex.Message.ShouldBe("A terminal's code is fixed when the terminal is created.");
            ex.Data["TerminalId"].ShouldBe(target.Id);

            target.ExternalTerminalId.ShouldBe("TRM-Y");
            _h.Updated.ShouldBeEmpty();
            _h.CapturedActorUpdate.ShouldBeNull();
        }

        // ================================================================ B26 null-means-no-change

        /// <summary>
        /// B26 - the update is a null-means-no-change patch: every omitted field keeps its previous
        /// value, and ActorId can never change through this endpoint (it is pinned to null).
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_OmittedFieldsArePreservedAndActorIdCanNeverChange()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var originalActorId = target.ActorId;
            var originalPdvId = target.PdvId;
            var originalBrandId = target.TerminalBrandId;
            var originalModelId = target.TerminalModelId;
            var originalTypeId = target.TerminalTypeId;
            var originalStatusId = target.TerminalStatusId;
            var originalInstallationDate = target.InstallationDate;
            var originalBattery = target.BatteryLevel;
            var originalTemperature = target.Temperature;
            var originalUptime = target.Uptime;
            var originalConfigurationHash = target.ConfigurationHash;
            var originalPublicKey = target.PublicKey;
            var originalMac = target.MacAddress;
            var originalIp = target.IpAddress;
            var originalBillGroupId = target.BillGroupId;
            var originalParentActorId = target.ParentActorId;

            var input = NoActorChange();
            input.ActorId = Guid.NewGuid(); // deliberately a DIFFERENT actor id

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(target);
            target.ActorId.ShouldBe(originalActorId);
            target.PdvId.ShouldBe(originalPdvId);
            target.TerminalBrandId.ShouldBe(originalBrandId);
            target.TerminalModelId.ShouldBe(originalModelId);
            target.TerminalTypeId.ShouldBe(originalTypeId);
            target.TerminalStatusId.ShouldBe(originalStatusId);
            target.InstallationDate.ShouldBe(originalInstallationDate);
            target.BatteryLevel.ShouldBe(originalBattery);
            target.Temperature.ShouldBe(originalTemperature);
            target.Uptime.ShouldBe(originalUptime);
            target.ConfigurationHash.ShouldBe(originalConfigurationHash);
            target.PublicKey.ShouldBe(originalPublicKey);
            target.MacAddress.ShouldBe(originalMac);
            target.IpAddress.ShouldBe(originalIp);
            target.BillGroupId.ShouldBe(originalBillGroupId);
            target.ParentActorId.ShouldBe(originalParentActorId);
            target.SerialNumber.ShouldBe("SN-Y");
            target.ExternalTerminalId.ShouldBe("TRM-Y");
        }

        /// <summary>
        /// B26 - the asymmetry that goes with it: an EMPTY STRING is a real write, only null is a skip.
        /// (Demonstrated on ConfigurationHash; the same on SerialNumber would trip the imprint
        /// regeneration documented in B27.)
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_EmptyStringIsAWrite_OnlyNullIsASkip()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");
            target.ConfigurationHash.ShouldBe("EXISTING-CFG");

            var input = NoActorChange();
            input.ConfigurationHash = string.Empty;

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.ConfigurationHash.ShouldBe(string.Empty);
        }

        /// <summary>
        /// B26 - supplied values do overwrite, field by field.
        ///
        /// <para>
        /// <b>NARROWED BY S3.2, DELIBERATELY.</b> This test used to include <c>PdvId</c> and
        /// <c>ExternalTerminalId</c> in the set of fields a supplied value overwrites. Those two - with
        /// <c>ParentTerminalId</c>, which this DTO did not carry at the time - are now immutable after
        /// creation, because together they decide what a row IS and a live box must not be able to
        /// change role, or merchant, underneath an already-open session. They moved to
        /// <c>TerminalImmutabilityTests</c>, which asserts the refusal. Everything else about a
        /// terminal is still freely updatable, which is what the fields left here record.
        /// </para>
        ///
        /// <para>
        /// Note <c>ParentActorId</c> stays: despite the name it is the terminal's actor-hierarchy
        /// parent, not its host, and it is unrelated to the multi-merchant parent link.
        /// </para>
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_SuppliedFieldsOverwriteTheStoredValues()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var newParentActorId = Guid.NewGuid();
            var newLastActivity = new DateTime(2026, 5, 5, 5, 5, 5, DateTimeKind.Utc);
            var newTerminalStatusId = Guid.NewGuid();

            var input = NoActorChange();
            input.ParentActorId = newParentActorId;
            input.LastActivity = newLastActivity;
            input.TerminalStatusId = newTerminalStatusId;
            input.BatteryLevel = 3;
            input.SignalStrength = -99;
            input.Temperature = 40.25;
            input.Uptime = 42L;
            input.PublicKey = "NEW-PK";
            input.IpAddress = "172.16.0.1";
            input.BillGroupId = "BG-NEW";

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.ParentActorId.ShouldBe(newParentActorId);
            target.LastActivity.ShouldBe(newLastActivity);
            target.TerminalStatusId.ShouldBe(newTerminalStatusId);
            target.BatteryLevel.ShouldBe(3);
            target.SignalStrength.ShouldBe(-99);
            target.Temperature.ShouldBe(40.25);
            target.Uptime.ShouldBe(42L);
            target.PublicKey.ShouldBe("NEW-PK");
            target.IpAddress.ShouldBe("172.16.0.1");
            target.BillGroupId.ShouldBe("BG-NEW");
        }

        // ==================================================================== B27 imprint on update

        /// <summary>
        /// B27 - SURPRISE: changing only the MacAddress of a SoftPOS that has no device code raises a
        /// RAW ArgumentException from the imprint generator. The call sits OUTSIDE the try that
        /// produces POSAuth:Terminal:UpdateFailed, so there is no wrapping and no rollback event -
        /// and any actor change already made stays committed.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_SoftPosWithNoDeviceCode_MacChange_ThrowsUnwrappedArgumentExceptionAfterTheActorWasUpdated()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-SP",
                serialNumber: string.Empty,
                isSoftPos: true,
                macAddress: "AA:AA:AA:AA:AA:AA",
                imprint: string.Empty);

            var input = new UpdateTerminalWithActorDto
            {
                ActorId = Guid.Parse(_h.ActorReturnedByGet.Id),
                ActorIsActive = false, // differs from the fetched actor => the actor IS updated first
                MacAddress = "BB:BB:BB:BB:BB:BB"
            };

            var ex = await Should.ThrowAsync<ArgumentException>(_h.Sut.UpdateWithActorAsync(target.Id, input));

            ex.ParamName.ShouldBe("serialNumber");
            ex.Message.ShouldStartWith("Serial number cannot be empty.");
            ex.ShouldNotBeOfType<BusinessException>();

            _h.CapturedActorUpdate.ShouldNotBeNull();           // the actor change was already committed...
            _h.PublishedEvents.OfType<ActorRollbackRequiredEvent>().ShouldBeEmpty(); // ...and is NOT rolled back
            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldBeEmpty();
            target.MacAddress.ShouldBe("AA:AA:AA:AA:AA:AA");
        }

        /// <summary>
        /// B27 - SURPRISE: for a SoftPOS that DOES have a device code, touching serial or mac writes a
        /// real hardware imprint onto a SoftPOS row, breaking the create-time invariant (B10/B11) that
        /// a SoftPOS carries an empty imprint. Nothing in the update path checks IsSoftPos.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_SoftPosWithDeviceCode_MacChange_WritesANonEmptyImprintOntoASoftPosRow()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-SP",
                serialNumber: "ANDROID-1",
                isSoftPos: true,
                macAddress: "AA:AA:AA:AA:AA:AA",
                imprint: string.Empty);

            var input = NoActorChange();
            input.MacAddress = "BB:BB:BB:BB:BB:BB";

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.Imprint.ShouldBe(_h.ExpectedImprint("ANDROID-1", "BB:BB:BB:BB:BB:BB"));
            target.Imprint.ShouldNotBe(string.Empty);
            target.IsSoftPos.ShouldBeTrue();
        }

        /// <summary>B27 - a serial change alone also regenerates the imprint.</summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_SerialChange_RegeneratesTheImprintFromTheNewSerialAndTheStoredMac()
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-Y", serialNumber: "SN-Y", macAddress: "AA:AA:AA:AA:AA:AA");

            var input = NoActorChange();
            input.SerialNumber = "SN-Y2";

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.SerialNumber.ShouldBe("SN-Y2");
            target.Imprint.ShouldBe(_h.ExpectedImprint("SN-Y2", "AA:AA:AA:AA:AA:AA"));
        }

        // ============================================================= B28 the outbound ActorUpdateDto

        /// <summary>
        /// B28 - SURPRISE: UpdateTerminalWithActorDto.ActorIsActive is a NON-NULLABLE bool defaulting
        /// to false, and the actor is considered "needing update" whenever it differs. A PATCH-style
        /// call that simply omits the field therefore silently DEACTIVATES an active actor. The
        /// outbound DTO also carries the CALLER-supplied ActorId, an empty ActorTypeId and a null
        /// ConcurrencyStamp.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_OmittedActorIsActive_SilentlyDeactivatesTheActor()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");
            _h.ActorReturnedByGet.IsActive.ShouldBeTrue();

            var callerSuppliedActorId = Guid.NewGuid();

            await _h.Sut.UpdateWithActorAsync(target.Id, new UpdateTerminalWithActorDto
            {
                ActorId = callerSuppliedActorId
                // ActorName / ActorCode / ActorDescription omitted, ActorIsActive defaults to false
            });

            _h.CapturedActorUpdate.ShouldNotBeNull();
            _h.CapturedActorUpdate!.IsActive.ShouldBeFalse();
            _h.CapturedActorUpdate.Id.ShouldBe(callerSuppliedActorId);
            _h.CapturedActorUpdate.Id.ShouldNotBe(target.ActorId);
            _h.CapturedActorUpdate.Name.ShouldBe(_h.ActorReturnedByGet.Name);
            _h.CapturedActorUpdate.Code.ShouldBe(_h.ActorReturnedByGet.Code);
            _h.CapturedActorUpdate.Description.ShouldBe(_h.ActorReturnedByGet.Description);
            _h.CapturedActorUpdate.ActorTypeId.ShouldBe(Guid.Empty);
            _h.CapturedActorUpdate.ConcurrencyStamp.ShouldBeNull();
        }

        /// <summary>B28 - when nothing about the actor differs, no actor call is made at all.</summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_ActorUnchanged_DoesNotCallUpdateActor()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var input = NoActorChange();
            input.ActorName = _h.ActorReturnedByGet.Name;
            input.ActorCode = _h.ActorReturnedByGet.Code;
            input.ActorDescription = _h.ActorReturnedByGet.Description;

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            _h.CapturedActorUpdate.ShouldBeNull();
        }

        /// <summary>B28 - a changed actor name is forwarded, the untouched fields fall back to the fetched actor.</summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_ChangedActorName_IsForwarded_UntouchedFieldsFallBackToTheFetchedActor()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            var input = NoActorChange();
            input.ActorName = "renamed";

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            _h.CapturedActorUpdate.ShouldNotBeNull();
            _h.CapturedActorUpdate!.Name.ShouldBe("renamed");
            _h.CapturedActorUpdate.Code.ShouldBe(_h.ActorReturnedByGet.Code);
            _h.CapturedActorUpdate.Description.ShouldBe(_h.ActorReturnedByGet.Description);
            _h.CapturedActorUpdate.IsActive.ShouldBeTrue();
        }

        // ==================================================================== B29 / B30 failures

        /// <summary>
        /// B29 - when the actor HAD been updated and the terminal write then fails, the pre-update
        /// actor snapshot is published as a rollback request before POSAuth:Terminal:UpdateFailed.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_TerminalWriteFailsAfterAnActorUpdate_PublishesTheRollbackSnapshot()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");
            _h.GivenTerminalUpdateFails(new InvalidOperationException("db down"));

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.UpdateWithActorAsync(target.Id, new UpdateTerminalWithActorDto
                {
                    ActorId = Guid.Parse(_h.ActorReturnedByGet.Id),
                    ActorIsActive = false // differs => actorNeedsUpdate
                }));

            ex.Code.ShouldBe("POSAuth:Terminal:UpdateFailed");
            ex.Message.ShouldBe("Terminal update failed");
            ex.InnerException.ShouldBeOfType<InvalidOperationException>();
            ex.InnerException!.Message.ShouldBe("db down");

            var rollback = _h.PublishedEvents.OfType<ActorRollbackRequiredEvent>().ShouldHaveSingleItem();
            rollback.ActorId.ShouldBe(Guid.Parse(_h.ActorReturnedByGet.Id));
            rollback.OriginalName.ShouldBe(_h.ActorReturnedByGet.Name);
            rollback.OriginalCode.ShouldBe(_h.ActorReturnedByGet.Code);
            rollback.OriginalDescription.ShouldBe(_h.ActorReturnedByGet.Description);
            rollback.OriginalIsActive.ShouldBeTrue(); // the PRE-update value, not the requested one

            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldBeEmpty();
        }

        /// <summary>B29 - with no actor update to undo, only the wrapped exception is raised.</summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_TerminalWriteFailsWithNoActorUpdate_PublishesNoRollback()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");
            _h.GivenTerminalUpdateFails(new InvalidOperationException("db down"));

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.UpdateWithActorAsync(target.Id, NoActorChange()));

            ex.Code.ShouldBe("POSAuth:Terminal:UpdateFailed");
            _h.PublishedEvents.OfType<ActorRollbackRequiredEvent>().ShouldBeEmpty();
            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldBeEmpty();
        }

        /// <summary>
        /// B30 - SURPRISE: a failing ACTOR update is reported with the code
        /// POSAuth:Terminal:ActorUpdateFailed but the copy-pasted message "Failed to create terminal".
        /// The terminal itself is never touched and nothing is rolled back.
        /// </summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_ActorUpdateFails_ThrowsActorUpdateFailedWithTheWrongMessageText()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");
            _h.GivenActorUpdateThrowsRpcException();

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.UpdateWithActorAsync(target.Id, new UpdateTerminalWithActorDto
                {
                    ActorId = Guid.Parse(_h.ActorReturnedByGet.Id),
                    ActorIsActive = false
                }));

            ex.Code.ShouldBe("POSAuth:Terminal:ActorUpdateFailed");
            ex.Message.ShouldBe("Failed to create terminal"); // says CREATE on the UPDATE path
            ex.InnerException.ShouldBeOfType<BusinessException>();
            ((BusinessException)ex.InnerException!).Code.ShouldBe("Failed to update actor");

            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.OfType<ActorRollbackRequiredEvent>().ShouldBeEmpty();
            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldBeEmpty();
        }

        // ================================================================ B31 the success event

        /// <summary>B31 - a successful update always emits exactly one TerminalConfigChangedEto.</summary>
        [Fact]
        public async Task Characterization_UpdateWithActor_Success_PublishesExactlyOneTerminalConfigChangedEto()
        {
            var target = _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y");

            await _h.Sut.UpdateWithActorAsync(target.Id, NoActorChange());

            var eto = _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldHaveSingleItem();
            eto.TerminalId.ShouldBe(target.Id);
        }

        // ============================================================ B32 IsSoftPos is write-once

        /// <summary>
        /// B32 - SURPRISE: no update path can ever change IsSoftPos, not even by changing
        /// TerminalTypeId. A row created with the wrong flag (B13) stays wrong forever through the API.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Characterization_UpdateWithActor_CannotChangeIsSoftPos_EvenByChangingTerminalTypeId(bool originalIsSoftPos)
        {
            var target = _h.GivenTerminal(
                externalTerminalId: "TRM-Y",
                serialNumber: "SN-Y",
                isSoftPos: originalIsSoftPos);

            var input = NoActorChange();
            input.TerminalTypeId = Guid.NewGuid();

            await _h.Sut.UpdateWithActorAsync(target.Id, input);

            target.IsSoftPos.ShouldBe(originalIsSoftPos);
        }

        /// <summary>B32 - structurally: UpdateFlexibleAsync has no isSoftPos parameter at all.</summary>
        [Fact]
        public void Characterization_TerminalManager_OnlyCreateFlexibleAsyncCanWriteIsSoftPos()
        {
            var update = typeof(TerminalManager)
                .GetMethod(nameof(TerminalManager.UpdateFlexibleAsync), BindingFlags.Public | BindingFlags.Instance)!;
            var create = typeof(TerminalManager)
                .GetMethod(nameof(TerminalManager.CreateFlexibleAsync), BindingFlags.Public | BindingFlags.Instance)!;

            update.GetParameters().Select(p => p.Name).ShouldNotContain("isSoftPos");
            create.GetParameters().Select(p => p.Name).ShouldContain("isSoftPos");
        }
    }
}
