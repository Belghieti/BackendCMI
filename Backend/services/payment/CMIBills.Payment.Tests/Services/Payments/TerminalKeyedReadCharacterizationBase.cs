// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION HARNESS (history and terminal-keyed reads).
//
// Everything in this file and in the S0.5 *CharacterizationTests classes describes the behaviour
// of the CURRENT code. These tests are expected to be GREEN. A red test here means either a real
// regression, or a deliberate behaviour change that must be reviewed and the characterization
// re-recorded — it does NOT mean the test should be "fixed" to match the new behaviour silently.
//
// Why the service under test is constructed by hand instead of resolved from the container:
// PaymentsAppService takes 20 constructor dependencies, two of which (POSAuthenticationService and
// MerchantConfigService) are CONCRETE ApplicationService classes with NON-VIRTUAL methods, so they
// cannot be substituted. They are therefore built for real on top of substituted gRPC clients
// (the generated *PublicClient types do have virtual methods and a protected parameterless ctor).
// The gRPC clients themselves are registered only in CMIBillsPaymentModule.ConfigureServices, which
// the test module deliberately does not run, so PaymentsAppService is not resolvable from DI at all.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Data.TimeoutConfigs;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Grpc.InBound.Services;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Services.Authorization;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.NotificationApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using CMIBills.POSAuthentication;
using CMIBills.Shared.Authorization.Interfaces.ActorContexts;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Users;

namespace CMIBills.Payment.Tests.Services.Payments
{
    /// <summary>
    /// Shared harness for the S0.5 characterization tests. Supplies a hand-built
    /// <see cref="PaymentsAppService"/> whose repository / manager / validation / object-mapper are the
    /// REAL ones (backed by the in-memory SQLite database), and whose outbound collaborators are
    /// substitutes so a test can pin exactly what the service does with what it is given.
    /// </summary>
    public abstract class TerminalKeyedReadCharacterizationBase : PaymentIntegrationTestBase
    {

        /// <summary>
        /// A <see cref="TimeoutConfigManager"/> that resolves NOTHING, so the app service falls back to
        /// the appsettings timeout.
        ///
        /// <para>
        /// Every characterization harness wants the behaviour that was recorded BEFORE the DB-driven
        /// timeout was connected, and that behaviour is "no config resolved, use appsettings". Stubbing
        /// it explicitly is better than letting a null dependency throw into the app service's
        /// fail-soft catch: same outcome, but stated on purpose rather than reached by accident.
        /// </para>
        /// </summary>
        private TimeoutConfigManager _timeoutConfigManagerForSut;

        /// <summary>
        /// The <see cref="TimeoutConfigManager"/> handed to the app service. Defaults to one that
        /// resolves nothing (appsettings fallback = pre-change behaviour); a test that cares about the
        /// DB-driven timeout assigns its own before building the subject.
        /// </summary>
        protected TimeoutConfigManager TimeoutConfigManagerForSut
        {
            get => _timeoutConfigManagerForSut ??= TimeoutConfigManagerThatResolvesNothing();
            set => _timeoutConfigManagerForSut = value;
        }

        /// <summary>Resolves the given seconds for any actor, so the value can be traced to the wire.</summary>
        protected static TimeoutConfigManager TimeoutConfigManagerResolving(int syncTimeoutSeconds)
        {
            var manager = NewTimeoutConfigManagerSubstitute();

            manager.ResolveAsync(Arg.Any<ActorType?>(), Arg.Any<Guid?>())
                .Returns(Task.FromResult(NewTimeoutConfig(syncTimeoutSeconds)));

            return manager;
        }

        /// <summary>
        /// A <see cref="TimeoutConfig"/> carrying the given timeout — including values the constructor
        /// refuses.
        ///
        /// <para>
        /// <c>SetSyncSettings</c> calls <c>Check.Positive</c>, so a non-positive timeout cannot be
        /// built through the domain API. It CAN still exist on a loaded entity, because EF materialises
        /// rows by writing the properties directly and never runs that constructor — so a hand-edited
        /// or badly-seeded <c>TimeoutConfigs</c> row of 0 arrives in the application exactly like this.
        /// Forcing the property reproduces that reachable state instead of pretending it is impossible.
        /// </para>
        /// </summary>
        private static TimeoutConfig NewTimeoutConfig(int syncTimeoutSeconds)
        {
            var config = new TimeoutConfig(
                id: Guid.NewGuid(), code: "TEST", syncTimeoutSeconds: 30,
                syncRetriesNumber: 3, syncRetryDelayMs: 1000, asyncEnabled: false,
                asyncStepDelaysJson: "[]", maxSyncConsultationRetries: 1, isEnabled: true,
                actorType: null, actorId: null, isDefault: true);

            if (syncTimeoutSeconds != 30)
            {
                typeof(TimeoutConfig)
                    .GetProperty(nameof(TimeoutConfig.SyncTimeoutSeconds))!
                    .SetValue(config, syncTimeoutSeconds);
            }

            return config;
        }

