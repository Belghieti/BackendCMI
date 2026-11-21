// =====================================================================================================
// CHARACTERIZATION TESTS — S0.2, terminal enrolment via TerminalsAppService.VerifyTerminalAsync
// (the anonymous POST /api/posauthentication/terminals/verify-reference endpoint).
//
// These tests describe the behaviour the production code has TODAY. They are expected to be GREEN.
// Several of them deliberately pin behaviour that is KNOWN TO BE UNDESIRABLE — VR-03,
// Characterization_VerifyReference_NeverPersistsTheSubmittedImprint, still does. They are recorded so
// that the hardening workstream changes them ON PURPOSE and visibly, not by accident.
//
// VR-02 IS NOW CLOSED (D1). It recorded that re-enrolment silently replaced an enrolled terminal's
// public key on this ANONYMOUS route - a complete device-impersonation primitive for anyone holding a
// serial and a MAC. Enrolment now BINDS on first use, no-ops on the same key and refuses a different
// one; changing hardware is an authenticated, permission-gated, actor-scoped endpoint instead. The
// two tests under the VR-02 banner below were rewritten to record that, and the full acceptance
// criteria live in EnrolmentPublicKeyBindingTests / TerminalRekeyTests.
//
// A FAILURE HERE MEANS ONE OF TWO THINGS:
//   (a) a real regression was introduced in the enrolment path, or
//   (b) somebody deliberately changed the behaviour — in which case the change AND this file must be
//       reviewed together.
// Never "fix" a red test here by loosening the assertion.
//
// Covers spec items VR-01..VR-12.
//
// HARNESS NOTE: TerminalsAppService.VerifyTerminalAsync looks the terminal up with
// FirstOrDefaultAsync(predicate), an EXTENSION method on IRepository (RepositoryAsyncExtensions) that
// cannot be stubbed directly. It resolves to
//     repository.AsyncExecuter.FirstOrDefaultAsync((await repository.GetQueryableAsync()).Where(pred))
// so the test controls GetQueryableAsync() plus AsyncExecuter instead.
//
// HARNESS NOTE 2: MerchantConfigService is a CONCRETE ApplicationService with non-virtual methods, so
// it cannot be substituted. A REAL MerchantConfigService is built over a substituted generated gRPC
// client (which does have a protected parameterless ctor and virtual *Async methods).
// =====================================================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using CMIBills.POSAuthentication.Services.Dtos.MerchantConfig;
using CMIBills.POSAuthentication.Terminals;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class VerifyReferenceEnrolmentCharacterizationTests
    {
        private const string TestSalt = "unit-test-salt";
        private const string TerminalCode = "TPE-001";
        private const string PdvCode = "PDV-1";
        private const string Serial = "SN-001";
        private const string Mac = "AA:BB:CC:DD:EE:FF";
        private const string StoredImprintColumnValue = "stored-imprint";

        /// <summary>
        /// The PublicKey column of a terminal the back office has provisioned but that has never
        /// enrolled. Since D1 this is the ONLY state in which enrolment writes a key, so it is the
        /// starting point of every test here that is about the write rather than about a refusal.
        /// </summary>
        private const string UnenrolledKey = "";

        private readonly ITerminalRepository _terminals = Substitute.For<ITerminalRepository>();
        private readonly IObjectMapper _objectMapper = Substitute.For<IObjectMapper>();
        private readonly ICryptographyService _crypto = new CryptographyService(
            Substitute.For<ILogger<CryptographyService>>(),
            Options.Create(new HardwareImprintOptions { Version = "v1.0", Salt = TestSalt }));

        // -----------------------------------------------------------------------------------------------
        // Harness
        // -----------------------------------------------------------------------------------------------

        private static Terminal MakeTerminal(
            Guid pdvId,
            string externalTerminalId = TerminalCode,
            string serialNumber = Serial,
            string? macAddress = Mac,
            string publicKey = UnenrolledKey)
            => new Terminal(
                id: Guid.NewGuid(), actorId: Guid.NewGuid(), pdvId: pdvId,
                terminalBrandId: Guid.NewGuid(), terminalModelId: Guid.NewGuid(), terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(), terminalCapacityId: Guid.NewGuid(), terminalStatusId: Guid.NewGuid(),
                serialNumber: serialNumber, installationDate: DateTime.UtcNow, lastActivity: DateTime.UtcNow,
                batteryLevel: 100, signalStrength: 100, temperature: 25.0, uptime: 0,
                lastRebootTime: DateTime.UtcNow, configurationHash: "hash", imprint: StoredImprintColumnValue,
                publicKey: publicKey, parentActorId: Guid.NewGuid(), externalTerminalId: externalTerminalId,
                macAddress: macAddress);

        private void SetupLookup(Terminal? terminal)
        {
            var rows = terminal == null ? new List<Terminal>() : new List<Terminal> { terminal };
            _terminals.GetQueryableAsync().Returns(rows.AsQueryable());
            _terminals.AsyncExecuter.Returns(new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
            _terminals.UpdateAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                      .Returns(ci => Task.FromResult(ci.Arg<Terminal>()));
        }

        /// <summary>A REAL MerchantConfigService whose gRPC client answers GetPdvByCode with <paramref name="pdv"/>.</summary>
        private static MerchantConfigService MerchantConfigReturning(PdvCompleteInfo? pdv)
        {
            var client = Substitute.For<MerchantConfigPublic.MerchantConfigPublicClient>();
            client.GetPdvByCodeAsync(Arg.Any<GetPdvByCodeRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                  .Returns(new AsyncUnaryCall<GetPdvByCodeResponse>(
                      Task.FromResult(new GetPdvByCodeResponse()), Task.FromResult(new Metadata()),
                      () => Status.DefaultSuccess, () => new Metadata(), () => { }));

            var mapper = Substitute.For<IObjectMapper>();
            mapper.Map<GetPdvByCodeResponse, PdvCompleteInfo>(Arg.Any<GetPdvByCodeResponse>()).Returns(pdv!);

            return new MerchantConfigService(client, Substitute.For<ILogger<MerchantConfigService>>(), mapper);
        }

        private static MerchantConfigService MerchantConfigThatThrows(Exception toThrow)
        {
            var client = Substitute.For<MerchantConfigPublic.MerchantConfigPublicClient>();
            client.GetPdvByCodeAsync(Arg.Any<GetPdvByCodeRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                  .Returns(_ => throw toThrow);

            return new MerchantConfigService(client, Substitute.For<ILogger<MerchantConfigService>>(), Substitute.For<IObjectMapper>());
        }

        private TerminalsAppService BuildSut(MerchantConfigService merchantConfig)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(_objectMapper);
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);

            var sut = new TerminalsAppService(
                _terminals,
                terminalManager: null!,
                logger: Substitute.For<ILogger<TerminalsAppService>>(),
                merchantConfigService: merchantConfig,
                cryptographyService: _crypto,
                terminalEventPublisher: null!,
                notificationService: null!,
                configuration: null!);

            sut.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
            return sut;
        }

        private static TerminalVerificationRequestDto Request(string imprint, string publicKey = "NEW-KEY", string pdvCode = PdvCode)
            => new()
            {
                TerminalCode = TerminalCode,
                PdvCode = pdvCode,
                Imprint = imprint,
                PublicKey = publicKey
            };

        private string GoodImprint(string serial = Serial, string? mac = Mac) => _crypto.GenerateHardwareImprint(serial, mac!);

        private Task AssertNoWrite() =>
            _terminals.DidNotReceive().UpdateAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());

        // -----------------------------------------------------------------------------------------------
        // VR-01 — happy path.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReference_HappyPath_WritesPublicKeyOnceAndReturnsTheMappedDto()
        {
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId, publicKey: UnenrolledKey);
            SetupLookup(terminal);

            var mapped = new TerminalDto();
            _objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>()).Returns(mapped);

            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            var result = await sut.VerifyTerminalAsync(Request(GoodImprint(), publicKey: "NEW-KEY"));

            // The exact object AutoMapper produced is returned, unchanged.
            result.ShouldBeSameAs(mapped);

            terminal.PublicKey.ShouldBe("NEW-KEY");

            // Exactly one write, of that same tracked entity instance.
            await _terminals.Received(1).UpdateAsync(terminal, Arg.Any<bool>(), Arg.Any<CancellationToken>());
            _objectMapper.Received(1).Map<Terminal, TerminalDto>(terminal);
        }

        [Fact]
        public async Task Characterization_VerifyReference_HappyPath_MutatesOnlyThePublicKey()
        {
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId, publicKey: UnenrolledKey);

            var before = new
            {
                terminal.SerialNumber,
                terminal.MacAddress,
                terminal.Imprint,
                terminal.ExternalTerminalId,
                terminal.PdvId,
                terminal.ActorId,
                terminal.ConfigurationHash,
                terminal.IsSoftPos
            };

            SetupLookup(terminal);
            _objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>()).Returns(new TerminalDto());
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            await sut.VerifyTerminalAsync(Request(GoodImprint(), publicKey: "NEW-KEY"));

            terminal.SerialNumber.ShouldBe(before.SerialNumber);
            terminal.MacAddress.ShouldBe(before.MacAddress);
            terminal.Imprint.ShouldBe(before.Imprint);
            terminal.ExternalTerminalId.ShouldBe(before.ExternalTerminalId);
            terminal.PdvId.ShouldBe(before.PdvId);
            terminal.ActorId.ShouldBe(before.ActorId);
            terminal.ConfigurationHash.ShouldBe(before.ConfigurationHash);
            terminal.IsSoftPos.ShouldBe(before.IsSoftPos);
            terminal.PublicKey.ShouldBe("NEW-KEY");
        }

        [Fact]
        public async Task Characterization_VerifyReference_LookupIsByExternalTerminalId_NotBySerialNumber()
        {
            var pdvActorId = Guid.NewGuid();

            // ExternalTerminalId deliberately DIFFERENT from SerialNumber: the request carries the
            // ExternalTerminalId, and that is what the lookup matches on.
            var terminal = MakeTerminal(pdvActorId, externalTerminalId: TerminalCode, serialNumber: "A-DIFFERENT-SERIAL");
            SetupLookup(terminal);
            _objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>()).Returns(new TerminalDto());
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            await sut.VerifyTerminalAsync(Request(GoodImprint(serial: "A-DIFFERENT-SERIAL")));

            terminal.PublicKey.ShouldBe("NEW-KEY");
        }

        // -----------------------------------------------------------------------------------------------
        // VR-02 — WAS the critical baseline: re-enrolment silently replaced an existing public key.
        //
        // DELIBERATELY CHANGED BY D1. The two tests below used to record the defect - that anyone able
        // to produce a valid imprint (which is anyone holding the serial and the MAC, since the salt
        // ships in configuration) could replace an enrolled terminal's key and then pass the RSA
        // challenge as that terminal. They were written to be changed "on purpose and visibly" when the
        // hardening workstream got here. This is that change: they now record the rule that replaced
        // it, which is bind-on-first-use.
        //
        // The full acceptance criteria for the new behaviour, on both enrolment legs, are in
        // EnrolmentPublicKeyBindingTests; these two stay here so the file that recorded the hole also
        // records its closing.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReference_ReEnrolmentWithDifferentPublicKey_IsRefused_AndTheStoredKeyIsUnchanged()
        {
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId, publicKey: "ALREADY-ENROLLED-KEY");
            SetupLookup(terminal);

            _objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>()).Returns(new TerminalDto());
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.VerifyTerminalAsync(Request(GoodImprint(), publicKey: "ATTACKER-KEY")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            terminal.PublicKey.ShouldBe("ALREADY-ENROLLED-KEY");
            await AssertNoWrite();
        }

        [Fact]
        public async Task Characterization_VerifyReference_BindsOnFirstCall_AndIsANoOpOnEverySameKeyCallAfterIt()
        {
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId, publicKey: UnenrolledKey);
            SetupLookup(terminal);
            _objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>()).Returns(new TerminalDto());
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            // First call binds.
            await sut.VerifyTerminalAsync(Request(GoodImprint(), publicKey: "KEY-1"));
            terminal.PublicKey.ShouldBe("KEY-1");

            // Repeating it stays a success - a terminal that reinstalls its app re-posts the same key -
            // but writes nothing at all this time.
            await sut.VerifyTerminalAsync(Request(GoodImprint(), publicKey: "KEY-1"));
            terminal.PublicKey.ShouldBe("KEY-1");

            await _terminals.Received(1).UpdateAsync(terminal, Arg.Any<bool>(), Arg.Any<CancellationToken>());

            // And a DIFFERENT key is refused rather than being the third rewrite.
            var ex = await Should.ThrowAsync<BusinessException>(
                sut.VerifyTerminalAsync(Request(GoodImprint(), publicKey: "KEY-2")));

            ex.Code.ShouldBe("TERMINAL_PUBLIC_KEY_MISMATCH");
            terminal.PublicKey.ShouldBe("KEY-1");
            await _terminals.Received(1).UpdateAsync(terminal, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }

        // -----------------------------------------------------------------------------------------------
        // VR-03 — the submitted imprint is verified but NEVER persisted, despite the endpoint doc.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReference_NeverPersistsTheSubmittedImprint()
        {
            // The controller XML doc ("met a jour l'empreinte et la cle publique") and the DTO doc both
            // claim the imprint is written. It is not — it is only used for the equality check.
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId);
            SetupLookup(terminal);
            _objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>()).Returns(new TerminalDto());
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            var submittedImprint = GoodImprint();
            submittedImprint.ShouldNotBe(StoredImprintColumnValue);

            await sut.VerifyTerminalAsync(Request(submittedImprint));

            terminal.Imprint.ShouldBe(StoredImprintColumnValue);
        }

        // -----------------------------------------------------------------------------------------------
        // VR-04..VR-06, VR-09, VR-10 — the BusinessException failure branches, with exact Code + Data.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReference_UnknownTerminalCode_ThrowsTerminalNotFound()
        {
            SetupLookup(null);
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = Guid.NewGuid(), ActorIsActive = true }));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request("any-imprint")));

            ex.Code.ShouldBe("TERMINAL_NOT_FOUND");
            DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["TerminalCode"] = TerminalCode });

            // BusinessException's single-argument ctor sets Code, never Message.
            ex.Message.ShouldBe("Exception of type 'Volo.Abp.BusinessException' was thrown.");
            await AssertNoWrite();
        }

        [Fact]
        public async Task Characterization_VerifyReference_PdvLookupReturnsNull_ThrowsPdvNotFound()
        {
            SetupLookup(MakeTerminal(Guid.NewGuid()));
            var sut = BuildSut(MerchantConfigReturning(null));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request("any-imprint")));

            ex.Code.ShouldBe("PDV_NOT_FOUND");
            DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["PdvCode"] = PdvCode });
            await AssertNoWrite();
        }

        [Fact]
        public async Task Characterization_VerifyReference_DisabledPdvActor_ThrowsPdvNotActive()
        {
            var pdvActorId = Guid.NewGuid();
            SetupLookup(MakeTerminal(pdvActorId));
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = false }));

            // Note: an also-correct imprint would not save it — the PDV check runs first.
            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request(GoodImprint())));

            ex.Code.ShouldBe("PDV_NOT_ACTIVE");
            DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["PdvCode"] = PdvCode });
            await AssertNoWrite();
        }

        [Fact]
        public async Task Characterization_VerifyReference_TerminalPdvIdDiffersFromResolvedPdvActorId_ThrowsInvalidPdvAssociation()
        {
            // The comparison is terminal.PdvId vs the PDV's **ActorId** (NOT pdvInfo.PdvId).
            var terminalPdvId = Guid.NewGuid();
            SetupLookup(MakeTerminal(terminalPdvId));

            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo
            {
                PdvId = terminalPdvId,          // matches the terminal, but is NOT the field compared
                ActorId = Guid.NewGuid(),       // this is the field compared -> mismatch
                ActorIsActive = true
            }));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request(GoodImprint())));

            ex.Code.ShouldBe("INVALID_PDV_ASSOCIATION");
            DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalCode"] = TerminalCode,
                ["PdvCode"] = PdvCode
            });
            await AssertNoWrite();
        }

        [Fact]
        public async Task Characterization_VerifyReference_MismatchedImprint_ThrowsInvalidTerminalImprint_AndDoesNotWriteTheKey()
        {
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId, publicKey: "OLD-KEY");
            SetupLookup(terminal);
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request("wrong-imprint")));

            ex.Code.ShouldBe("INVALID_TERMINAL_IMPRINT");
            DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["TerminalCode"] = TerminalCode });
            terminal.PublicKey.ShouldBe("OLD-KEY");
            await AssertNoWrite();
        }

        [Fact]
        public async Task Characterization_VerifyReference_ImprintIsCheckedAgainstTheRecomputedValue_NotTheStoredColumn()
        {
            // Submitting the value stored in Terminal.Imprint is REJECTED; only the recomputed value passes.
            var pdvActorId = Guid.NewGuid();
            SetupLookup(MakeTerminal(pdvActorId));
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request(StoredImprintColumnValue)));

            ex.Code.ShouldBe("INVALID_TERMINAL_IMPRINT");
        }

        // -----------------------------------------------------------------------------------------------
        // VR-07 / VR-08 — everything non-business coming out of the PDV lookup becomes PDV_RESOLUTION_ERROR.
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReference_GrpcTransportFailure_ThrowsPdvResolutionErrorCarryingTheRawMessage()
        {
            SetupLookup(MakeTerminal(Guid.NewGuid()));

            var rpcFailure = new RpcException(new Status(StatusCode.Unavailable, "merchantconfig is down"));
            var sut = BuildSut(MerchantConfigThatThrows(rpcFailure));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request(GoodImprint())));

            ex.Code.ShouldBe("PDV_RESOLUTION_ERROR");

            // Exactly two entries, PdvCode first then Error — and Error is the raw ex.Message, verbatim.
            ex.Data.Keys.Cast<object>().Select(k => k?.ToString()).ShouldBe(new[] { "PdvCode", "Error" });
            ex.Data["PdvCode"].ShouldBe(PdvCode);
            ex.Data["Error"].ShouldBe(rpcFailure.Message);
            ex.Data["Error"]!.ToString().ShouldContain("Unavailable");
            ex.Data["Error"]!.ToString().ShouldContain("merchantconfig is down");

            await AssertNoWrite();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Characterization_VerifyReference_NullOrEmptyPdvCode_AlsoCollapsesToPdvResolutionError(string? pdvCode)
        {
            // Reachable in-process (the [Required] DataAnnotation only guards the HTTP boundary).
            // MerchantConfigService throws ArgumentException, which is not a BusinessException, so the
            // wrapper folds it into PDV_RESOLUTION_ERROR rather than surfacing a validation error.
            SetupLookup(MakeTerminal(Guid.NewGuid()));
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = Guid.NewGuid(), ActorIsActive = true }));

            var ex = await Should.ThrowAsync<BusinessException>(
                sut.VerifyTerminalAsync(Request(GoodImprint(), pdvCode: pdvCode!)));

            ex.Code.ShouldBe("PDV_RESOLUTION_ERROR");
            ex.Data["PdvCode"].ShouldBe(pdvCode);
            ex.Data["Error"].ShouldBe("PDV code cannot be null or empty (Parameter 'code')");
            await AssertNoWrite();
        }

        // -----------------------------------------------------------------------------------------------
        // VR-11 — verify-reference is unusable for SoftPOS rows (they carry an empty SerialNumber).
        // -----------------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_VerifyReference_TerminalWithBlankSerialNumber_ThrowsUnexpectedError()
        {
            var pdvActorId = Guid.NewGuid();
            SetupLookup(MakeTerminal(pdvActorId, serialNumber: string.Empty, macAddress: null));
            var sut = BuildSut(MerchantConfigReturning(new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true }));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request("whatever")));

            ex.Code.ShouldBe("UNEXPECTED_ERROR");
            DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["Message"] = "Serial number cannot be empty. (Parameter 'serialNumber')"
            });
            await AssertNoWrite();
        }

        // -----------------------------------------------------------------------------------------------
        // VR-12 — no failure branch writes to the repository. (Each branch above already asserts it;
        // this is the consolidated statement.)
        // -----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("TERMINAL_NOT_FOUND")]
        [InlineData("PDV_NOT_FOUND")]
        [InlineData("PDV_NOT_ACTIVE")]
        [InlineData("INVALID_PDV_ASSOCIATION")]
        [InlineData("INVALID_TERMINAL_IMPRINT")]
        [InlineData("PDV_RESOLUTION_ERROR")]
        [InlineData("UNEXPECTED_ERROR")]
        public async Task Characterization_VerifyReference_NoFailureBranchEverWritesToTheRepository(string expectedCode)
        {
            var pdvActorId = Guid.NewGuid();
            var terminal = MakeTerminal(pdvActorId);
            var imprint = GoodImprint();
            PdvCompleteInfo? pdv = new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = true };
            MerchantConfigService? throwingMerchantConfig = null;

            switch (expectedCode)
            {
                case "TERMINAL_NOT_FOUND": terminal = null!; break;
                case "PDV_NOT_FOUND": pdv = null; break;
                case "PDV_NOT_ACTIVE": pdv = new PdvCompleteInfo { ActorId = pdvActorId, ActorIsActive = false }; break;
                case "INVALID_PDV_ASSOCIATION": pdv = new PdvCompleteInfo { ActorId = Guid.NewGuid(), ActorIsActive = true }; break;
                case "INVALID_TERMINAL_IMPRINT": imprint = "wrong-imprint"; break;
                case "PDV_RESOLUTION_ERROR":
                    throwingMerchantConfig = MerchantConfigThatThrows(new RpcException(new Status(StatusCode.Unavailable, "down")));
                    break;
                case "UNEXPECTED_ERROR":
                    terminal = MakeTerminal(pdvActorId, serialNumber: string.Empty, macAddress: null);
                    break;
            }

            SetupLookup(terminal);
            var sut = BuildSut(throwingMerchantConfig ?? MerchantConfigReturning(pdv));

            var ex = await Should.ThrowAsync<BusinessException>(sut.VerifyTerminalAsync(Request(imprint)));

            ex.Code.ShouldBe(expectedCode);
            await AssertNoWrite();
        }

        // -----------------------------------------------------------------------------------------------

        private static Dictionary<string, object?> DataOf(BusinessException ex)
            => ex.Data.Keys.Cast<object>()
                 .ToDictionary(k => k.ToString()!, k => (object?)ex.Data[k]);
    }
}
