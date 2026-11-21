// ---------------------------------------------------------------------------------------------
//  CHARACTERIZATION TEST SUPPORT - S0.3 "Terminal CRUD"  (Epic 0, zero-regression plan)
//
//  Everything under Services/Terminals/*Characterization*.cs describes the behaviour of
//  TerminalsAppService / TerminalManager / Terminal AS IT EXISTS TODAY. They are NOT a
//  specification of what the code SHOULD do - several of them deliberately pin behaviour that is
//  arguably wrong (each such case carries a "SURPRISE" note).
//
//  They are expected to be GREEN. A red test means exactly one of two things:
//     1. a real regression was introduced, or
//     2. the behaviour was changed on purpose - in which case the change AND this test must be
//        reviewed together and the test rewritten deliberately.
//  Never "fix" the production code to make one of these pass: re-read the source first.
//
//  WIRING NOTES (why the harness looks the way it does)
//  ----------------------------------------------------
//  TerminalsAppService takes eight dependencies. Three of them - MerchantConfigService,
//  NotificationService and TerminalEventPublisher - are CONCRETE classes with NON-VIRTUAL methods,
//  so NSubstitute cannot mock them. They are therefore built FOR REAL here, on top of substituted
//  leaf dependencies whose members ARE substitutable:
//      MerchantConfigService  <- MerchantConfigPublicClient (generated gRPC client, virtual methods)
//                                + IObjectMapper + ILogger
//      NotificationService    <- NotificationPublicClient   (idem)
//      TerminalEventPublisher <- IDistributedEventBus + IUnitOfWorkManager + ILogger
//  TerminalManager is used FOR REAL (it is the code under test for the create/update field
//  mapping). ITerminalRepository is substituted over an in-memory row list that mirrors the two
//  ABP behaviours the guards depend on: the ISoftDelete data filter (deleted rows are invisible)
//  and EfCoreRepository.FindAsync(predicate) == Where(predicate).SingleOrDefaultAsync(...).
//  ICryptographyService is a substitute that DELEGATES to a real CryptographyService, so imprint
//  values are the real hashes while call counts stay assertable.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using CMIBills.MerchantConfiguration;
using CMIBills.Notification.Grpc;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Events.EventPublishers;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.ObjectMapping;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using CMIBills.POSAuthentication.Services.Dtos.MerchantConfig;
using CMIBills.POSAuthentication.Services.Dtos.Notification;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.Core;
using Volo.Abp.Domain.Entities;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Linq;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Uow;
using McClient = CMIBills.MerchantConfiguration.MerchantConfigPublic.MerchantConfigPublicClient;
using NotifClient = CMIBills.Notification.Grpc.NotificationPublic.NotificationPublicClient;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    /// <summary>
    /// Builds a fully wired <see cref="TerminalsAppService"/> over substituted infrastructure and
    /// an in-memory Terminals table. Shared by every S0.3 characterization test class.
    /// </summary>
    internal sealed class TerminalCrudCharacterizationHarness
    {
        /// <summary>The HardwareImprint options the harness runs with (mirrors appsettings shape).</summary>
        public const string ImprintVersion = "v1.0";

        public const string ImprintSalt = "B3G-CMI-TERMINAL-TEST-SALT-2025";

        /// <summary>Default Ntfy base URL used by the harness - deliberately carries a trailing slash.</summary>
        public const string NtfyBaseUrl = "https://ntfy.example.com/";

        // ---------------------------------------------------------------- in-memory Terminals table
        public readonly List<Terminal> Rows = new();

        public readonly List<Terminal> Inserted = new();

        public readonly List<Terminal> Updated = new();

        public readonly List<Terminal> Deleted = new();

        // ---------------------------------------------------------------- substituted collaborators
        public readonly ITerminalRepository Repository = Substitute.For<ITerminalRepository>();

        public readonly ICryptographyService Cryptography = Substitute.For<ICryptographyService>();

        public readonly McClient MerchantConfigClient = Substitute.For<McClient>();

        public readonly NotifClient NotificationClient = Substitute.For<NotifClient>();

        public readonly IObjectMapper ObjectMapper = Substitute.For<IObjectMapper>();

        public readonly IDistributedEventBus EventBus = Substitute.For<IDistributedEventBus>();

        public readonly IAsyncQueryableExecuter QueryableExecuter = Substitute.For<IAsyncQueryableExecuter>();

        // ---------------------------------------------------------------- real objects under test
        public readonly TerminalManager Manager;

        public readonly MerchantConfigService MerchantConfigService;

        public readonly NotificationService NotificationService;

        public readonly TerminalEventPublisher EventPublisher;

        public readonly TerminalsAppService Sut;

        public readonly CryptographyService RealCryptography;

        // ---------------------------------------------------------------- captured outbound payloads
        public ActorCreateDto? CapturedActorCreate;

        public ActorUpdateDto? CapturedActorUpdate;

        public CreateUserNotificationSettingsDto? CapturedNotificationSettings;

        /// <summary>
        /// Every notification-settings registration, in order. E7 (ADR-002) counts topics per box, which
        /// the single-value capture above cannot express once more than one terminal is created.
        /// </summary>
        public readonly List<CreateUserNotificationSettingsDto> AllNotificationSettings = new();

        /// <summary>
        /// The notification service's user-settings TABLE, keyed by the UserId a topic is registered
        /// under (an actor id). Rows appear when a create succeeds and disappear when a delete does.
        ///
        /// <para>
        /// A table rather than a call log because the question ADR-002 actually asks is a question
        /// about state - "does a topic still exist for this actor?" - and a row that was created and
        /// then deleted must answer no, which counting calls cannot express.
        /// </para>
        /// </summary>
        public readonly Dictionary<string, UserNotificationSettingsRow> NotificationSettingsTable = new();

        /// <summary>Ids handed to DeleteUserNotificationSettings, in order.</summary>
        public readonly List<string> DeletedNotificationSettingIds = new();

        /// <summary>Actor returned by the STEP 1 gRPC create. Null => "actor creation returned nothing".</summary>
        public ActorDto? ActorReturnedByCreate;

        /// <summary>Actor returned by GetActorByIdAsync on the update path.</summary>
        public ActorDto ActorReturnedByGet;

        /// <summary>Actor returned by UpdateActorAsync on the update path.</summary>
        public ActorDto ActorReturnedByUpdate;

        // Distinct protobuf payloads: ActorResponse has value equality, so the three responses must
        // differ by content for the IObjectMapper stubs to tell them apart.
        private readonly ActorResponse _createActorResponse = new() { Id = "grpc-create" };

        private readonly ActorResponse _getActorResponse = new() { Id = "grpc-get" };

        private readonly ActorResponse _updateActorResponse = new() { Id = "grpc-update" };

        private static readonly IMapper ProductionMapper =
            new MapperConfiguration(cfg => cfg.AddProfile<POSAuthenticationApplicationAutoMapperProfile>())
                .CreateMapper();

        public TerminalCrudCharacterizationHarness(string? ntfyBaseUrl = NtfyBaseUrl)
        {
            var actorId = Guid.NewGuid();
            ActorReturnedByCreate = NewActor(actorId, "TRM name", "TRM-CODE", "desc", isActive: true);
            ActorReturnedByGet = NewActor(Guid.NewGuid(), "existing name", "EXISTING-CODE", "existing desc", isActive: true);
            ActorReturnedByUpdate = NewActor(Guid.NewGuid(), "updated name", "UPDATED-CODE", "updated desc", isActive: true);

            RealCryptography = new CryptographyService(
                Substitute.For<ILogger<CryptographyService>>(),
                Options.Create(new HardwareImprintOptions { Version = ImprintVersion, Salt = ImprintSalt }));

            WireRepository();
            WireCryptography();
            WireObjectMapper();
            WireMerchantConfigGrpc();
            WireNotificationGrpc();

            var lazyServiceProvider = BuildLazyServiceProvider(ObjectMapper);

            Manager = new TerminalManager(Repository) { LazyServiceProvider = lazyServiceProvider };

            MerchantConfigService = new MerchantConfigService(
                MerchantConfigClient,
                Substitute.For<ILogger<MerchantConfigService>>(),
                ObjectMapper);

            NotificationService = new NotificationService(
                NotificationClient,
                Substitute.For<ILogger<NotificationService>>(),
                ObjectMapper);

            EventPublisher = new TerminalEventPublisher(
                EventBus,
                BuildUnitOfWorkManager(),
                Substitute.For<ILogger<TerminalEventPublisher>>());

            Sut = new TerminalsAppService(
                Repository,
                Manager,
                Substitute.For<ILogger<TerminalsAppService>>(),
                MerchantConfigService,
                Cryptography,
                EventPublisher,
                NotificationService,
                BuildConfiguration(ntfyBaseUrl))
            {
                LazyServiceProvider = lazyServiceProvider
            };
        }

        /// <summary>Rows the ABP ISoftDelete data filter would still show.</summary>
        public IEnumerable<Terminal> LiveRows => Rows.Where(r => !r.IsDeleted);

        /// <summary>Every object handed to <c>IDistributedEventBus.PublishAsync</c>, in order.</summary>
        public IReadOnlyList<object> PublishedEvents => EventBus
            .ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IDistributedEventBus.PublishAsync))
            .Select(c => c.GetArguments()[0]!)
            .ToList();

        // ------------------------------------------------------------------------------- seeding

        /// <summary>Adds an already-persisted terminal to the in-memory table.</summary>
        public Terminal GivenTerminal(
            string externalTerminalId = "TRM-EXISTING",
            string serialNumber = "SN-EXISTING",
            bool isSoftPos = false,
            Guid? id = null,
            Guid? actorId = null,
            Guid? pdvId = null,
            string? macAddress = "AA:AA:AA:AA:AA:AA",
            string imprint = "EXISTING-IMPRINT",
            bool isDeleted = false,
            DateTime? creationTime = null)
        {
            var terminalId = id ?? Guid.NewGuid();

            var terminal = new Terminal(
                id: terminalId,
                actorId: actorId ?? terminalId,
                pdvId: pdvId ?? Guid.NewGuid(),
                terminalBrandId: Guid.NewGuid(),
                terminalModelId: Guid.NewGuid(),
                terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(),
                terminalCapacityId: Guid.NewGuid(),
                terminalStatusId: Guid.NewGuid(),
                serialNumber: serialNumber,
                installationDate: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                lastActivity: new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                batteryLevel: 55,
                signalStrength: -11,
                temperature: 22.5,
                uptime: 999L,
                lastRebootTime: new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
                configurationHash: "EXISTING-CFG",
                imprint: imprint,
                publicKey: "EXISTING-PK",
                parentActorId: Guid.NewGuid(),
                externalTerminalId: externalTerminalId,
                macAddress: macAddress,
                ipAddress: "10.9.9.9",
                billGroupId: "EXISTING-BG")
            {
                IsSoftPos = isSoftPos,
                IsDeleted = isDeleted,
                CreationTime = creationTime ?? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            Rows.Add(terminal);
            return terminal;
        }

        public static ActorDto NewActor(Guid id, string name, string code, string? description, bool isActive)
            => new()
            {
                Id = id.ToString(),
                Name = name,
                Code = code,
                Description = description!,
                IsActive = isActive,
                ActorTypeId = Guid.NewGuid().ToString(),
                ConcurrencyStamp = "stamp"
            };

        /// <summary>A minimal, valid non-SoftPOS create request.</summary>
        public static CreateTerminalWithActorDto CreateRequest(
            string? externalTerminalId = "TRM-001",
            string? serialNumber = "SN-001",
            string? terminalTypeCode = null,
            string? macAddress = "AA:BB:CC:DD:EE:FF",
            string? imprint = null)
            => new()
            {
                ActorName = "Terminal One",
                ActorCode = "TRM-001",
                ActorDescription = "the first terminal",
                ActorIsActive = true,
                ExternalTerminalId = externalTerminalId!,
                SerialNumber = serialNumber,
                TerminalTypeCode = terminalTypeCode,
                MacAddress = macAddress,
                Imprint = imprint
            };

        /// <summary>The exact imprint the production CryptographyService produces for these inputs.</summary>
        public string ExpectedImprint(string serialNumber, string? macAddress)
            => RealCryptography.GenerateHardwareImprint(serialNumber, macAddress!);

        // -------------------------------------------------------------------------------- wiring

        private void WireRepository()
        {
            Repository
                .InsertAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var terminal = ci.Arg<Terminal>();
                    Rows.Add(terminal);
                    Inserted.Add(terminal);
                    return terminal;
                });

            Repository
                .UpdateAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var terminal = ci.Arg<Terminal>();
                    Updated.Add(terminal);
                    return terminal;
                });

            Repository
                .GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var id = ci.Arg<Guid>();
                    var terminal = LiveRows.SingleOrDefault(r => r.Id == id);
                    if (terminal == null)
                    {
                        throw new EntityNotFoundException(typeof(Terminal), id);
                    }

                    return terminal;
                });

            // ABP's EfCoreRepository.FindAsync(predicate) is Where(predicate).SingleOrDefaultAsync(...)
            // - SingleOrDefault, NOT FirstOrDefault. That is what makes B15 (a pre-existing duplicate)
            // blow up with InvalidOperationException instead of the intended BusinessException.
            Repository
                .FindAsync(Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(ci => LiveRows.AsQueryable().Where(ci.Arg<Expression<Func<Terminal, bool>>>()).SingleOrDefault());

            Repository
                .When(r => r.DeleteAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()))
                .Do(ci =>
                {
                    // Terminal is a FullAuditedAggregateRoot: DeleteAsync soft-deletes.
                    var terminal = ci.Arg<Terminal>();
                    terminal.IsDeleted = true;
                    Deleted.Add(terminal);
                });

            Repository.GetQueryableAsync().Returns(_ => LiveRows.AsQueryable());
            Repository.AsyncExecuter.Returns(QueryableExecuter);

            QueryableExecuter
                .AnyAsync(Arg.Any<IQueryable<Terminal>>(), Arg.Any<Expression<Func<Terminal, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(ci => ci.Arg<IQueryable<Terminal>>().Any(ci.Arg<Expression<Func<Terminal, bool>>>()));

            // Added for Epic 3: GetHostedTerminalsAsync projects the queryable through the repository's
            // AsyncExecuter. Wiring only - no recorded behaviour changes.
            QueryableExecuter
                .ToListAsync(Arg.Any<IQueryable<Terminal>>(), Arg.Any<CancellationToken>())
                .Returns(ci => ci.Arg<IQueryable<Terminal>>().ToList());
        }

        // ------------------------------------------------------------------------ multi-merchant

        /// <summary>
        /// Adds a persisted HOST row: the physical box. No merchant of its own (a real null PdvId, not
        /// Guid.Empty) and no parent — which is exactly what makes <c>Role</c> read Host.
        /// </summary>
        public Terminal GivenHost(
            string externalTerminalId = "DEV-SN-HOST",
            string serialNumber = "SN-HOST",
            Guid? id = null,
            Guid? terminalTypeId = null,
            bool isDeleted = false)
        {
            var host = GivenTerminal(
                externalTerminalId: externalTerminalId,
                serialNumber: serialNumber,
                id: id,
                isDeleted: isDeleted);

            host.PdvId = null;

            if (terminalTypeId.HasValue)
            {
                host.TerminalTypeId = terminalTypeId.Value;
            }

            return host;
        }

        /// <summary>
        /// Adds a persisted HOSTED row: one merchant on <paramref name="host"/>. Empty serial and
        /// empty imprint, because the hardware identity belongs to the host.
        /// </summary>
        public Terminal GivenHostedTerminal(
            Terminal host,
            Guid pdvId,
            string externalTerminalId = "TRM-HOSTED",
            Guid? id = null,
            DateTime? creationTime = null)
        {
            var hosted = GivenTerminal(
                externalTerminalId: externalTerminalId,
                serialNumber: string.Empty,
                id: id,
                pdvId: pdvId,
                imprint: string.Empty,
                creationTime: creationTime);

            hosted.ParentTerminalId = host.Id;
            hosted.TerminalTypeId = host.TerminalTypeId;

            return hosted;
        }

        private void WireCryptography()
        {
            // Real hash values, but the call itself stays assertable (Received / DidNotReceive).
            Cryptography
                .GenerateHardwareImprint(Arg.Any<string>(), Arg.Any<string>())
                .Returns(ci => RealCryptography.GenerateHardwareImprint(ci.ArgAt<string>(0), ci.ArgAt<string>(1)));
        }

        private void WireObjectMapper()
        {
            // The one mapping we want exercised for real: the production AutoMapper profile.
            ObjectMapper
                .Map<Terminal, TerminalDto>(Arg.Any<Terminal>())
                .Returns(ci => ProductionMapper.Map<Terminal, TerminalDto>(ci.Arg<Terminal>()));

            ObjectMapper
                .Map<List<Terminal>, List<TerminalDto>>(Arg.Any<List<Terminal>>())
                .Returns(ci => ProductionMapper.Map<List<Terminal>, List<TerminalDto>>(ci.Arg<List<Terminal>>()));

            ObjectMapper
                .Map<ActorCreateDto, CreateActorRequest>(Arg.Any<ActorCreateDto>())
                .Returns(ci =>
                {
                    CapturedActorCreate = ci.Arg<ActorCreateDto>();
                    return new CreateActorRequest();
                });

            ObjectMapper
                .Map<ActorUpdateDto, UpdateActorRequest>(Arg.Any<ActorUpdateDto>())
                .Returns(ci =>
                {
                    CapturedActorUpdate = ci.Arg<ActorUpdateDto>();
                    return new UpdateActorRequest();
                });

            ObjectMapper.Map<ActorResponse, ActorDto>(_createActorResponse).Returns(_ => ActorReturnedByCreate!);
            ObjectMapper.Map<ActorResponse, ActorDto>(_getActorResponse).Returns(_ => ActorReturnedByGet);
            ObjectMapper.Map<ActorResponse, ActorDto>(_updateActorResponse).Returns(_ => ActorReturnedByUpdate);

            ObjectMapper
                .Map<CreateUserNotificationSettingsDto, CreateUserNotificationSettingsRequest>(
                    Arg.Any<CreateUserNotificationSettingsDto>())
                .Returns(ci =>
                {
                    CapturedNotificationSettings = ci.Arg<CreateUserNotificationSettingsDto>();
                    AllNotificationSettings.Add(CapturedNotificationSettings);
                    return new CreateUserNotificationSettingsRequest();
                });

            ObjectMapper
                .Map<UserNotificationSettingsResponse, UserNotificationSettingsDto>(
                    Arg.Any<UserNotificationSettingsResponse>())
                .Returns(_ => new UserNotificationSettingsDto());

            // D4: answers from the id the gRPC stub last recorded (see WireMerchantConfigGrpc).
            ObjectMapper
                .Map<GetPdvByCodeResponse, PdvCompleteInfo>(Arg.Any<GetPdvByCodeResponse>())
                .Returns(_ => _lastRequestedPdvId != null && _pdvsById.TryGetValue(_lastRequestedPdvId, out var pdv)
                    ? pdv
                    : null!);
        }

        private void WireMerchantConfigGrpc()
        {
            MerchantConfigClient
                .CreateActorAsync(Arg.Any<CreateActorRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => AsyncUnary(_createActorResponse));

            MerchantConfigClient
                .UpdateActorAsync(Arg.Any<UpdateActorRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => AsyncUnary(_updateActorResponse));

            MerchantConfigClient
                .GetActorByIdAsync(Arg.Any<GetActorByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => AsyncUnary(new GetActorByIdResponse { Actor = _getActorResponse }));

            // D4. The PDV-by-id lookup the create route's actor-scope gate makes. GetPdvByCodeResponse
            // is a protobuf message with value equality and no field the gate reads off the wire type,
            // so the answer cannot be keyed off the response object: the stub records the id it was
            // asked for and the IObjectMapper (WireObjectMapper) answers from that. Unknown ids resolve
            // to null, which is "no such merchant", not "denied".
            MerchantConfigClient
                .GetPdvByIdAsync(Arg.Any<GetPdvByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var id = ci.Arg<GetPdvByIdRequest>().Id;
                    RequestedPdvIds.Add(id);
                    _lastRequestedPdvId = id;

                    if (_unreachablePdvIds.Contains(id))
                    {
                        throw new RpcException(new Status(StatusCode.Unavailable, "merchantconfig is down"));
                    }

                    return AsyncUnary(new GetPdvByCodeResponse());
                });
        }

        /// <summary>Every PDV actor id the scope gate asked MerchantConfiguration about, in order.</summary>
        public readonly List<string> RequestedPdvIds = new();

        private readonly Dictionary<string, PdvCompleteInfo> _pdvsById = new();

        private readonly HashSet<string> _unreachablePdvIds = new();

        private string? _lastRequestedPdvId;

        /// <summary>
        /// Teaches MerchantConfiguration about one PDV: its own actor id and the OPERATOR it hangs off.
        /// The operator is the id that distinguishes one operator's merchants from another's, so it is
        /// the whole point of the D4 gate.
        /// </summary>
        public void GivenPdv(Guid pdvActorId, Guid operatorActorId, string? softPosMerchantCode = null)
            => _pdvsById[pdvActorId.ToString()] = new PdvCompleteInfo
            {
                PdvId = Guid.NewGuid(),
                ActorId = pdvActorId,
                ParentActorId = operatorActorId,
                ActorIsActive = true,

                // Null by default, which is "this PDV does not accept SoftPOS" - the honest default,
                // since that is what every PDV in the estate is until somebody issues it a code.
                SoftPosMerchantCode = softPosMerchantCode
            };

        /// <summary>
        /// A PDV that accepts SoftPOS: one that HAS a SoftPOS merchant code. Its presence is the whole
        /// marker - there is no separate capability flag - so this is just <see cref="GivenPdv"/> with
        /// a code, named for what it means at the call site rather than for what it sets.
        /// </summary>
        public void GivenSoftPosCapablePdv(Guid pdvActorId, Guid operatorActorId, string code = "SPM-0001")
            => GivenPdv(pdvActorId, operatorActorId, code);

        /// <summary>MerchantConfiguration cannot be asked about this PDV at all.</summary>
        public void GivenPdvLookupIsUnavailable(Guid pdvActorId)
            => _unreachablePdvIds.Add(pdvActorId.ToString());

        private void WireNotificationGrpc()
        {
            NotificationClient
                .CreateUserNotificationSettingsAsync(
                    Arg.Any<CreateUserNotificationSettingsRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ =>
                {
                    // NotificationService maps the DTO to this request immediately before the call, so
                    // CapturedNotificationSettings IS this registration. The protobuf request the stub
                    // receives is the mapper's empty placeholder and carries nothing.
                    var registered = CapturedNotificationSettings;

                    if (registered != null)
                    {
                        NotificationSettingsTable[registered.UserId] = new UserNotificationSettingsRow(
                            Guid.NewGuid().ToString(), registered.UserId, registered.NtfyUri, registered.IsActive);
                    }

                    return AsyncUnary(new UserNotificationSettingsResponse());
                });

            // The real service answers NotFound for an actor it has never seen (NotificationGrpcService
            // .GetUserNotificationSettings), which is the normal answer for a row created hosted.
            NotificationClient
                .GetUserNotificationSettingsAsync(
                    Arg.Any<GetUserNotificationSettingsRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var userId = ci.Arg<GetUserNotificationSettingsRequest>().UserId;

                    if (!NotificationSettingsTable.TryGetValue(userId, out var row))
                    {
                        throw new RpcException(new Status(
                            StatusCode.NotFound, $"Notification settings with ID {userId} not found"));
                    }

                    return AsyncUnary(new UserNotificationSettingsResponse
                    {
                        Id = row.Id,
                        UserId = row.UserId,
                        NtfyUri = row.NtfyUri ?? string.Empty,
                        IsActive = row.IsActive
                    });
                });

            NotificationClient
                .DeleteUserNotificationSettingsAsync(
                    Arg.Any<DeleteUserNotificationSettingsRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci =>
                {
                    var id = ci.Arg<DeleteUserNotificationSettingsRequest>().Id;
                    DeletedNotificationSettingIds.Add(id);

                    foreach (var userId in NotificationSettingsTable
                                 .Where(entry => entry.Value.Id == id)
                                 .Select(entry => entry.Key)
                                 .ToList())
                    {
                        NotificationSettingsTable.Remove(userId);
                    }

                    return AsyncUnary(new DeleteUserNotificationSettingsResponse { Success = true });
                });
        }

        /// <summary>One row of the notification service's user-settings table.</summary>
        public sealed record UserNotificationSettingsRow(string Id, string UserId, string NtfyUri, bool IsActive);

        /// <summary>
        /// Registers a topic for <paramref name="actorId"/>, exactly as a successful create would have.
        /// This is what makes a terminal a BOX as far as ntfy is concerned.
        /// </summary>
        public UserNotificationSettingsRow GivenNotificationTopic(Guid actorId, string? settingsId = null)
        {
            var row = new UserNotificationSettingsRow(
                settingsId ?? Guid.NewGuid().ToString(),
                actorId.ToString(),
                $"{NtfyBaseUrl.TrimEnd('/')}/{actorId}",
                IsActive: true);

            NotificationSettingsTable[row.UserId] = row;
            return row;
        }

        /// <summary>Does a notification-settings row still exist for this actor?</summary>
        public bool HasNotificationTopic(Guid actorId)
            => NotificationSettingsTable.ContainsKey(actorId.ToString());

        /// <summary>The notification service cannot be asked whether a topic exists.</summary>
        public void GivenNotificationTopicLookupIsUnavailable()
        {
            NotificationClient
                .GetUserNotificationSettingsAsync(
                    Arg.Any<GetUserNotificationSettingsRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns<AsyncUnaryCall<UserNotificationSettingsResponse>>(
                    _ => throw new RpcException(new Status(StatusCode.Unavailable, "ntfy down")));
        }

        /// <summary>The topic is found but the notification service refuses to delete it.</summary>
        public void GivenNotificationTopicRemovalFails()
        {
            NotificationClient
                .DeleteUserNotificationSettingsAsync(
                    Arg.Any<DeleteUserNotificationSettingsRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns<AsyncUnaryCall<DeleteUserNotificationSettingsResponse>>(
                    _ => throw new RpcException(new Status(StatusCode.Unavailable, "ntfy down")));
        }

        /// <summary>Makes the STEP 1 gRPC actor-create fail the way a real transport failure does.</summary>
        public void GivenActorCreationThrowsRpcException(StatusCode statusCode = StatusCode.Internal, string detail = "grpc down")
        {
            MerchantConfigClient
                .CreateActorAsync(Arg.Any<CreateActorRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns<AsyncUnaryCall<ActorResponse>>(_ => throw new RpcException(new Status(statusCode, detail)));
        }

        public void GivenActorUpdateThrowsRpcException()
        {
            MerchantConfigClient
                .UpdateActorAsync(Arg.Any<UpdateActorRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns<AsyncUnaryCall<ActorResponse>>(_ => throw new RpcException(new Status(StatusCode.Internal, "grpc down")));
        }

        public void GivenNotificationProvisioningThrowsRpcException()
        {
            NotificationClient
                .CreateUserNotificationSettingsAsync(
                    Arg.Any<CreateUserNotificationSettingsRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns<AsyncUnaryCall<UserNotificationSettingsResponse>>(
                    _ => throw new RpcException(new Status(StatusCode.Unavailable, "ntfy down")));
        }

        /// <summary>Makes the terminal INSERT fail without touching production code.</summary>
        public void GivenTerminalInsertFails(Exception exception)
        {
            Repository
                .InsertAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns<Terminal>(_ => throw exception);
        }

        /// <summary>Makes the terminal UPDATE fail without touching production code.</summary>
        public void GivenTerminalUpdateFails(Exception exception)
        {
            Repository
                .UpdateAsync(Arg.Any<Terminal>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns<Terminal>(_ => throw exception);
        }

        // -------------------------------------------------------------------------------- helpers

        private static AsyncUnaryCall<T> AsyncUnary<T>(T response)
            => new(
                Task.FromResult(response),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { });

        private static IConfiguration BuildConfiguration(string? ntfyBaseUrl)
        {
            var settings = new Dictionary<string, string?>();
            if (ntfyBaseUrl != null)
            {
                settings["RemoteServices:NtfyServer:ExternalUrl"] = ntfyBaseUrl;
            }

            return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        }

        private static IAbpLazyServiceProvider BuildLazyServiceProvider(IObjectMapper objectMapper)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddOptions();
            services.AddSingleton(objectMapper);
            return new AbpLazyServiceProvider(services.BuildServiceProvider());
        }

        private static IUnitOfWorkManager BuildUnitOfWorkManager()
        {
            var manager = Substitute.For<IUnitOfWorkManager>();
            manager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(Substitute.For<IUnitOfWork>());
            return manager;
        }

        /// <summary>Reads one argument of a recorded call by PARAMETER NAME (index-independent).</summary>
        public static object? ArgumentByName(ICall call, string parameterName)
        {
            var parameters = call.GetMethodInfo().GetParameters();
            var index = Array.FindIndex(parameters, p => p.Name == parameterName);
            if (index < 0)
            {
                throw new InvalidOperationException(
                    $"No parameter named '{parameterName}' on {call.GetMethodInfo().Name}.");
            }

            return call.GetArguments()[index];
        }
    }
}