        /// <summary>Throws on resolve, so the app service's fail-soft catch can be proven.</summary>
        protected static TimeoutConfigManager TimeoutConfigManagerThatThrows()
        {
            var manager = NewTimeoutConfigManagerSubstitute();

            manager.ResolveAsync(Arg.Any<ActorType?>(), Arg.Any<Guid?>())
                .Returns<Task<TimeoutConfig>>(_ => throw new InvalidOperationException("no default row"));

            return manager;
        }

        private static TimeoutConfigManager NewTimeoutConfigManagerSubstitute()
            => Substitute.For<TimeoutConfigManager>(
                Substitute.For<ITimeoutConfigRepository>(),
                Substitute.For<IDistributedCache<TimeoutConfigCacheItem>>(),
                Substitute.For<IObjectMapper>());

        protected static TimeoutConfigManager TimeoutConfigManagerThatResolvesNothing()
        {
            var manager = Substitute.For<TimeoutConfigManager>(
                Substitute.For<ITimeoutConfigRepository>(),
                Substitute.For<IDistributedCache<TimeoutConfigCacheItem>>(),
                Substitute.For<IObjectMapper>());

            manager.ResolveAsync(Arg.Any<ActorType?>(), Arg.Any<Guid?>())
                .Returns(Task.FromResult<TimeoutConfig>(null));

            return manager;
        }
        protected const string TerminalIdClaimType = "terminal_id";

        /// <summary>A QR that survives PaymentValidation.ValidateQrCode (data URI + decodable base64).</summary>
        protected const string ValidQrCode = "data:image/png;base64,iVBORw0KGgo=";

        // --- substituted collaborators (assert on these / drive the service through them) ----------
        protected readonly ICurrentUser CurrentUser = Substitute.For<ICurrentUser>();
        protected readonly IAggregatorFatouratiApiClient AggregatorFatouratiClient = Substitute.For<IAggregatorFatouratiApiClient>();
        protected readonly IFatouratiApiClient FatouratiClient = Substitute.For<IFatouratiApiClient>();
        protected readonly IActorPaymentMethodRepository ActorPaymentMethodRepository = Substitute.For<IActorPaymentMethodRepository>();
        protected readonly IAccessibleActorScopeResolver ScopeResolver = Substitute.For<IAccessibleActorScopeResolver>();
        protected readonly POSAuthenticationPublic.POSAuthenticationPublicClient PosAuthGrpcClient =
            Substitute.For<POSAuthenticationPublic.POSAuthenticationPublicClient>();
        protected readonly MerchantConfigPublic.MerchantConfigPublicClient MerchantConfigGrpcClient =
            Substitute.For<MerchantConfigPublic.MerchantConfigPublicClient>();

        protected TerminalKeyedReadCharacterizationBase()
        {
            // MULTI-MERCHANT (E8/S8.1). The default caller is a STANDALONE terminal, so its "box" is
            // exactly itself — the shape of the entire fleet today and the one every S0.5
            // characterization in this folder was recorded against. Without this the substitute would
            // answer with an empty set, which the repository reads as "no terminal predicate" and would
            // make the history characterizations pass or fail for reasons unrelated to what they assert.
            // A test that models a real box overrides it (see MultiMerchantHistoryScopeTests).
            ScopeResolver
                .ResolveBoxTerminalIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(call => (IReadOnlyCollection<Guid>)new[] { call.Arg<Guid>() });

            // D8. The F-17 scope guard now runs on GetPaymentDetailsAsync as well as
            // GetPaymentByReferenceAsync, so every test in this hierarchy consults the resolver. The
            // default answers "see everything", which makes the guard a no-op and leaves each test
            // measuring what it was written to measure; a test for which SCOPE is the variable states it
            // with GivenScope. Without a default the substitute would return a null ActorScope — the
            // guard would throw NullReferenceException and every unrelated test would fail for a reason
            // that has nothing to do with what it asserts.
            GivenScope(ActorScope.Unrestricted);
        }

        /// <summary>Sets the actor scope <see cref="IAccessibleActorScopeResolver"/> reports for the caller.</summary>
        protected void GivenScope(ActorScope scope) =>
            ScopeResolver.ResolveForCurrentCallerAsync(Arg.Any<CancellationToken>()).Returns(scope);

        /// <summary>Sets (or clears, when <paramref name="value"/> is null) the terminal_id claim ICurrentUser reports.</summary>
        protected void GiveCallerTerminalClaim(string? value)
        {
            CurrentUser.FindClaim(TerminalIdClaimType)
                .Returns(value == null ? null : new Claim(TerminalIdClaimType, value));
        }

