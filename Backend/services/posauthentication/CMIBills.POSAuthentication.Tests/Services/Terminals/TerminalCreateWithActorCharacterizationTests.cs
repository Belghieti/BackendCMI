// ---------------------------------------------------------------------------------------------
//  CHARACTERIZATION TESTS - S0.3 Terminal CRUD / TerminalsAppService.CreateWithActorAsync
//
//  These tests describe the behaviour that EXISTS TODAY on branch feature/multimerchant-tpe.
//  They are expected to be GREEN. A failure means either a real regression, or a deliberate
//  behaviour change that must be reviewed together with the test - never "fix" the system to make
//  one of these pass.
//
//  Several assertions pin behaviour that is arguably wrong. Those carry a SURPRISE note; they are
//  recorded, not endorsed.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.Shared.Etos.MerchantConfigs;
using CMIBills.Shared.Etos.Notifications;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalCreateWithActorCharacterizationTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly DateTime InstallationDate = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime LastActivity = new(2026, 3, 2, 9, 30, 0, DateTimeKind.Utc);
        private static readonly DateTime LastRebootTime = new(2026, 3, 3, 10, 45, 0, DateTimeKind.Utc);

        // ============================================================ B01 / B02 / B03 happy path

        /// <summary>B01 - every supplied field lands verbatim on the stored row.</summary>
        [Fact]
        public async Task Characterization_CreateWithActor_MapsEverySuppliedFieldOntoTheStoredRow()
        {
            var pdvId = Guid.NewGuid();
            var brandId = Guid.NewGuid();
            var modelId = Guid.NewGuid();
            var osId = Guid.NewGuid();
            var typeId = Guid.NewGuid();
            var capacityId = Guid.NewGuid();
            var statusId = Guid.NewGuid();
            var parentActorId = Guid.NewGuid();

            var input = new CreateTerminalWithActorDto
            {
                ActorName = "Terminal One",
                ActorCode = "TRM-001",
                ActorDescription = "the first terminal",
                ActorIsActive = true,
                ExternalTerminalId = "TRM-001",
                SerialNumber = "SN-001",
                TerminalTypeCode = null,
                PdvId = pdvId,
                TerminalBrandId = brandId,
                TerminalModelId = modelId,
                TerminalOsId = osId,
                TerminalTypeId = typeId,
                TerminalCapacityId = capacityId,
                TerminalStatusId = statusId,
                InstallationDate = InstallationDate,
                LastActivity = LastActivity,
                BatteryLevel = 77,
                SignalStrength = -42,
                Temperature = 31.5,
                Uptime = 123456L,
                LastRebootTime = LastRebootTime,
                ConfigurationHash = "CFG",
                PublicKey = "PK",
                ParentActorId = parentActorId,
                MacAddress = "AA:BB:CC:DD:EE:FF",
                IpAddress = "10.0.0.7",
                BillGroupId = "BG1"
            };

            var dto = await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.ActorId.ShouldBe(Guid.Parse(_h.ActorReturnedByCreate!.Id));
            stored.PdvId.ShouldBe(pdvId);
            stored.TerminalBrandId.ShouldBe(brandId);
            stored.TerminalModelId.ShouldBe(modelId);
            stored.TerminalOsId.ShouldBe(osId);
            stored.TerminalTypeId.ShouldBe(typeId);
            stored.TerminalCapacityId.ShouldBe(capacityId);
            stored.TerminalStatusId.ShouldBe(statusId);
            stored.SerialNumber.ShouldBe("SN-001");
            stored.InstallationDate.ShouldBe(InstallationDate);
            stored.LastActivity.ShouldBe(LastActivity);
            stored.BatteryLevel.ShouldBe(77);
            stored.SignalStrength.ShouldBe(-42);
            stored.Temperature.ShouldBe(31.5);
            stored.Uptime.ShouldBe(123456L);
            stored.LastRebootTime.ShouldBe(LastRebootTime);
            stored.ConfigurationHash.ShouldBe("CFG");
            stored.PublicKey.ShouldBe("PK");
            stored.ParentActorId.ShouldBe(parentActorId);
            stored.MacAddress.ShouldBe("AA:BB:CC:DD:EE:FF");
            stored.IpAddress.ShouldBe("10.0.0.7");
            stored.ExternalTerminalId.ShouldBe("TRM-001");
            stored.BillGroupId.ShouldBe("BG1");
            stored.IsSoftPos.ShouldBeFalse();
            stored.PushModeActive.ShouldBeFalse();
            stored.ExtractiveModeActive.ShouldBeFalse();
            stored.DeclarativeModeActive.ShouldBeFalse();

            // The returned DTO carries the same values. Note BillGroupID (capital D) on the DTO is
            // populated from the entity's BillGroupId only because AutoMapper matches members
            // case-insensitively - this test pins that mapping.
            dto.Id.ShouldBe(stored.Id);
            dto.ActorId.ShouldBe(stored.ActorId);
            dto.PdvId.ShouldBe(pdvId);
            dto.SerialNumber.ShouldBe("SN-001");
            dto.ExternalTerminalId.ShouldBe("TRM-001");
            dto.BillGroupID.ShouldBe("BG1");
            dto.BatteryLevel.ShouldBe(77);
            dto.Temperature.ShouldBe(31.5);
            dto.Uptime.ShouldBe(123456L);
            dto.MacAddress.ShouldBe("AA:BB:CC:DD:EE:FF");
            dto.IpAddress.ShouldBe("10.0.0.7");
        }

        /// <summary>
        /// B02 - SURPRISE: the terminal's PRIMARY KEY is the Actor's id. CreateFlexibleAsync passes
        /// actorId as BOTH the id and the actorId argument; GuidGenerator is never used on this
        /// path. Consequence: one Actor can back at most one Terminal.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_UsesTheActorIdAsTheTerminalPrimaryKey()
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            var actorId = Guid.Parse(_h.ActorReturnedByCreate!.Id);
            var stored = _h.Inserted.ShouldHaveSingleItem();

            stored.Id.ShouldBe(actorId);
            stored.ActorId.ShouldBe(actorId);
            stored.Id.ShouldBe(stored.ActorId);
        }

        /// <summary>
        /// B03 - STEP 1 sends the actor type as the literal CODE string "TERMINAL", not a numeric id
        /// and not a Guid. MerchantConfiguration resolves the code server-side.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_SendsActorTypeAsTheLiteralCodeTERMINAL()
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            _h.CapturedActorCreate.ShouldNotBeNull();
            _h.CapturedActorCreate!.ActorTypeId.ShouldBe("TERMINAL");
            _h.CapturedActorCreate.ActorTypeId.ShouldBe(TerminalConsts.ActorTypeTerminal);
            _h.CapturedActorCreate.Name.ShouldBe("Terminal One");
            _h.CapturedActorCreate.Code.ShouldBe("TRM-001");
            _h.CapturedActorCreate.Description.ShouldBe("the first terminal");
            _h.CapturedActorCreate.IsActive.ShouldBeTrue();
        }

        /// <summary>B04 - omitted optional fields are coerced to fixed defaults, never left null.</summary>
        [Fact]
        public async Task Characterization_CreateWithActor_CoercesOmittedOptionalFieldsToFixedDefaults()
        {
            var before = DateTime.UtcNow.AddSeconds(-1);

            await _h.Sut.CreateWithActorAsync(new CreateTerminalWithActorDto
            {
                ActorName = "Bare",
                ActorCode = "BARE",
                ActorIsActive = true,
                ExternalTerminalId = "TRM-BARE",
                SerialNumber = "SN-BARE"
            });

            var after = DateTime.UtcNow.AddSeconds(1);
            var stored = _h.Inserted.ShouldHaveSingleItem();

            stored.PdvId.ShouldBe(Guid.Empty);
            stored.TerminalBrandId.ShouldBe(Guid.Empty);
            stored.TerminalModelId.ShouldBe(Guid.Empty);
            stored.TerminalOsId.ShouldBe(Guid.Empty);
            stored.TerminalTypeId.ShouldBe(Guid.Empty);
            stored.TerminalCapacityId.ShouldBe(Guid.Empty);
            stored.TerminalStatusId.ShouldBe(Guid.Empty);
            stored.ParentActorId.ShouldBe(Guid.Empty);

            stored.InstallationDate.ShouldBeInRange(before, after);
            stored.LastActivity.ShouldBeInRange(before, after);
            stored.LastRebootTime.ShouldBeInRange(before, after);

            stored.BatteryLevel.ShouldBe(0);
            stored.SignalStrength.ShouldBe(0);
            stored.Temperature.ShouldBe(0.0);
            stored.Uptime.ShouldBe(0L);
            stored.ConfigurationHash.ShouldBe(string.Empty);
            stored.PublicKey.ShouldBe(string.Empty);

            // BillGroupId defaults to the EMPTY STRING, not null...
            stored.BillGroupId.ShouldBe(string.Empty);

            // ...while MacAddress and IpAddress pass through un-defaulted and stay null.
            stored.MacAddress.ShouldBeNull();
            stored.IpAddress.ShouldBeNull();
        }

        // ============================================================================ B05 imprint

        /// <summary>
        /// B05 - a non-SoftPOS create OVERWRITES any caller-supplied Imprint with the server-generated
        /// hardware imprint. The caller's value never reaches the database.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_OverwritesCallerSuppliedImprintWithTheHardwareImprint()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(imprint: "CALLER-SUPPLIED");

            await _h.Sut.CreateWithActorAsync(input);

            var expected = _h.ExpectedImprint("SN-001", "AA:BB:CC:DD:EE:FF");
            expected.ShouldNotBe("CALLER-SUPPLIED");

            _h.Inserted.ShouldHaveSingleItem().Imprint.ShouldBe(expected);
            input.Imprint.ShouldBe(expected); // the DTO itself is mutated in place before persistence

            _h.Cryptography.Received(1).GenerateHardwareImprint("SN-001", "AA:BB:CC:DD:EE:FF");
        }

        /// <summary>
        /// B05 - the imprint is Base64(SHA256("version|serial|mac|salt")). A null/whitespace MAC
        /// contributes an EMPTY segment, it is not omitted.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_NullMacAddress_StillContributesAnEmptyImprintSegment()
        {
            await _h.Sut.CreateWithActorAsync(
                TerminalCrudCharacterizationHarness.CreateRequest(macAddress: null));

            var expected = HardwareImprintReference.Compute(
                TerminalCrudCharacterizationHarness.ImprintVersion,
                "SN-001",
                macAddress: null,
                TerminalCrudCharacterizationHarness.ImprintSalt);

            _h.Inserted.ShouldHaveSingleItem().Imprint.ShouldBe(expected);
        }

        // =========================================================== B06 / B08 argument validation

        /// <summary>
        /// B06 - blank ExternalTerminalId is rejected before ANY I/O, by ABP's Check helper. It is an
        /// ArgumentException (HTTP 500), NOT a coded BusinessException.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Characterization_CreateWithActor_BlankExternalTerminalId_ThrowsArgumentExceptionBeforeAnyIo(string? externalTerminalId)
        {
            var ex = await Should.ThrowAsync<ArgumentException>(
                _h.Sut.CreateWithActorAsync(
                    TerminalCrudCharacterizationHarness.CreateRequest(externalTerminalId: externalTerminalId)));

            ex.ParamName.ShouldBe("ExternalTerminalId");
            ex.Message.ShouldStartWith("ExternalTerminalId can not be null, empty or white space!");
            ex.ShouldNotBeOfType<BusinessException>();

            await _h.Repository.DidNotReceive().FindAsync(
                Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
            _h.CapturedActorCreate.ShouldBeNull();
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>B08 - a non-SoftPOS terminal must carry a SerialNumber.</summary>
        [Theory]
        [InlineData(null, null)]
        [InlineData("", null)]
        [InlineData("   ", null)]
        [InlineData(null, "TPE")]
        public async Task Characterization_CreateWithActor_NonSoftPos_BlankSerialNumber_ThrowsArgumentException(
            string? serialNumber,
            string? terminalTypeCode)
        {
            var ex = await Should.ThrowAsync<ArgumentException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                    serialNumber: serialNumber, terminalTypeCode: terminalTypeCode)));

            ex.ParamName.ShouldBe("SerialNumber");
            ex.Message.ShouldStartWith("SerialNumber can not be null, empty or white space!");
            _h.CapturedActorCreate.ShouldBeNull();
            _h.Inserted.ShouldBeEmpty();
        }

        // ================================================================= B07 / B09 uniqueness

        /// <summary>
        /// B07 - a duplicate ExternalTerminalId is no longer refused for being duplicate. A terminal
        /// code identifies a MERCHANT, and one merchant runs N devices under it, so what is refused is
        /// a code that crosses merchants. Here the existing row names a different PDV (the harness
        /// gives each row its own), so the create is rejected at STEP 0, BEFORE the Actor is created -
        /// no orphan actor and no compensating event, exactly as the old duplicate guard behaved.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_SameCodeDifferentMerchant_ThrowsSharedCodeBelongsToAnotherMerchant_BeforeCreatingTheActor()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-OTHER");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            ex.Code.ShouldBe(TerminalHostingErrorCodes.SharedCodeBelongsToAnotherMerchant);
            ex.Message.ShouldContain("TRM-001");
            ex.Message.ShouldContain("another point of service");

            _h.CapturedActorCreate.ShouldBeNull();
            _h.Inserted.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        /// <summary>
        /// The feature this story exists for: a SECOND device on the SAME merchant under the SAME
        /// terminal code is created, not refused. The old global uniqueness guard made this
        /// unreachable through the only back-office create route, so this is the assertion that proves
        /// the change did what it set out to do.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_SecondDeviceOnSameCodeAndSameMerchant_IsCreated()
        {
            var sharedPdv = Guid.NewGuid();
            _h.GivenSoftPosCapablePdv(sharedPdv, Guid.NewGuid());
            _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "ANDROID-1",
                isSoftPos: true, pdvId: sharedPdv);

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-001", serialNumber: "ANDROID-2", terminalTypeCode: "SoftPOS");
            input.PdvId = sharedPdv;

            await Should.NotThrowAsync(_h.Sut.CreateWithActorAsync(input));

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.ExternalTerminalId.ShouldBe("TRM-001");
            stored.SerialNumber.ShouldBe("ANDROID-2");
            stored.PdvId.ShouldBe(sharedPdv);

            // Two live rows, one code, two devices - each keeping its own identity.
            _h.Rows.Count(r => r.ExternalTerminalId == "TRM-001" && !r.IsDeleted).ShouldBe(2);
            _h.Rows.Where(r => r.ExternalTerminalId == "TRM-001")
                   .Select(r => r.SerialNumber).Distinct().Count().ShouldBe(2);
        }

        /// <summary>
        /// A row that names NO merchant may not share a code either - there is nothing for it to agree
        /// with. This is the case a naive predicate would silently admit, because in SQL
        /// `PdvId &lt;&gt; NULL` is never true.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_SameCodeButRequestNamesNoMerchant_IsRefused()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-OTHER",
                pdvId: Guid.NewGuid());

            // CreateRequest carries no PdvId - the long-standing "back office sent no PDV" shape.
            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            ex.Code.ShouldBe(TerminalHostingErrorCodes.SharedCodeBelongsToAnotherMerchant);
            _h.Inserted.ShouldBeEmpty();
        }

        // ===================================== SOFTPOS NEEDS A CAPABLE POINT OF SERVICE ===========

        /// <summary>
        /// A SoftPOS terminal may only be created on a PDV that accepts SoftPOS, and what says it
        /// accepts SoftPOS is that it HAS a SoftPOS merchant code. No code, no SoftPOS terminal.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_SoftPosOnAPdvWithNoSoftPosMerchantCode_IsRefused()
        {
            var pdv = Guid.NewGuid();
            _h.GivenPdv(pdv, Guid.NewGuid());          // a PDV, but no SoftPOS merchant code

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                serialNumber: "ANDROID-7", terminalTypeCode: "SoftPOS");
            input.PdvId = pdv;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe(TerminalHostingErrorCodes.PdvDoesNotAcceptSoftPos);
            _h.CapturedActorCreate.ShouldBeNull();
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>The same PDV with a code accepts the very same request.</summary>
        [Fact]
        public async Task CreateWithActor_SoftPosOnAPdvWithASoftPosMerchantCode_IsCreated()
        {
            var pdv = Guid.NewGuid();
            _h.GivenSoftPosCapablePdv(pdv, Guid.NewGuid());

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                serialNumber: "ANDROID-7", terminalTypeCode: "SoftPOS");
            input.PdvId = pdv;

            await Should.NotThrowAsync(_h.Sut.CreateWithActorAsync(input));

            _h.Inserted.ShouldHaveSingleItem().IsSoftPos.ShouldBeTrue();
        }

        /// <summary>
        /// A HARDWARE terminal on the same code-less PDV is unaffected. The rule is about SoftPOS, and
        /// a capability check that quietly gated the whole estate would be a different change.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_HardwareTerminalOnAPdvWithNoSoftPosMerchantCode_IsUnaffected()
        {
            var pdv = Guid.NewGuid();
            _h.GivenPdv(pdv, Guid.NewGuid());

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                serialNumber: "SN-HW-7", terminalTypeCode: "TPE");
            input.PdvId = pdv;

            await Should.NotThrowAsync(_h.Sut.CreateWithActorAsync(input));

            _h.Inserted.ShouldHaveSingleItem().IsSoftPos.ShouldBeFalse();
        }

        // ==================================== MULTI-MERCHANT IS EXCLUDED FROM CODE SHARING =========
        //
        // Sharing exists for N SoftPOS phones of one merchant, which are STANDALONE rows. Host and
        // Hosted are the other axis - one BOX carrying N MERCHANTS - and both resolve a terminal BY
        // CODE expecting exactly one row (ValidateDeclaredMerchantAsync, ResolveEnrollingHostAsync).
        // These three tests are what stop a later edit from widening sharing onto that axis.

        /// <summary>
        /// A HOSTED row still requires a globally unique code, and still answers with the SAME error
        /// code clients have always handled. Nothing about the multi-merchant axis moved.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_HostedRowWithADuplicateCode_StillThrowsDuplicateExternalId()
        {
            var host = _h.GivenHost(externalTerminalId: "DEV-SN-HOST-A", serialNumber: "SN-HOST-A");
            _h.GivenTerminal(externalTerminalId: "TRM-SHARED", serialNumber: "SN-EXISTING",
                pdvId: Guid.NewGuid());

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-SHARED", serialNumber: null);
            input.PdvId = Guid.NewGuid();
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateExternalId");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// Even on the SAME merchant - the shape a Standalone would be allowed to share - a HOSTED row
        /// is refused. The rule is about the role, not about the merchant.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_HostedRowSharingACodeOnTheSameMerchant_IsStillRefused()
        {
            var sharedPdv = Guid.NewGuid();
            var host = _h.GivenHost(externalTerminalId: "DEV-SN-HOST-B", serialNumber: "SN-HOST-B");
            _h.GivenTerminal(externalTerminalId: "TRM-SHARED", serialNumber: "ANDROID-1",
                isSoftPos: true, pdvId: sharedPdv);

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-SHARED", serialNumber: null);
            input.PdvId = sharedPdv;
            input.ParentTerminalId = host.Id;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateExternalId");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// The other direction: a STANDALONE device may not squat a code a HOSTED row already holds,
        /// even on the same merchant. If it could, ValidateDeclaredMerchantAsync would resolve that
        /// code to an arbitrary one of the two and a host declaring its own merchant could be refused
        /// with HOSTED_TERMINAL_ON_ANOTHER_HOST.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_StandaloneSharingAHostedRowsCode_IsRefused()
        {
            var sharedPdv = Guid.NewGuid();
            var host = _h.GivenHost(externalTerminalId: "DEV-SN-HOST-C", serialNumber: "SN-HOST-C");
            var hosted = _h.GivenTerminal(externalTerminalId: "TRM-HOSTED", serialNumber: "",
                pdvId: sharedPdv);
            hosted.ParentTerminalId = host.Id;

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-HOSTED", serialNumber: "ANDROID-9",
                terminalTypeCode: "SoftPOS");
            input.PdvId = sharedPdv;

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.CreateWithActorAsync(input));

            ex.Code.ShouldBe(TerminalHostingErrorCodes.SharedCodeBelongsToAnotherMerchant);
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// B09 - a duplicate SerialNumber is rejected for a non-SoftPOS terminal, and the guard runs
        /// BEFORE the imprint is generated.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_DuplicateSerialNumber_ThrowsDuplicateSerialNumber_BeforeGeneratingTheImprint()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-OTHER", serialNumber: "SN-001");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateSerialNumber");
            ex.Message.ShouldBe("A terminal with SerialNumber 'SN-001' already exists");

            _h.Cryptography.DidNotReceive().GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>());
            _h.CapturedActorCreate.ShouldBeNull();
            _h.Inserted.ShouldBeEmpty();
        }

        // ============================================================ B10 / B11 / B12 / B13 SoftPOS

        /// <summary>
        /// B10 - a SoftPOS created without a device code stores SerialNumber = "" (empty string, not
        /// null), Imprint = "" and IsSoftPos = true, and never computes a hardware imprint.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_SoftPosWithoutDeviceCode_StoresEmptySerialAndEmptyImprint()
        {
            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                serialNumber: null, terminalTypeCode: "SoftPOS", imprint: "ANYTHING");

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.SerialNumber.ShouldBe(string.Empty);
            stored.SerialNumber.ShouldNotBeNull();
            stored.Imprint.ShouldBe(string.Empty);
            stored.IsSoftPos.ShouldBeTrue();

            _h.Cryptography.DidNotReceive().GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>());

            // No SerialNumber uniqueness query is issued at all for the empty case, and FindAsync is
            // no longer used anywhere on this path: the ExternalTerminalId guard that used to call it
            // has been replaced by the shared-code merchant guard, which reads with
            // FirstOrDefaultAsync because FindAsync is SingleOrDefault and several rows on one code
            // is now the intended state rather than a fault.
            await _h.Repository.DidNotReceive().FindAsync(
                Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }

        /// <summary>B11 - a SoftPOS created WITH a device code still enforces serial uniqueness.</summary>
        [Fact]
        public async Task Characterization_CreateWithActor_SoftPosWithDuplicateDeviceCode_ThrowsDuplicateSerialNumber()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-OTHER", serialNumber: "ANDROID-1", isSoftPos: true);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                    serialNumber: "ANDROID-1", terminalTypeCode: "SoftPOS")));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateSerialNumber");
            ex.Message.ShouldBe("A terminal with SerialNumber 'ANDROID-1' already exists");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>B11 - a SoftPOS WITH a unique device code keeps the code but is still forced to an EMPTY imprint.</summary>
        [Fact]
        public async Task Characterization_CreateWithActor_SoftPosWithUniqueDeviceCode_KeepsSerialButForcesEmptyImprint()
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                serialNumber: "ANDROID-1", terminalTypeCode: "SoftPOS"));

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.SerialNumber.ShouldBe("ANDROID-1");
            stored.Imprint.ShouldBe(string.Empty);
            stored.IsSoftPos.ShouldBeTrue();
            _h.Cryptography.DidNotReceive().GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>());
        }

        /// <summary>B12 - SoftPOS detection is an ordinal case-INSENSITIVE match on the literal "SoftPOS".</summary>
        [Theory]
        [InlineData("SoftPOS", true)]
        [InlineData("softpos", true)]
        [InlineData("SOFTPOS", true)]
        [InlineData("SoftPos", true)]
        [InlineData("sOfTpOs", true)]
        [InlineData("Soft POS", false)]
        [InlineData("SOFT-POS", false)]
        [InlineData("softpos ", false)]
        [InlineData(" SoftPOS", false)]
        [InlineData("TPE", false)]
        [InlineData(null, false)]
        public async Task Characterization_CreateWithActor_SoftPosDetection_IsOrdinalIgnoreCaseOnTheExactLiteral(
            string? terminalTypeCode,
            bool expectedIsSoftPos)
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                serialNumber: "SN-CASING", terminalTypeCode: terminalTypeCode));

            _h.Inserted.ShouldHaveSingleItem().IsSoftPos.ShouldBe(expectedIsSoftPos);
        }

        /// <summary>
        /// B13 - SURPRISE and the core drift mechanism: IsSoftPos is derived ONLY from the request
        /// field TerminalTypeCode, never from TerminalTypeId. The back office never sends
        /// TerminalTypeCode, so a terminal whose TerminalTypeId IS the SoftPOS type is still stored
        /// with IsSoftPos = false, and the two fields disagree with nothing to reconcile them.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_IsSoftPosIgnoresTerminalTypeId_ProducingTheDriftedRow()
        {
            var softPosTypeId = Guid.NewGuid(); // stands for the seeded "SoftPOS" TerminalType row

            var input = TerminalCrudCharacterizationHarness.CreateRequest(serialNumber: "SN-DRIFT");
            input.TerminalTypeId = softPosTypeId;
            input.TerminalTypeCode = null; // exactly what the back-office CreateModal sends

            await _h.Sut.CreateWithActorAsync(input);

            var stored = _h.Inserted.ShouldHaveSingleItem();
            stored.TerminalTypeId.ShouldBe(softPosTypeId);
            stored.IsSoftPos.ShouldBeFalse();
        }

        // ============================================================ B14 / B15 guard weaknesses

        /// <summary>
        /// B14 - SURPRISE: the uniqueness guards go through the ABP repository, which applies the
        /// ISoftDelete filter, so a soft-deleted row is invisible. There is no unique index behind
        /// them, so the table ends up holding two rows with the same ExternalTerminalId.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_AfterSoftDelete_TheSameExternalIdAndSerialCanBeRecreated()
        {
            var original = _h.GivenTerminal(externalTerminalId: "TRM-001", serialNumber: "SN-001");

            await _h.Sut.DeleteWithActorAsync(original.Id);
            original.IsDeleted.ShouldBeTrue();

            await Should.NotThrowAsync(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            _h.Rows.Count(r => r.ExternalTerminalId == "TRM-001").ShouldBe(2);
            _h.Rows.Count(r => r.ExternalTerminalId == "TRM-001" && !r.IsDeleted).ShouldBe(1);
        }

        /// <summary>
        /// B15 - FIXED. This used to be the "SURPRISE" case: with duplicates already in the table the
        /// CREATE guard called IRepository.FindAsync(predicate), which is SingleOrDefaultAsync, and so
        /// blew up with InvalidOperationException instead of raising the intended BusinessException.
        /// A fleet that had acquired a duplicate could therefore not be repaired through the API,
        /// because the guard meant to REPORT the duplicate was itself the thing that threw.
        ///
        /// <para>
        /// The guard now uses AnyAsync, as the UPDATE path always did. Under a shared terminal code
        /// the serial is the device identity, so getting a business code out of here rather than a 500
        /// is what keeps the fleet repairable.
        /// </para>
        /// </summary>
        [Fact]
        public async Task CreateWithActor_PreExistingDuplicateSerial_ThrowsDuplicateSerialNumber_NotInvalidOperation()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-A", serialNumber: "SN-DUP");
            _h.GivenTerminal(externalTerminalId: "TRM-B", serialNumber: "SN-DUP");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                    externalTerminalId: "TRM-NEW", serialNumber: "SN-DUP")));

            ex.Code.ShouldBe("POSAuth:Terminal:DuplicateSerialNumber");
            ex.Message.ShouldBe("A terminal with SerialNumber 'SN-DUP' already exists");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// B15 - the ExternalTerminalId half of the same weakness is gone by construction: several
        /// rows on one code is the intended state now, so there is no single-row guard left to throw.
        /// What still refuses is the merchant check, and it refuses with its business code rather than
        /// an InvalidOperationException however many rows already share the code.
        /// </summary>
        [Fact]
        public async Task CreateWithActor_PreExistingDuplicateCodeOnAnotherMerchant_ThrowsBusinessNotInvalidOperation()
        {
            _h.GivenTerminal(externalTerminalId: "TRM-DUP", serialNumber: "SN-A");
            _h.GivenTerminal(externalTerminalId: "TRM-DUP", serialNumber: "SN-B");

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                    externalTerminalId: "TRM-DUP", serialNumber: "SN-NEW")));

            ex.ShouldBeOfType<BusinessException>();
            ex.Code.ShouldBe(TerminalHostingErrorCodes.SharedCodeBelongsToAnotherMerchant);
            _h.Inserted.ShouldBeEmpty();
        }

        // ==================================================== B16 / B17 actor-creation failures

        /// <summary>B16 - actor creation returning nothing yields POSAuth:Terminal:ActorCreationFailed.</summary>
        [Fact]
        public async Task Characterization_CreateWithActor_ActorCreationReturnsNull_ThrowsActorCreationFailed()
        {
            _h.ActorReturnedByCreate = null;

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            ex.Code.ShouldBe("POSAuth:Terminal:ActorCreationFailed");
            ex.Message.ShouldBe("Failed to create actor for terminal");
            _h.Inserted.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
            _h.CapturedNotificationSettings.ShouldBeNull();
        }

        /// <summary>B16 - an actor id that is not a parsable Guid is treated as the same failure.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-guid")]
        public async Task Characterization_CreateWithActor_UnparsableActorId_ThrowsActorCreationFailed(string? actorId)
        {
            _h.ActorReturnedByCreate = TerminalCrudCharacterizationHarness.NewActor(
                Guid.NewGuid(), "n", "c", "d", isActive: true);
            _h.ActorReturnedByCreate.Id = actorId!;

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            ex.Code.ShouldBe("POSAuth:Terminal:ActorCreationFailed");
            _h.Inserted.ShouldBeEmpty();
        }

        /// <summary>
        /// B17 - SURPRISE: BusinessException's FIRST positional argument is `code`, not `message`.
        /// MerchantConfigService throws `new BusinessException("Failed to create actor")`, so the
        /// human sentence lands in the CODE slot and the message is the .NET default. It is NOT
        /// re-wrapped into POSAuth:Terminal:ActorCreationFailed.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_GrpcFailure_SurfacesWithTheSentenceInTheCodeSlot()
        {
            _h.GivenActorCreationThrowsRpcException();

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest()));

            ex.Code.ShouldBe("Failed to create actor");
            ex.Code.ShouldNotBe("POSAuth:Terminal:ActorCreationFailed");
            ex.Message.ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");
            _h.Inserted.ShouldBeEmpty();
        }

        // ======================================================== B18 terminal-creation failure

        /// <summary>
        /// B18 - a failure inside STEP 2 wraps as POSAuth:Terminal:CreationFailed AND compensates by
        /// publishing ActorCleanupRequiredEvent for the now-orphaned actor. The orphan is cleaned up
        /// ASYNCHRONOUSLY through the event, never inline.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_TerminalInsertFails_WrapsAsCreationFailedAndRequestsActorCleanup()
        {
            var tooLongSerial = new string('X', TerminalConsts.SerialNumberMaxLength + 1);

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest(
                    serialNumber: tooLongSerial)));

            ex.Code.ShouldBe("POSAuth:Terminal:CreationFailed");
            ex.Message.ShouldBe("Failed to create terminal");
            ex.InnerException.ShouldBeOfType<ArgumentException>();

            var cleanup = _h.PublishedEvents.OfType<ActorCleanupRequiredEvent>().ShouldHaveSingleItem();
            cleanup.ActorId.ShouldBe(Guid.Parse(_h.ActorReturnedByCreate!.Id));
            cleanup.Reason.ShouldStartWith("Terminal creation failed:");
            cleanup.Reason.ShouldContain(ex.InnerException!.Message);

            _h.LiveRows.ShouldBeEmpty();
        }

        // ======================================================= B19 / B20 notification settings

        /// <summary>
        /// B19 - STEP 3 provisions notification settings at {NtfyBaseUrl}/{actorId}, with the base
        /// URL's trailing slash trimmed so exactly one slash separates them.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_ProvisionsNotificationSettingsAtNtfyBaseUrlSlashActorId()
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            var actorId = Guid.Parse(_h.ActorReturnedByCreate!.Id);

            _h.CapturedNotificationSettings.ShouldNotBeNull();
            _h.CapturedNotificationSettings!.UserId.ShouldBe(actorId.ToString());
            _h.CapturedNotificationSettings.NtfyUri.ShouldBe("https://ntfy.example.com/" + actorId);
            _h.CapturedNotificationSettings.NtfyUri.ShouldNotContain("//" + actorId);
            _h.CapturedNotificationSettings.IsActive.ShouldBeTrue();
        }

        /// <summary>
        /// B19 - a failure provisioning notification settings NEVER fails the create: it is swallowed
        /// and a retry event is queued instead.
        /// </summary>
        [Fact]
        public async Task Characterization_CreateWithActor_NotificationProvisioningFailure_IsSwallowedAndRetryQueued()
        {
            _h.GivenNotificationProvisioningThrowsRpcException();

            var dto = await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            var actorId = Guid.Parse(_h.ActorReturnedByCreate!.Id);
            dto.Id.ShouldBe(actorId);
            _h.Inserted.ShouldHaveSingleItem();

            var retry = _h.PublishedEvents.OfType<NotificationCreationRetryEvent>().ShouldHaveSingleItem();
            retry.ActorId.ShouldBe(actorId);
            retry.NtfyUri.ShouldBe("https://ntfy.example.com/" + actorId);
            retry.RetryCount.ShouldBe(0);
        }

        /// <summary>B20 - missing Ntfy configuration silently skips notification provisioning.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Characterization_CreateWithActor_MissingNtfyConfiguration_SkipsProvisioningAndStillSucceeds(string? ntfyBaseUrl)
        {
            var harness = new TerminalCrudCharacterizationHarness(ntfyBaseUrl);

            var dto = await harness.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            dto.ExternalTerminalId.ShouldBe("TRM-001");
            harness.Inserted.ShouldHaveSingleItem();
            harness.CapturedNotificationSettings.ShouldBeNull();
            harness.PublishedEvents.OfType<NotificationCreationRetryEvent>().ShouldBeEmpty();
        }

        /// <summary>B31 (create half) - CreateWithActorAsync does NOT publish TerminalConfigChangedEto.</summary>
        [Fact]
        public async Task Characterization_CreateWithActor_DoesNotPublishTerminalConfigChanged()
        {
            await _h.Sut.CreateWithActorAsync(TerminalCrudCharacterizationHarness.CreateRequest());

            _h.PublishedEvents.OfType<POSAuthentication.Events.Etos.TerminalConfigChangedEto>().ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        // ================================================================== B21 the DTO surface

        /// <summary>
        /// B21 (re-baselined 2026-09-17) - TerminalDto now EXPOSES IsSoftPos (it drives the SoftPOS login
        /// path and the session clientType and was a READ-GAP - see the DTO-coverage audit). The three
        /// mode flags stay OFF the DTO: they are redundant with ActorPaymentMode, which is the source of
        /// truth for mode enablement. TenantId stays off. SoftPOS assertions that need the persisted state
        /// (imprint, keys) still read the entity; IsSoftPos may now be read from the DTO.
        /// </summary>
        [Fact]
        public void Characterization_TerminalDto_ExposesIsSoftPos_ButNotTheModeFlagsNorTenantId()
        {
            var names = typeof(TerminalDto).GetProperties().Select(p => p.Name).ToList();

            // Now exposed - the read-gap fix.
            names.ShouldContain(nameof(Terminal.IsSoftPos));

            // Still hidden - redundant with ActorPaymentMode (mode flags) / framework (TenantId).
            names.ShouldNotContain(nameof(Terminal.PushModeActive));
            names.ShouldNotContain(nameof(Terminal.ExtractiveModeActive));
            names.ShouldNotContain(nameof(Terminal.DeclarativeModeActive));
            names.ShouldNotContain("TenantId");

            // ...and it DOES expose these, with BillGroupID spelled with a capital D.
            names.ShouldContain("BillGroupID");
            names.ShouldNotContain("BillGroupId");
            foreach (var expected in new[]
                     {
                         "Id", "ActorId", "PdvId", "TerminalBrandId", "TerminalModelId", "TerminalOsId",
                         "TerminalTypeId", "TerminalCapacityId", "TerminalStatusId", "SerialNumber",
                         "MacAddress", "IpAddress", "InstallationDate", "LastActivity", "BatteryLevel",
                         "SignalStrength", "Temperature", "Uptime", "LastRebootTime", "ConfigurationHash",
                         "Imprint", "PublicKey", "ParentActorId", "ExternalTerminalId"
                     })
            {
                names.ShouldContain(expected);
            }
        }
    }

    /// <summary>
    /// An independent re-implementation of the imprint formula, used to prove the stored value is
    /// really Base64(SHA256("version|serial|mac|salt")) rather than just "whatever the service returned".
    /// </summary>
    internal static class HardwareImprintReference
    {
        public static string Compute(string version, string serialNumber, string? macAddress, string salt)
        {
            var macPart = string.IsNullOrWhiteSpace(macAddress) ? string.Empty : macAddress!;
            var composite = string.Join("|", version, serialNumber.Trim(), macPart.Trim(), salt.Trim());
            var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(composite));
            return Convert.ToBase64String(hash);
        }
    }
}
