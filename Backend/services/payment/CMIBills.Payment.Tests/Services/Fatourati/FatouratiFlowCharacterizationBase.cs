// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION HARNESS — S0.1 "the AquereurID oracle", FLOW level.
//
// The unit-level files in this folder pin what the mapper / MAC helper / envelope builder do with an
// AquereurID they are HANDED. This harness exists to answer the question they cannot: for each real
// entry point on PaymentsAppService, WHERE does that AquereurID come from?
//
// To make that answerable the harness stands up a small fake MerchantConfiguration/POSAuthentication
// "database" behind the generated gRPC clients:
//
//     Operator "789"  (OperatorActor)         <-- the PDV's real parent
//        └── PDV "PDV001" (PdvActor, ParentActorId = OperatorActor)
//               └── Terminal "TRM-1" (TerminalActor, SerialNumber "SN-1")
//     Operator "987"  (ForeignOperatorActor)  <-- an unrelated merchant, NOT the PDV's parent
//
// Every gRPC stub is a DIRECTORY LOOKUP keyed by what production actually asks for (actor id / code),
// never a constant. So a flow that resolved the wrong actor gets a different operator — or a null and
// a PAYMENT_INVALID_OPERATOR — instead of quietly getting the answer the test wanted.
//
// The outbound side is the real production chain: the capturing IFatouratiApiClient delegates to a real
// FatouratiGetImpayesService, which runs the real FatouratiMacHelper (its secret lookups are recorded)
// and the real FatouratiEnvelopeBuilder, and hands the finished SOAP to a fake connection that records
// it. Only the HTTP hop and the response parse are faked.
//
// Everything here describes CURRENT behaviour. These tests are expected to be GREEN. A red test means
// either a real regression or a deliberate change that must be reviewed and re-recorded — never a
// reason to relax the assertion.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Consts;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Grpc.InBound.Services;
using CMIBills.Payment.HttpCommunications.Fatourati;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Impayes;
using CMIBills.Payment.Localization;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.PaymentModes;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Services.Dtos.Grpc.Form;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.NotificationApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using CMIBills.Payment.Shared;
using CMIBills.Payment.Tests.Services.Payments;
using CMIBills.POSAuthentication;
using CMIBills.Shared.Authorization.Interfaces.ActorContexts;
using CMIBills.Shared.Fatourati;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Security.Claims;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public abstract class FatouratiFlowCharacterizationBase : TerminalKeyedReadCharacterizationBase
    {
        // --- the seeded topology -------------------------------------------------------------------

        /// <summary>Actor id of the operator that really owns <see cref="PdvCode"/>.</summary>
        protected static readonly Guid OperatorActor = Guid.Parse("11111111-1111-1111-1111-111111111111");

        /// <summary>Actor id of a DIFFERENT merchant, deliberately not related to <see cref="PdvCode"/>.</summary>
        protected static readonly Guid ForeignOperatorActor = Guid.Parse("22222222-2222-2222-2222-222222222222");

        protected static readonly Guid PdvActor = Guid.Parse("33333333-3333-3333-3333-333333333333");

        /// <summary>Actor id of a PDV under <see cref="ForeignOperatorActor"/>, for the S1.5 broken-triple tests.</summary>
        protected static readonly Guid OtherPdvActor = Guid.Parse("88888888-8888-8888-8888-888888888888");

        protected const string OtherPdvCode = "PDV002";

        protected static readonly Guid TerminalActor = Guid.Parse("44444444-4444-4444-4444-444444444444");
        protected static readonly Guid BillerRowId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        protected static readonly Guid BillRowId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        protected static readonly Guid FormRowId = Guid.Parse("77777777-7777-7777-7777-777777777777");

        /// <summary>ActorCode of the PDV's parent operator. NEVER supplied by any request in these tests.</summary>
        protected const string ParentOperatorCode = "789";

        /// <summary>ActorCode a client can put in a request body to name someone else's merchant identity.</summary>
        protected const string ForeignOperatorCode = "987";

        protected const string PdvCode = "PDV001";
        protected const string TerminalCode = "TRM-1";
        protected const string SerialNumber = "SN-1";
        protected const string BillerCode = "0001";
        protected const string BillCode = "01";

        /// <summary>The Fatourati secret bound to <see cref="ParentOperatorCode"/> in this fixture.</summary>
        protected const string ParentOperatorSecret = FatouratiCharacterizationData.SecretKey789;

        /// <summary>The Fatourati secret bound to <see cref="ForeignOperatorCode"/> in this fixture.</summary>
        protected const string ForeignOperatorSecret = FatouratiCharacterizationData.SecretKey987;

        // --- the MULTI-MERCHANT topology (Epic 6) ---------------------------------------------------
        //
        // NOT seeded by default: the directory above stays exactly what Epics 0 and 1 recorded, so every
        // existing test still runs against a fleet that is entirely Standalone. A test that wants boxes
        // calls GivenMultiMerchantTopology(), which adds two hosts and one merchant standing on each:
        //
        //   HOST-A (box, serial SN-HOST-A, no PDV)          HOST-B (box, serial SN-HOST-B, no PDV)
        //      ├── HOSTED-A1  PDV001 -> operator "789"      └── HOSTED-B1  PDV002 -> operator "987"
        //      └── HOSTED-A2  PDV002 -> operator "987"
        //
        // HOST-A carries two merchants, which is what the whole feature is for. HOST-B carries a merchant
        // whose operator is ALSO on HOST-A: so when a session for HOST-A is refused HOSTED-B1, the refusal
        // cannot be explained away as "that operator is out of reach" — the caller can reach that operator
        // legitimately through HOSTED-A2. What it cannot reach is another box's row.

        protected static readonly Guid HostATerminal = Guid.Parse("a0000000-0000-4000-8000-00000000000a");
        protected static readonly Guid HostBTerminal = Guid.Parse("b0000000-0000-4000-8000-00000000000b");
        protected static readonly Guid HostedOnATerminal = Guid.Parse("a1000000-0000-4000-8000-000000000001");
        protected static readonly Guid HostedOnA2Terminal = Guid.Parse("a2000000-0000-4000-8000-000000000002");
        protected static readonly Guid HostedOnBTerminal = Guid.Parse("b1000000-0000-4000-8000-000000000001");

        protected const string HostACode = "HOST-A";
        protected const string HostBCode = "HOST-B";
        protected const string HostASerial = "SN-HOST-A";
        protected const string HostBSerial = "SN-HOST-B";

        /// <summary>The first merchant standing on HOST-A. Its PDV is <see cref="PdvCode"/>, operator "789".</summary>
        protected const string HostedOnACode = "HOSTED-A1";

        /// <summary>The second merchant on the SAME box. Its PDV is <see cref="OtherPdvCode"/>, operator "987".</summary>
        protected const string HostedOnA2Code = "HOSTED-A2";

        /// <summary>The merchant standing on HOST-B. Its PDV is <see cref="OtherPdvCode"/>, operator "987".</summary>
        protected const string HostedOnBCode = "HOSTED-B1";

        // --- the fake MerchantConfiguration / POSAuthentication directory ---------------------------

        private readonly Dictionary<string, GetOperatorByCodeResponse> _operatorsByActorId = new();
        private readonly Dictionary<string, GetOperatorByCodeResponse> _operatorsByCode = new();
        private readonly Dictionary<string, GetPdvByCodeResponse> _pdvsByCode = new();
        private readonly Dictionary<string, GetTerminalByCodeResponse> _terminalsByCode = new();

        /// <summary>
        /// The same terminal rows, keyed by id. The multi-merchant serial guard (S6.3) resolves the box a
        /// hosted row stands on with GetTerminalByIdAsync, so the fake directory has to answer that call
        /// too — and answer it from the SAME rows, or the fixture could disagree with itself.
        /// </summary>
        private readonly Dictionary<string, GetTerminalByCodeResponse> _terminalsById = new();

        private readonly Dictionary<string, GetBillerByCodeResponse> _billersByCode = new();
        private readonly Dictionary<string, GetBillByCodeResponse> _billsByCode = new();

        // --- substituted collaborators the flows steer through --------------------------------------

        protected readonly IActorPaymentModeRepository ActorPaymentModeRepository =
            Substitute.For<IActorPaymentModeRepository>();

        protected readonly IActorContextService ActorContextService = Substitute.For<IActorContextService>();
        protected readonly IAggregatorMerchantApiClient AggregatorMerchantClient =
            Substitute.For<IAggregatorMerchantApiClient>();
        protected readonly INotificationApiClient NotificationClient = Substitute.For<INotificationApiClient>();

        // --- the real outbound chain, instrumented --------------------------------------------------

        /// <summary>Every (AquereurID, TypeCanal, ModeID) triplet the production MAC helper looked a secret up by.</summary>
        protected readonly List<SecretKeyLookup> SecretKeyLookups = new();

        /// <summary>Every SOAP envelope the production envelope builder handed to the connection.</summary>
        protected readonly List<string> OutboundSoap = new();

        /// <summary>
        /// Everything the app service logged, rendered. E1/S1.4 makes the mismatch between the deprecated
        /// body field and the derived operator a LOGGED, non-fatal event, so the log is the only place its
        /// occurrence can be observed.
        /// </summary>
        protected readonly List<LoggedLine> AppServiceLogs = new();

        /// <summary>The getImpayes requests the app service handed to the Fatourati client, in order.</summary>
        protected readonly List<GetImpayesRequest> OutboundGetImpayes = new();

        protected FatouratiFlowCharacterizationBase()
        {
            SeedDirectory();
            WireGrpcClients();

            // Both merchants have a key: a flow that signs as the wrong one must fail on the ASSERTION,
            // not on a missing secret.
            _secretsByAquereurId[ParentOperatorCode] = ParentOperatorSecret;
            _secretsByAquereurId[ForeignOperatorCode] = ForeignOperatorSecret;
        }

        private readonly Dictionary<string, string> _secretsByAquereurId = new();

        // -------------------------------------------------------------------------------------------
        // Directory
        // -------------------------------------------------------------------------------------------

        private void SeedDirectory()
        {
            AddOperator(OperatorActor, ParentOperatorCode);
            AddOperator(ForeignOperatorActor, ForeignOperatorCode);

            _pdvsByCode[PdvCode] = PdvResponse(PdvActor, OperatorActor, PdvCode);

            AddTerminal(new GetTerminalByCodeResponse
            {
                Id = TerminalActor.ToString(),
                ActorId = TerminalActor.ToString(),
                PdvId = PdvActor.ToString(),
                ExternalTerminalId = "12345",
                SerialNumber = SerialNumber
            }, TerminalCode);

            _billersByCode[BillerCode] = new GetBillerByCodeResponse
            {
                Id = BillerRowId.ToString(),
                ActorId = Guid.NewGuid().ToString(),
                ActorCode = BillerCode,
                ActorTypeId = Guid.NewGuid().ToString(),
                ParentActorId = OperatorActor.ToString(),
                ContractStartDate = Timestamp.FromDateTime(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                ContractEndDate = Timestamp.FromDateTime(new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            };

            _billsByCode[BillCode] = new GetBillByCodeResponse
            {
                Id = BillRowId.ToString(),
                BillerId = BillerRowId.ToString(),   // must match the biller row id or the PUSH flow rejects it
                Reference = BillCode,
                Name = "Bill " + BillCode,
                IsActive = true,
                SyncDate = Timestamp.FromDateTime(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            };
        }

        private void AddOperator(Guid actorId, string actorCode)
        {
            var response = OperatorResponse(actorId, actorCode);
            _operatorsByActorId[actorId.ToString()] = response;
            _operatorsByCode[actorCode] = response;
        }

        /// <summary>Registers one terminal row under BOTH lookups, so by-code and by-id can never disagree.</summary>
        private void AddTerminal(GetTerminalByCodeResponse terminal, string code)
        {
            _terminalsByCode[code] = terminal;
            _terminalsById[terminal.Id] = terminal;
        }

        // -------------------------------------------------------------------------------------------
        // MULTI-MERCHANT topology (Epic 6). Opt-in — see the field comments above.
        // -------------------------------------------------------------------------------------------

        /// <summary>
        /// Adds two hosts and one hosted terminal on each, on top of the standalone directory. The roles
        /// are expressed the way the real data expresses them (ADR-008) and nothing else:
        /// a Host has a PDV and no parent inverted — no PDV, no parent; a Hosted row has both.
        /// </summary>
        protected void GivenMultiMerchantTopology()
        {
            GivenPdv(OtherPdvCode, OtherPdvActor, ForeignOperatorActor);

            GivenHostTerminal(HostACode, HostATerminal, HostASerial);
            GivenHostTerminal(HostBCode, HostBTerminal, HostBSerial);

            GivenHostedTerminal(HostedOnACode, HostedOnATerminal, PdvActor, HostATerminal);
            GivenHostedTerminal(HostedOnA2Code, HostedOnA2Terminal, OtherPdvActor, HostATerminal);
            GivenHostedTerminal(HostedOnBCode, HostedOnBTerminal, OtherPdvActor, HostBTerminal);
        }

        /// <summary>
        /// A HOST row: a real serial and imprint, NO PDV (it bills for nobody) and no parent.
        /// <c>ExternalTerminalId</c> follows the S3.1 default for a box.
        /// </summary>
        protected void GivenHostTerminal(string code, Guid terminalId, string serialNumber)
        {
            AddTerminal(new GetTerminalByCodeResponse
            {
                Id = terminalId.ToString(),
                ActorId = terminalId.ToString(),
                PdvId = string.Empty,
                ParentTerminalId = string.Empty,
                ExternalTerminalId = "DEV-" + serialNumber,
                SerialNumber = serialNumber
            }, code);
        }

        /// <summary>
        /// A HOSTED row: a PDV, a parent, and an EMPTY serial — which is the whole reason S6.3 exists.
        /// </summary>
        protected void GivenHostedTerminal(string code, Guid terminalId, Guid pdvActorId, Guid hostTerminalId)
        {
            AddTerminal(new GetTerminalByCodeResponse
            {
                Id = terminalId.ToString(),
                ActorId = terminalId.ToString(),
                PdvId = pdvActorId.ToString(),
                ParentTerminalId = hostTerminalId.ToString(),
                ExternalTerminalId = code,
                SerialNumber = string.Empty
            }, code);
        }

        /// <summary>
        /// A SECOND STANDALONE terminal — a PDV, no parent, its own serial. Opt-in, like the rest of
        /// this block: the default directory holds exactly one terminal and every characterization in
        /// this folder was recorded against that.
        ///
        /// <para>
        /// It exists for the horizontal case that the host/hosted topology cannot express: two rows
        /// that are BOTH their own box. Neither has a parent, so every hosted-terminal rule
        /// (S6.1/S6.3) is a no-op between them, and the only thing that can keep one out of the
        /// other's data is a session↔terminal binding.
        /// </para>
        /// </summary>
        protected void GivenStandaloneTerminal(
            string code, Guid terminalId, Guid pdvActorId, string serialNumber, string externalTerminalId)
        {
            AddTerminal(new GetTerminalByCodeResponse
            {
                Id = terminalId.ToString(),
                ActorId = terminalId.ToString(),
                PdvId = pdvActorId.ToString(),
                ParentTerminalId = string.Empty,
                ExternalTerminalId = externalTerminalId,
                SerialNumber = serialNumber
            }, code);
        }

        /// <summary>Re-points a hosted row at another box without touching anything else.</summary>
        protected void GivenTerminalHost(string terminalCode, Guid hostTerminalId)
        {
            _terminalsByCode[terminalCode].ParentTerminalId = hostTerminalId.ToString();
        }

        /// <summary>
        /// Overrides a row's <c>ExternalTerminalId</c>. The topology above gives a hosted row its own CODE
        /// as its external id because that is what the E7 push payload asserts on and it reads well there;
        /// the aggregator's last-token call parses the same field as a <c>long</c>, so a test that goes
        /// through it needs a numeric one. Both lookups share the row object, so this cannot desynchronise
        /// by-code from by-id.
        /// </summary>
        protected void GivenTerminalExternalId(string terminalCode, string externalTerminalId)
        {
            _terminalsByCode[terminalCode].ExternalTerminalId = externalTerminalId;
        }

        /// <summary>
        /// Walks the seeded directory the way the PUSH flow does — PDV code -> ParentActorId -> operator ->
        /// ActorCode — so a test can name the derived operator without hard-coding it next to the assertion.
        /// </summary>
        protected string SeededParentOperatorCodeOf(string pdvCode)
        {
            var pdv = _pdvsByCode[pdvCode];
            return _operatorsByActorId[pdv.ParentActorId].ActorCode;
        }

        /// <summary>
        /// The <c>ExternalTerminalId</c> the directory holds for a terminal, read back the way production
        /// reads it. E7/S7.2 puts this value on the wire as <c>TerminalCode</c>, so a test names it from
        /// the fixture rather than repeating a literal next to the assertion.
        /// </summary>
        protected string SeededExternalTerminalIdOf(string terminalCode)
            => _terminalsByCode[terminalCode].ExternalTerminalId;

        /// <summary>Replaces the terminal row served for <paramref name="code"/> (used by the serial-number guard tests).</summary>
        protected void GivenTerminalSerialNumber(string code, string serialNumber)
        {
            _terminalsByCode[code].SerialNumber = serialNumber;
        }

        /// <summary>
        /// Re-parents a PDV in the fake directory. Nothing else in the request changes — this is the lever
        /// the derivation tests pull to prove the outbound merchant identity follows the PDV's parent.
        /// </summary>
        protected void GivenPdvParentOperator(string pdvCode, Guid parentActorId)
        {
            _pdvsByCode[pdvCode].ParentActorId = parentActorId.ToString();
        }

        /// <summary>
        /// Re-points a terminal at a different PDV in the fake directory, so a request can name a
        /// (terminal, PDV) pair that is not a parent/child pair — the S1.5 inconsistent triple.
        /// </summary>
        protected void GivenTerminalPdv(string terminalCode, Guid pdvActorId)
        {
            _terminalsByCode[terminalCode].PdvId = pdvActorId.ToString();
        }

        /// <summary>Adds a second PDV under <paramref name="parentActorId"/> to the fake directory.</summary>
        protected void GivenPdv(string pdvCode, Guid pdvActorId, Guid parentActorId)
        {
            _pdvsByCode[pdvCode] = PdvResponse(pdvActorId, parentActorId, pdvCode);
        }

        private void WireGrpcClients()
        {
            PosAuthGrpcClient
                .GetTerminalByCodeAsync(Arg.Any<GetTerminalByCodeRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_terminalsByCode, ci.Arg<GetTerminalByCodeRequest>().Code)!));

            // Keyed by id, from the same rows — S6.3 resolves the box behind a hosted row this way.
            PosAuthGrpcClient
                .GetTerminalByIdAsync(Arg.Any<GetTerminalByIdRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_terminalsById, ci.Arg<GetTerminalByIdRequest>().Id)!));

            MerchantConfigGrpcClient
                .GetPdvByCodeAsync(Arg.Any<GetPdvByCodeRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_pdvsByCode, ci.Arg<GetPdvByCodeRequest>().Code)!));

            MerchantConfigGrpcClient
                .GetOperatorByActorIdAsync(Arg.Any<GetOperatorByActorIdRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_operatorsByActorId, ci.Arg<GetOperatorByActorIdRequest>().ActorId)!));

            MerchantConfigGrpcClient
                .GetOperatorByCodeAsync(Arg.Any<GetOperatorByCodeRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_operatorsByCode, ci.Arg<GetOperatorByCodeRequest>().Code)!));

            MerchantConfigGrpcClient
                .GetBillerByCodeAsync(Arg.Any<GetBillerByCodeRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_billersByCode, ci.Arg<GetBillerByCodeRequest>().Code)!));

            MerchantConfigGrpcClient
                .GetBillByCodeAsync(Arg.Any<GetBillByCodeRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(ci => UnaryCall(Lookup(_billsByCode, ci.Arg<GetBillByCodeRequest>().Code)!));

            MerchantConfigGrpcClient
                .GetFormByBillIdAsync(Arg.Any<GetFormByBillIdRequest>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(new GetFormByBillIdResponse { Form = AmountOnlyForm() }));

            MerchantConfigGrpcClient
                .GetAllSystemKeysAsync(Arg.Any<Empty>(), Arg.Any<Metadata>(),
                    Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                .Returns(_ => UnaryCall(new GetAllSystemKeysResponse
                {
                    SystemKeys =
                    {
                        new SystemKeyResponse { Key = SystemKeys.ArticleAmount, DisplayName = "Montant" }
                    }
                }));
        }

        private static TValue? Lookup<TValue>(IReadOnlyDictionary<string, TValue> directory, string key)
            where TValue : class
            => key != null && directory.TryGetValue(key, out var value) ? value : null;

        /// <summary>The single-line declarative form: one active, optional "amount" line bound to the amount system key.</summary>
        private static FormResponse AmountOnlyForm()
        {
            return new FormResponse
            {
                Id = FormRowId.ToString(),
                Name = "declarative",
                Code = "DECL",
                Version = 1,
                IsActive = true,
                ConcurrencyStamp = Guid.NewGuid().ToString("N"),
                FormLines =
                {
                    new FormLineResponse
                    {
                        Id = 1,
                        FormId = FormRowId.ToString(),
                        Name = "amount",
                        Label = "Montant",
                        IsActive = true,
                        IsRequired = false,
                        SystemKey = SystemKeys.ArticleAmount
                    }
                }
            };
        }

        // -------------------------------------------------------------------------------------------
        // Payment mode / method configuration
        // -------------------------------------------------------------------------------------------

        protected void GivenModeEnabled(string modeCode)
        {
            ActorPaymentModeRepository
                .FindModeByCodeAndActorAsync(modeCode, Arg.Any<ActorType>(),
                    Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>())
                .Returns(new PaymentMode(modeCode, isActive: true));
        }

        protected void GivenMethodEnabled(string methodCode, PaymentFlowType flowType)
        {
            ActorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(methodCode, Arg.Any<ActorType>(),
                    Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), flowType)
                .Returns(NewPaymentMethod(methodCode));
        }

        // -------------------------------------------------------------------------------------------
        // Caller identity — the conditional-auth enforcer is the REAL one, resolved from the container
        // -------------------------------------------------------------------------------------------

        /// <summary>
        /// A principal that satisfies both legs of <c>AuthRequirementEnforcer</c> for the seeded terminal:
        /// a user identity and a live terminal session bound to <see cref="TerminalActor"/>.
        /// </summary>
        protected static ClaimsPrincipal AuthenticatedTerminalOperator(Guid? terminalActorId = null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(
                new[]
                {
                    new Claim("clientType", "ClassicPOS"),
                    new Claim("user_id", "6b1a1e2c-0000-4000-8000-000000000001"),
                    new Claim(CMIBills.Authentication.POS.Authentication.POSClaimTypes.TerminalId,
                        (terminalActorId ?? TerminalActor).ToString())
                },
                "Test"));
        }

        protected IDisposable AsCaller(ClaimsPrincipal principal) =>
            ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(principal);

        // -------------------------------------------------------------------------------------------
        // The service under test
        // -------------------------------------------------------------------------------------------

        protected PaymentsAppService CreateFlowSut()
        {
            var objectMapper = ServiceProvider.GetRequiredService<IObjectMapper>();

            var posAuthService = new POSAuthenticationService(
                PosAuthGrpcClient, NullLogger<POSAuthenticationService>.Instance, objectMapper);

            var merchantConfigService = new MerchantConfigService(
                MerchantConfigGrpcClient, NullLogger<MerchantConfigService>.Instance, objectMapper);

            var sut = new PaymentsAppService(
                ServiceProvider.GetRequiredService<IPaymentRepository>(),
                ServiceProvider.GetRequiredService<PaymentManager>(),
                ServiceProvider.GetRequiredService<IDistributedCache<PaymentDownloadTokenCacheItem, string>>(),
                NotificationClient,
                Fatourati,
                ActorPaymentMethodRepository,
                posAuthService,
                new RecordingLogger<PaymentsAppService>(AppServiceLogs),
                CurrentUser,
                ServiceProvider.GetRequiredService<PaymentValidation>(),
                merchantConfigService,
                AggregatorFatouratiClient,
                Substitute.For<IPaymentProcessingService>(),
                AggregatorMerchantClient,
                ActorContextService,
                ActorPaymentModeRepository,
                Substitute.For<IFatouratiStatusApiClient>(),
                Substitute.For<IReceiptsAppService>(),
                ServiceProvider.GetRequiredService<IDistributedEventBus>(),
                ScopeResolver,
                // The DB-driven Fatourati timeout. Stubbed to resolve NOTHING so these
                // characterization harnesses keep exercising the appsettings fallback — i.e. exactly
                // the behaviour they recorded before the timeout was wired up. The resolution itself
                // has its own tests in FatouratiTimeoutResolutionTests.
                TimeoutConfigManagerForSut);

            sut.LazyServiceProvider = ServiceProvider.GetRequiredService<IAbpLazyServiceProvider>();
            return sut;
        }

        // -------------------------------------------------------------------------------------------
        // The outbound Fatourati chain: real MAC helper + real envelope builder, faked HTTP hop
        // -------------------------------------------------------------------------------------------

        private CapturingFatouratiApiClient? _fatourati;

        protected CapturingFatouratiApiClient Fatourati => _fatourati ??= BuildFatouratiClient();

        private CapturingFatouratiApiClient BuildFatouratiClient()
        {
            var connection = Substitute.For<IFatouratiConnection>();
            connection
                .PostSoapAsync(Arg.Any<string>(), Arg.Any<int?>())
                .Returns(ci =>
                {
                    OutboundSoap.Add(ci.ArgAt<string>(0));
                    return "<response/>";
                });

            // The parser has its own characterization tests; here it only has to let the flow continue.
            var parser = Substitute.For<IFatouratiParser>();
            parser.ParseGetImpayes(Arg.Any<string>()).Returns(_ => new GetImpayesResponse
            {
                CodeRetour = PaymentConsts.FatouratiSuccessCode,
                Msg = "OK",
                RefTxFatourati = "FAT-REF-1",
                MontantTotalTTC = 200m,
                NbreCreances = 0,
                CodeDevise = "504",
                ImpayesParams = new List<ImpayeParam>(),
                GlobalParams = new List<GlobalParam>()
            });

            var localizer = Substitute.For<IStringLocalizer<PaymentResource>>();
            localizer[Arg.Any<string>()]
                .Returns(ci => new LocalizedString(ci.ArgAt<string>(0), ci.ArgAt<string>(0)));
            localizer[Arg.Any<string>(), Arg.Any<object[]>()]
                .Returns(ci => new LocalizedString(ci.ArgAt<string>(0), ci.ArgAt<string>(0)));

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RemoteServices:FatouratiService:IsMockEnabled"] = "false",
                    ["RemoteServices:FatouratiService:BaseUrl"] = "http://fatourati.invalid/soap"
                })
                .Build();

            var getImpayes = new FatouratiGetImpayesService(
                connection,
                new FatouratiEnvelopeBuilder(),
                parser,
                new FatouratiMacHelper(
                    new RecordingSecretKeyResolver(_secretsByAquereurId, SecretKeyLookups),
                    NullLogger<FatouratiMacHelper>.Instance),
                configuration,
                NullLogger<FatouratiGetImpayesService>.Instance,
                localizer);

            return new CapturingFatouratiApiClient(getImpayes, OutboundGetImpayes);
        }

        /// <summary>One (AquereurID, TypeCanal, ModeID) secret lookup performed by the production MAC helper.</summary>
        protected sealed record SecretKeyLookup(string? AquereurId, string? TypeCanal, string? ModeId);

        /// <summary>One rendered log line the app service emitted.</summary>
        protected sealed record LoggedLine(Microsoft.Extensions.Logging.LogLevel Level, string Message);

        /// <summary>
        /// The app service's logger, recording the RENDERED message so an assertion can name the values
        /// that were logged rather than the template that logged them.
        /// </summary>
        private sealed class RecordingLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
        {
            private readonly List<LoggedLine> _lines;

            public RecordingLogger(List<LoggedLine> lines) => _lines = lines;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

            public void Log<TState>(
                Microsoft.Extensions.Logging.LogLevel logLevel,
                Microsoft.Extensions.Logging.EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                _lines.Add(new LoggedLine(logLevel, formatter(state, exception)));
            }
        }

        private sealed class RecordingSecretKeyResolver : IFatouratiSecretKeyResolver
        {
            private readonly IReadOnlyDictionary<string, string> _secrets;
            private readonly List<SecretKeyLookup> _lookups;

            public RecordingSecretKeyResolver(IReadOnlyDictionary<string, string> secrets, List<SecretKeyLookup> lookups)
            {
                _secrets = secrets;
                _lookups = lookups;
            }

            public Task<string> ResolveAsync(
                string aquereurID, string typeCanal, string modeID, CancellationToken cancellationToken = default)
            {
                _lookups.Add(new SecretKeyLookup(aquereurID, typeCanal, modeID));

                if (aquereurID == null || !_secrets.TryGetValue(aquereurID, out var secret))
                {
                    // Mirrors the production fail-closed behaviour for an unknown merchant triplet.
                    throw new BusinessException(code: "FATOURATI_SECRET_KEY_NOT_FOUND")
                        .WithData("AquereurID", aquereurID)
                        .WithData("TypeCanal", typeCanal)
                        .WithData("ModeID", modeID);
                }

                return Task.FromResult(secret);
            }

            public Task InvalidateAsync(string aquereurID, string typeCanal, string modeID)
                => Task.CompletedTask;
        }

        /// <summary>
        /// The seam the app service sees. Records the request object production built, then runs the REAL
        /// FatouratiGetImpayesService over it so the MAC and the SOAP envelope are produced by production code.
        /// </summary>
        protected sealed class CapturingFatouratiApiClient : IFatouratiApiClient
        {
            private readonly IFatouratiGetImpayesService _getImpayes;
            private readonly List<GetImpayesRequest> _requests;

            public CapturingFatouratiApiClient(IFatouratiGetImpayesService getImpayes, List<GetImpayesRequest> requests)
            {
                _getImpayes = getImpayes;
                _requests = requests;
            }

            public IReadOnlyList<GetImpayesRequest> Requests => _requests;

            /// <summary>
            /// The <c>timeoutSeconds</c> handed to each outbound call. Captured so the DB-driven
            /// timeout can be asserted where it actually lands, rather than where it is resolved.
            /// </summary>
            public List<int?> Timeouts { get; } = new List<int?>();

            public int? LastTimeout => Timeouts.Count > 0
                ? Timeouts[^1]
                : throw new InvalidOperationException("The flow never called Fatourati.");

            public GetImpayesRequest LastRequest => _requests.Count > 0
                ? _requests[^1]
                : throw new InvalidOperationException("The flow never called Fatourati.");

            public Task<GetImpayesResponse> GetPaymentDetailsAsync(GetImpayesRequest request, int? timeoutSeconds = null)
            {
                _requests.Add(request);
                Timeouts.Add(timeoutSeconds);
                return _getImpayes.ExecuteAsync(request, timeoutSeconds);
            }

            public Task<SetConfirmationResponse> SetConfirmationAsync(
                SetConfirmationRequest request, int? timeoutSeconds = null)
                => throw new NotSupportedException("Confirmation is out of scope for the AquereurID flow harness.");

            public Task<SetAnnulationResponse> SetAnnulationAsync(
                SetAnnulationRequest request, int? timeoutSeconds = null)
                => throw new NotSupportedException("Annulation is out of scope for the AquereurID flow harness.");
        }

        // -------------------------------------------------------------------------------------------
        // Request builders
        // -------------------------------------------------------------------------------------------


        /// <summary>
        /// The operator code that genuinely owns a PDV in this fixture. PdvCode hangs off
        /// <see cref="ParentOperatorCode"/> and OtherPdvCode off <see cref="ForeignOperatorCode"/> -
        /// "foreign" names the relationship to PdvCode, not a bad value in itself.
        /// </summary>
        protected static string OwningOperatorCodeFor(string pdvCode)
            => pdvCode == OtherPdvCode ? ForeignOperatorCode : ParentOperatorCode;

        protected static InitiatePaymentDto NewInitiateRequest(
            // DEFAULTS TO THE OPERATOR THAT ACTUALLY OWNS pdvCode.
            //
            // This used to default to ForeignOperatorCode, which is only "foreign" relative to
            // PdvCode: OtherPdvCode's parent operator IS "987". So the old default produced a
            // well-formed request for one PDV and a mismatched one for the other, and once the
            // node started REFUSING mismatches that made sixteen tests fail for a reason none of
            // them is about - derivation, re-parenting, audit attribution, multi-merchant binding.
            //
            // Null here means "whatever is correct for this pdvCode". A test that wants a
            // MISMATCH passes one explicitly, which is now the only way to get one.
            string merchantCode = null,
            string serialNumber = SerialNumber,
            string paymentMethod = PaymentMethodCodes.CARD,
            string terminalCode = TerminalCode,
            string pdvCode = PdvCode)
        {
            merchantCode ??= OwningOperatorCodeFor(pdvCode);

            return new InitiatePaymentDto
            {
                MerchantCode = merchantCode,
                Store = "STORE001",
                PdvCode = pdvCode,
                TerminalId = terminalCode,
                CashierId = "C1",
                TokenRef = "TOK-1",
                QrCode = ValidQrCode,
                TotalAmount = 200m,
                Currency = "504",
                SerialNumber = serialNumber,
                PaymentMethod = paymentMethod,
                PaymentMode = PaymentModeCodes.TPE_PUSH,
                OrderId = "O1",
                CreancierId = BillerCode,
                CreanceId = BillCode
            };
        }

        protected static GetFatouratiImpayesRequest NewImpayesRequest(
            // DEFAULTS TO THE OPERATOR THAT ACTUALLY OWNS pdvCode.
            //
            // This used to default to ForeignOperatorCode, which is only "foreign" relative to
            // PdvCode: OtherPdvCode's parent operator IS "987". So the old default produced a
            // well-formed request for one PDV and a mismatched one for the other, and once the
            // node started REFUSING mismatches that made sixteen tests fail for a reason none of
            // them is about - derivation, re-parenting, audit attribution, multi-merchant binding.
            //
            // Null here means "whatever is correct for this pdvCode". A test that wants a
            // MISMATCH passes one explicitly, which is now the only way to get one.
            string operatorCode = null,
            string terminalCode = TerminalCode,
            string pdvCode = PdvCode)
        {
            operatorCode ??= OwningOperatorCodeFor(pdvCode);

            return new GetFatouratiImpayesRequest
            {
                TypeCanal = null,
#pragma warning disable CS0618 // S1.4: the deprecated field is set on purpose — the flow must ignore it
                OperatorCode = operatorCode,
#pragma warning restore CS0618
                PaymentMode = PaymentMethodCodes.CARD,
                TerminalCode = terminalCode,
                BillerCode = BillerCode,
                BillCode = BillCode,
                PdvCode = pdvCode,
                CreancierVals = new List<CreancierVal>
                {
                    new CreancierVal { NomChamp = "token", ValeurChamp = "TOK-1" }
                },
                Params = new List<Param>()
            };
        }

        protected static CreatePaymentRequest NewCreateRequest(
            // DEFAULTS TO THE OPERATOR THAT ACTUALLY OWNS pdvCode.
            //
            // This used to default to ForeignOperatorCode, which is only "foreign" relative to
            // PdvCode: OtherPdvCode's parent operator IS "987". So the old default produced a
            // well-formed request for one PDV and a mismatched one for the other, and once the
            // node started REFUSING mismatches that made sixteen tests fail for a reason none of
            // them is about - derivation, re-parenting, audit attribution, multi-merchant binding.
            //
            // Null here means "whatever is correct for this pdvCode". A test that wants a
            // MISMATCH passes one explicitly, which is now the only way to get one.
            string operatorCode = null,
            string terminalCode = TerminalCode,
            string pdvCode = PdvCode)
        {
            operatorCode ??= OwningOperatorCodeFor(pdvCode);

            return new CreatePaymentRequest
            {
                TypeCanal = PaymentConsts.DefaultPaymentChannel,
#pragma warning disable CS0618 // S1.4: the deprecated field is set on purpose — the flow must ignore it
                OperatorCode = operatorCode,
#pragma warning restore CS0618
                PaymentMode = PaymentMethodCodes.CARD,
                TerminalCode = terminalCode,
                BillerCode = BillerCode,
                BillCode = BillCode,
                PdvCode = pdvCode,
                RefTxFatourati = "FAT-REF-1",
                TotalAmountTTC = 200m,
                CodeDevise = "504",
                TokenRef = "TOK-1",
                OrderId = "O1",
                IsTotal = true,
                Params = new List<Param>(),
                Articles = new List<ImpayeParam>
                {
                    new ImpayeParam
                    {
                        IdArticle = "ART-1",
                        Description = "Article 1",
                        DateFacture = "20240701",
                        PrixTTC = 200m,
                        TypeArticle = 0
                    }
                }
            };
        }

        protected static DeclarePaymentRequest NewDeclareRequest(
            // DEFAULTS TO THE OPERATOR THAT ACTUALLY OWNS pdvCode.
            //
            // This used to default to ForeignOperatorCode, which is only "foreign" relative to
            // PdvCode: OtherPdvCode's parent operator IS "987". So the old default produced a
            // well-formed request for one PDV and a mismatched one for the other, and once the
            // node started REFUSING mismatches that made sixteen tests fail for a reason none of
            // them is about - derivation, re-parenting, audit attribution, multi-merchant binding.
            //
            // Null here means "whatever is correct for this pdvCode". A test that wants a
            // MISMATCH passes one explicitly, which is now the only way to get one.
            string operatorCode = null,
            string terminalCode = TerminalCode,
            string pdvCode = PdvCode)
        {
            operatorCode ??= OwningOperatorCodeFor(pdvCode);

            return new DeclarePaymentRequest
            {
                TypeCanal = PaymentConsts.DefaultPaymentChannel,
#pragma warning disable CS0618 // S1.4: the deprecated field is set on purpose — the flow must ignore it
                OperatorCode = operatorCode,
#pragma warning restore CS0618
                PaymentMode = PaymentMethodCodes.CARD,
                TerminalCode = terminalCode,
                BillerCode = BillerCode,
                BillCode = BillCode,
                PdvCode = pdvCode,
                FormValues = new List<FormValueDto>
                {
                    new FormValueDto { Name = "amount", Value = "200" }
                }
            };
        }

        protected void GivenAggregatorIssuesToken(string tokenRef = "TOK-DECL-1")
        {
            AggregatorMerchantClient
                .GeneratePaymentTokenAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<GenerateTokenRequestDto>())
                .Returns(new GenerateTokenResponseDto
                {
                    OrderId = "O-DECL-1",
                    TokenRef = tokenRef,
                    QrCode = ValidQrCode,
                    Status = "OK",
                    ExtraData = new List<ExtraDataDto>()
                });
        }
    }
}