        protected void GiveCallerTerminalClaim(Guid value) => GiveCallerTerminalClaim(value.ToString());

        protected PaymentsAppService CreateSut()
        {
            var posAuthService = new POSAuthenticationService(
                PosAuthGrpcClient,
                NullLogger<POSAuthenticationService>.Instance,
                ServiceProvider.GetRequiredService<IObjectMapper>());

            var merchantConfigService = new MerchantConfigService(
                MerchantConfigGrpcClient,
                NullLogger<MerchantConfigService>.Instance,
                ServiceProvider.GetRequiredService<IObjectMapper>());

            var sut = new PaymentsAppService(
                ServiceProvider.GetRequiredService<IPaymentRepository>(),
                ServiceProvider.GetRequiredService<PaymentManager>(),
                ServiceProvider.GetRequiredService<IDistributedCache<PaymentDownloadTokenCacheItem, string>>(),
                Substitute.For<INotificationApiClient>(),
                FatouratiClient,
                ActorPaymentMethodRepository,
                posAuthService,
                NullLogger<PaymentsAppService>.Instance,
                CurrentUser,
                ServiceProvider.GetRequiredService<PaymentValidation>(),
                merchantConfigService,
                AggregatorFatouratiClient,
                Substitute.For<IPaymentProcessingService>(),
                Substitute.For<IAggregatorMerchantApiClient>(),
                Substitute.For<IActorContextService>(),
                Substitute.For<IActorPaymentModeRepository>(),
                Substitute.For<IFatouratiStatusApiClient>(),
                Substitute.For<IReceiptsAppService>(),
                ServiceProvider.GetRequiredService<IDistributedEventBus>(),
                ScopeResolver,
                // The DB-driven Fatourati timeout. Stubbed to resolve NOTHING so these
                // characterization harnesses keep exercising the appsettings fallback — i.e. exactly
                // the behaviour they recorded before the timeout was wired up. The resolution itself
                // has its own tests in FatouratiTimeoutResolutionTests.
                TimeoutConfigManagerForSut);

            // ApplicationService resolves ObjectMapper / L / GuidGenerator through property injection.
            sut.LazyServiceProvider = ServiceProvider.GetRequiredService<IAbpLazyServiceProvider>();
            return sut;
        }

        // --- seeding / reading helpers ------------------------------------------------------------

        protected Task InsertPaymentAsync(Payment.Payments.Payment payment) =>
            WithUnitOfWorkAsync(async () =>
                await ServiceProvider.GetRequiredService<IPaymentRepository>().InsertAsync(payment, autoSave: true));

        protected Task<Payment.Payments.Payment> ReadPaymentAsync(Guid id) =>
            WithUnitOfWorkAsync(() => ServiceProvider.GetRequiredService<IPaymentRepository>().GetAsync(id));

        protected Task<Payment.Payments.Payment?> FindPaymentByReferenceAsync(string reference) =>
            WithUnitOfWorkAsync<Payment.Payments.Payment?>(async () =>
                await ServiceProvider.GetRequiredService<IPaymentRepository>().FindByReferenceAsync(reference));

        protected Task<long> CountPaymentsAsync() =>
            WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IRepository<Payment.Payments.Payment, Guid>>().GetCountAsync());

        /// <summary>
        /// Resolves a PaymentResource key exactly the way the app service's <c>L[...]</c> does inside the
        /// test host. The PaymentResource is not registered by PaymentTestsModule, so this returns the
        /// literal key — which is precisely why the assertions below pin exception CODES, and use this
        /// helper only to compare one thrown message against another.
        /// </summary>
        protected string Localized(string key) =>
            ServiceProvider.GetRequiredService<IStringLocalizerFactory>()
                .Create(typeof(CMIBills.Payment.Localization.PaymentResource))[key];

        /// <summary>
        /// A payment shaped like the ones the TPE flow writes. Only the fields S0.5 asserts on are
        /// parameterised; everything else is a fixed, recognisable literal.
        /// </summary>
        protected static Payment.Payments.Payment NewPayment(
            string reference,
            Guid? terminalId,
            PaymentStatus status = PaymentStatus.Completed,
            decimal totalAmount = 1000m,
            string? paymentMethod = PaymentMethodCodes.FATOURATI,
            string? externalRef = "FAT-REF-1",
            string terminalRef = "TERM001",
            string pdvCode = "PDV001",
            string operatorCode = "OP001",
            string merchantCode = "MERCH001",
            string serialNumber = "SN-1",
            Guid? id = null)
        {
            return new Payment.Payments.Payment(
                id: id ?? Guid.NewGuid(),
                reference: reference,
                totalAmount: totalAmount,
                externalRef: externalRef,
                paymentStatus: status,
                currency: "504",
                paymentMethod: paymentMethod,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                transactionRef: "TOK-1",
                terminalRef: terminalRef,
                terminalId: terminalId,
                store: "STORE001",
                pdvCode: pdvCode,
                cashierId: "C1",
                qrCode: ValidQrCode,
                serialNumber: serialNumber,
                orderId: "O1",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                paymentChannel: PaymentConsts.DefaultPaymentChannel,
                operatorCode: operatorCode,
                merchantCode: merchantCode);
        }

