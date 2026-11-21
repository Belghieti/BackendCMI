// ---------------------------------------------------------------------------------------------
//  Shared harness for the enrolment tests that drive the REAL TerminalsAppService.VerifyTerminalAsync
//  (Epic 4 S4.1/S4.2, and the D1/D3 enrolment fixes).
//
//  Extracted from HostEnrolmentTests, unchanged apart from becoming reusable, so the D1 public-key
//  binding tests and the D3 activity-gate tests drive enrolment through exactly the same wiring the
//  Epic 4 tests do rather than a second, subtly different rig.
//
//  HARNESS NOTE 1: VerifyTerminalAsync looks terminals up with FirstOrDefaultAsync(predicate), an
//  EXTENSION on IRepository that cannot be stubbed. It resolves to
//      repository.AsyncExecuter.FirstOrDefaultAsync((await repository.GetQueryableAsync()).Where(p))
//  so the harness controls GetQueryableAsync() plus a REAL AsyncQueryableExecuter instead.
//
//  HARNESS NOTE 2: MerchantConfigService is a CONCRETE ApplicationService with non-virtual methods.
//  A REAL one is built over a substituted generated gRPC client. GetPdvByCodeResponse is a protobuf
//  message with value equality and no field these tests need, so the answer cannot be keyed off the
//  response object: the stub records the code it was asked for and the IObjectMapper answers from
//  that. Enrolment resolves its PDVs strictly sequentially, so the last-code-wins hand-off is safe.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.ObjectMapping;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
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
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.ObjectMapping;
using McClient = CMIBills.MerchantConfiguration.MerchantConfigPublic.MerchantConfigPublicClient;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    internal sealed class HostEnrolmentHarness
    {
        private const string ImprintVersion = "v1.0";
        private const string ImprintSalt = "B3G-CMI-TERMINAL-TEST-SALT-2025";

        private static readonly IMapper ProductionMapper =
            new MapperConfiguration(cfg => cfg.AddProfile<POSAuthenticationApplicationAutoMapperProfile>())
                .CreateMapper();

        /// <summary>The LastModificationTime a persisted change stamps (see the UpdateAsync stub).</summary>
        public static readonly DateTime PersistedAt = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        public readonly List<Terminal> Rows = new();
        public readonly List<Terminal> Updated = new();
        public readonly List<string> RequestedPdvCodes = new();

        public readonly TerminalsAppService Sut;

        private readonly ITerminalRepository _repository = Substitute.For<ITerminalRepository>();
        private readonly CryptographyService _crypto;
        private readonly Dictionary<string, PdvCompleteInfo?> _pdvsByCode = new();
        private readonly HashSet<string> _unreachablePdvCodes = new();
        private readonly HashSet<string> _disabledActorIds = new();
        private bool _actorLookupUnavailable;
        private string? _lastRequestedPdvCode;

        public HostEnrolmentHarness()
        {
            _crypto = new CryptographyService(
                Substitute.For<ILogger<CryptographyService>>(),
                Options.Create(new HardwareImprintOptions { Version = ImprintVersion, Salt = ImprintSalt }));

            _repository.GetQueryableAsync().Returns(_ => Rows.Where(r => !r.IsDeleted).AsQueryable());
            _repository.AsyncExecuter.Returns(new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));
            _repository.UpdateAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                       .Returns(ci =>
                       {
                           var terminal = ci.Arg<Terminal>();

                           // What ABP's auditing interceptor stamps on any persisted change. Modelled
                           // here so "an idempotent re-enrolment does not bump the audit columns" (D1)
                           // can be asserted on the column itself rather than inferred from a call log.
                           terminal.LastModificationTime = PersistedAt;

                           Updated.Add(terminal);
                           return terminal;
                       });

            var objectMapper = Substitute.For<IObjectMapper>();
            objectMapper.Map<Terminal, TerminalDto>(Arg.Any<Terminal>())
                        .Returns(ci => ProductionMapper.Map<Terminal, TerminalDto>(ci.Arg<Terminal>()));
            objectMapper.Map<List<Terminal>, List<TerminalDto>>(Arg.Any<List<Terminal>>())
                        .Returns(ci => ProductionMapper.Map<List<Terminal>, List<TerminalDto>>(ci.Arg<List<Terminal>>()));

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(objectMapper);
            services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);

            Sut = new TerminalsAppService(
                _repository,
                terminalManager: null!,
                logger: Substitute.For<ILogger<TerminalsAppService>>(),
                merchantConfigService: BuildMerchantConfig(),
                cryptographyService: _crypto,
                terminalEventPublisher: null!,
                notificationService: null!,
                configuration: null!)
            {
                LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
            };
        }

        // ------------------------------------------------------------------------------ seeding

        public Terminal GivenHost(
            string serialNumber,
            string? externalTerminalId = null,
            string publicKey = "HOST-KEY",
            string macAddress = "AA:BB:CC:DD:EE:FF")
        {
            var host = NewRow(
                externalTerminalId ?? TerminalConsts.HostExternalTerminalIdPrefix + serialNumber,
                serialNumber, Guid.NewGuid(), publicKey, macAddress);

            host.PdvId = null;
            host.Role.ShouldBe(TerminalRole.Host);
            return host;
        }

        public Terminal GivenHostedTerminal(Terminal host, string externalTerminalId, Guid pdvId)
        {
            var hosted = NewRow(externalTerminalId, string.Empty, pdvId, "HOSTED-KEY", macAddress: null);

            hosted.ParentTerminalId = host.Id;
            hosted.TerminalTypeId = host.TerminalTypeId;
            hosted.Imprint = string.Empty;
            hosted.Role.ShouldBe(TerminalRole.Hosted);
            return hosted;
        }

        public Terminal GivenStandaloneTerminal(
            string externalTerminalId,
            Guid pdvId,
            string serialNumber,
            string publicKey = "OLD-KEY")
        {
            var standalone = NewRow(externalTerminalId, serialNumber, pdvId, publicKey, "AA:BB:CC:DD:EE:FF");
            standalone.Role.ShouldBe(TerminalRole.Standalone);
            return standalone;
        }

        private Terminal NewRow(
            string externalTerminalId, string serialNumber, Guid pdvId, string publicKey, string? macAddress)
        {
            var id = Guid.NewGuid();

            var terminal = new Terminal(
                id: id, actorId: id, pdvId: pdvId,
                terminalBrandId: Guid.NewGuid(), terminalModelId: Guid.NewGuid(), terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(), terminalCapacityId: Guid.NewGuid(), terminalStatusId: Guid.NewGuid(),
                serialNumber: serialNumber,
                installationDate: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                lastActivity: new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                batteryLevel: 55, signalStrength: -11, temperature: 22.5, uptime: 999L,
                lastRebootTime: new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
                configurationHash: "CFG", imprint: "STORED-IMPRINT", publicKey: publicKey,
                parentActorId: Guid.NewGuid(), externalTerminalId: externalTerminalId,
                macAddress: macAddress);

            Rows.Add(terminal);
            return terminal;
        }

        /// <summary>Teaches MerchantConfig about one PDV code and the ACTOR it resolves to.</summary>
        public void GivenPdv(string pdvCode, Guid actorId, bool isActive = true)
            => _pdvsByCode[pdvCode] = new PdvCompleteInfo
            {
                PdvId = Guid.NewGuid(),
                ActorId = actorId,
                ActorIsActive = isActive
            };

        public void GivenPdvLookupIsUnavailable(string pdvCode) => _unreachablePdvCodes.Add(pdvCode);

        /// <summary>
        /// Marks a row's companion Actor DISABLED. Actors resolve as active unless a test says
        /// otherwise, which is the state of every box in service.
        /// </summary>
        public void GivenCompanionActorDisabled(Terminal terminal)
            => _disabledActorIds.Add(terminal.ActorId.ToString());

        /// <summary>MerchantConfiguration is down: the Actor cannot be resolved either way.</summary>
        public void GivenActorLookupIsUnavailable() => _actorLookupUnavailable = true;

        /// <summary>Every Actor id the enrolment path asked about, in order.</summary>
        public readonly List<string> RequestedActorIds = new();

        // ------------------------------------------------------------------------------ requests

        /// <summary>
        /// A request whose imprint is the REAL one for <paramref name="terminal"/>, so that every
        /// test that is not about the imprint gets past the imprint check honestly.
        /// </summary>
        public TerminalVerificationRequestDto Request(
            Terminal? terminal = null,
            string publicKey = "NEW-KEY",
            string? pdvCode = null,
            string? imprint = null,
            IReadOnlyList<(string TerminalCode, string PdvCode)>? hosted = null)
        {
            var request = new TerminalVerificationRequestDto
            {
                TerminalCode = terminal?.ExternalTerminalId ?? "TRM-UNSET",
                PdvCode = pdvCode,
                PublicKey = publicKey,
                Imprint = imprint
                          ?? (terminal != null && !string.IsNullOrWhiteSpace(terminal.SerialNumber)
                              ? _crypto.GenerateHardwareImprint(terminal.SerialNumber, terminal.MacAddress!)
                              : "no-imprint")
            };

            if (hosted != null)
            {
                request.SerialNumber = terminal?.SerialNumber;
                request.HostedTerminals = hosted
                    .Select(h => new HostedTerminalReferenceDto { TerminalCode = h.TerminalCode, PdvCode = h.PdvCode })
                    .ToList();
            }

            return request;
        }

        // ---------------------------------------------------------------------------- assertions

        /// <summary>
        /// The whole Terminals table, as values. Comparing two snapshots is the database assertion
        /// S4.2 asks for: it catches a write to ANY column of ANY row, not just the ones a test
        /// thought to name.
        /// </summary>
        public List<string> SnapshotRows()
            => Rows.Select(r => string.Join("|",
                    r.Id, r.ExternalTerminalId, r.SerialNumber, r.MacAddress, r.PdvId,
                    r.ParentTerminalId, r.PublicKey, r.Imprint, r.TerminalTypeId, r.IsDeleted))
                   .OrderBy(s => s)
                   .ToList();

        public Dictionary<string, object?> DataOf(BusinessException ex)
            => ex.Data.Keys.Cast<object>().ToDictionary(k => k.ToString()!, k => (object?)ex.Data[k]);

        // -------------------------------------------------------------------------------- wiring

        private MerchantConfigService BuildMerchantConfig()
        {
            var client = Substitute.For<McClient>();

            client.GetPdvByCodeAsync(
                      Arg.Any<GetPdvByCodeRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                  .Returns(ci =>
                  {
                      var code = ci.Arg<GetPdvByCodeRequest>().Code;
                      RequestedPdvCodes.Add(code);
                      _lastRequestedPdvCode = code;

                      if (_unreachablePdvCodes.Contains(code))
                      {
                          throw new RpcException(new Status(StatusCode.Unavailable, "merchantconfig is down"));
                      }

                      return new AsyncUnaryCall<GetPdvByCodeResponse>(
                          Task.FromResult(new GetPdvByCodeResponse()), Task.FromResult(new Metadata()),
                          () => Status.DefaultSuccess, () => new Metadata(), () => { });
                  });

            // The companion-Actor lookup the host leg's activity gate runs (S4.1). Answers "active"
            // for anything not explicitly disabled, and throws when MerchantConfiguration is down
            // so the fail-OPEN branch can be exercised for real rather than described.
            client.GetActorByIdAsync(
                      Arg.Any<GetActorByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                  .Returns(ci =>
                  {
                      var id = ci.Arg<GetActorByIdRequest>().Id;
                      RequestedActorIds.Add(id);

                      if (_actorLookupUnavailable)
                      {
                          throw new RpcException(new Status(StatusCode.Unavailable, "merchantconfig is down"));
                      }

                      return new AsyncUnaryCall<GetActorByIdResponse>(
                          Task.FromResult(new GetActorByIdResponse
                          {
                              Actor = new ActorResponse { Id = id, IsActive = !_disabledActorIds.Contains(id) }
                          }),
                          Task.FromResult(new Metadata()),
                          () => Status.DefaultSuccess, () => new Metadata(), () => { });
                  });

            var mapper = Substitute.For<IObjectMapper>();
            mapper.Map<ActorResponse, ActorDto>(Arg.Any<ActorResponse>())
                  .Returns(ci =>
                  {
                      var actor = ci.Arg<ActorResponse>();
                      return new ActorDto { Id = actor.Id, IsActive = actor.IsActive };
                  });
            mapper.Map<GetPdvByCodeResponse, PdvCompleteInfo>(Arg.Any<GetPdvByCodeResponse>())
                  .Returns(_ => _lastRequestedPdvCode != null && _pdvsByCode.TryGetValue(_lastRequestedPdvCode, out var pdv)
                      ? pdv!
                      : null!);

            return new MerchantConfigService(client, Substitute.For<ILogger<MerchantConfigService>>(), mapper);
        }
    }
}