        protected static PaymentMethod NewPaymentMethod(string code) =>
            new(Guid.NewGuid(), "Method " + code, code, "desc", "provider", true, 0m, 100000m, 0m,
                "504", "", "", "", false, 1, "");

        // --- gRPC plumbing ------------------------------------------------------------------------

        protected static AsyncUnaryCall<T> UnaryCall<T>(T response) =>
            new(Task.FromResult(response),
                Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess,
                () => new Metadata(),
                () => { });

        protected void GivenTerminal(GetTerminalByCodeResponse response)
        {
            PosAuthGrpcClient
                .GetTerminalByIdAsync(Arg.Any<GetTerminalByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(response));
        }

        protected void GivenPdvById(GetPdvByCodeResponse? response)
        {
            MerchantConfigGrpcClient
                .GetPdvByIdAsync(Arg.Any<GetPdvByIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(response!));
        }

        protected void GivenPdvByCode(GetPdvByCodeResponse? response)
        {
            MerchantConfigGrpcClient
                .GetPdvByCodeAsync(Arg.Any<GetPdvByCodeRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(response!));
        }

        protected void GivenOperatorByActorId(GetOperatorByCodeResponse? response)
        {
            MerchantConfigGrpcClient
                .GetOperatorByActorIdAsync(Arg.Any<GetOperatorByActorIdRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(response!));
        }

        protected void GivenOperatorByCode(GetOperatorByCodeResponse? response)
        {
            MerchantConfigGrpcClient
                .GetOperatorByCodeAsync(Arg.Any<GetOperatorByCodeRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(response!));
        }

        protected void GivenBillerByCode(GetBillerByCodeResponse? response)
        {
            MerchantConfigGrpcClient
                .GetBillerByCodeAsync(Arg.Any<GetBillerByCodeRequest>(), Arg.Any<Metadata>(), Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(response!));
        }

        protected static GetTerminalByCodeResponse TerminalResponse(
            Guid terminalId,
            string pdvId,
            string externalTerminalId = "12345",
            string serialNumber = "SN-1")
        {
            return new GetTerminalByCodeResponse
            {
                Id = terminalId.ToString(),
                ActorId = terminalId.ToString(),
                PdvId = pdvId,
                ExternalTerminalId = externalTerminalId,
                SerialNumber = serialNumber
            };
        }

        protected static GetPdvByCodeResponse PdvResponse(Guid pdvActorId, Guid parentActorId, string actorCode = "PDV001")
        {
            return new GetPdvByCodeResponse
            {
                Id = Guid.NewGuid().ToString(),
                ActorId = pdvActorId.ToString(),
                ActorCode = actorCode,
                ParentActorId = parentActorId.ToString()
            };
        }

        protected static GetOperatorByCodeResponse OperatorResponse(Guid operatorActorId, string actorCode = "OP001")
        {
            return new GetOperatorByCodeResponse
            {
                Id = Guid.NewGuid().ToString(),
                ActorId = operatorActorId.ToString(),
                ActorCode = actorCode,
                ActorTypeId = Guid.NewGuid().ToString(),
                OperatorTypeId = Guid.NewGuid().ToString(),
                ParentCompanyId = Guid.NewGuid().ToString(),
                LicenseExpiryDate = Timestamp.FromDateTime(new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            };
        }

        protected static GetBillerByCodeResponse BillerResponse(string actorCode = "CRED001")
        {
            return new GetBillerByCodeResponse
            {
                Id = Guid.NewGuid().ToString(),
                ActorId = Guid.NewGuid().ToString(),
                ActorCode = actorCode,
                ActorTypeId = Guid.NewGuid().ToString(),
                ParentActorId = Guid.NewGuid().ToString(),
                ContractStartDate = Timestamp.FromDateTime(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                ContractEndDate = Timestamp.FromDateTime(new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            };
        }

        protected void GivenEnabledPushMethods(params PaymentMethod[] methods)
        {
            ActorPaymentMethodRepository
                .GetEnabledMethodsByActorHierarchyAsync(
                    Arg.Any<CMIBills.Payment.Enums.Actors.ActorType>(),
                    Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(),
                    Arg.Any<PaymentFlowType>())
                .Returns(new List<PaymentMethod>(methods));
        }
    }
}
