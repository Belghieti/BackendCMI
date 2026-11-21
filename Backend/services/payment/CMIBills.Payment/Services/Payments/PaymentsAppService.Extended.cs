using Microsoft.Extensions.Configuration;
using Autofac.Core;
using CMIBills.Payment;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.BackgroundJobs;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Grpc.InBound.Services;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.HttpCommunications.Notification;
using CMIBills.Payment.Localization;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Payments.Validations;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Services.Dtos.Grpc.Biller;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Etos;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Payment.Services.NotificationApiClients;
using CMIBills.Payment.Services.PaymentProcessing;
using CMIBills.Payment.Shared;
using CMIBills.Payment.Validations;
using CMIBills.Authentication.POS.Extensions; // E6: ClaimsPrincipal.GetTerminalId()
using CMIBills.Shared.Authorization.Interfaces.ActorContexts;
using CMIBills.Shared.Payments;
using IdentityModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Localization;
using MiniExcelLibs;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Ocsp;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.DirectoryServices.Protocols;
using System.IO;
using System.Linq;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.ServiceModel.Channels;
using System.Text.Json;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Volo.Abp.Content;
using Volo.Abp.Uow;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Users;
using static CMIBills.Payment.Permissions.PaymentPermissions;

namespace CMIBills.Payment.Payments
{
    public class PaymentsAppService : PaymentsAppServiceBase, IPaymentsAppService
    {
        /// <summary>
        /// Adds the PDV filter to the generated list. Overridden here rather than edited into
        /// <c>PaymentsAppService.cs</c>, which is Suite-generated and would lose the change on the next
        /// regeneration (AGENTS.md §8.2). Everything else is the base body, unchanged.
        ///
        /// <para>
        /// The back office asked for a way to reach a payment's PDV and was told to join through the
        /// terminal. It never had to: <c>Payment.PdvCode</c> has been written on every payment since the
        /// table existed — 4 109 of 4 110 rows on dev — and was simply not exposed. So this is a read
        /// change with no migration and no backfill behind it.
        /// </para>
        /// </summary>
        public override async Task<PagedResultDto<PaymentDto>> GetListAsync(GetPaymentsInput input)
        {
            var totalCount = await _paymentRepository.GetCountAsync(
                input.FilterText, input.Reference, input.ExternalRef, input.PaymentStatus,
                input.TotalAmountMin, input.TotalAmountMax, input.Currency, input.PaymentMethod,
                input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef,
                input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode,
                input.PdvCode);

            var items = await _paymentRepository.GetListAsync(
                input.FilterText, input.Reference, input.ExternalRef, input.PaymentStatus,
                input.TotalAmountMin, input.TotalAmountMax, input.Currency, input.PaymentMethod,
                input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef,
                input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode,
                input.Sorting, input.MaxResultCount, input.SkipCount, input.PdvCode);

            return new PagedResultDto<PaymentDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Payment>, List<PaymentDto>>(items)
            };
        }

        private readonly IActorPaymentMethodRepository _actorPaymentMethodRepository;
        private readonly POSAuthenticationService _posAuthService;
        private readonly MerchantConfigService _merchantConfigService;
        private readonly IFatouratiApiClient _fatouratiClient;
        private readonly INotificationApiClient _notificationClient;
        private readonly ILogger<PaymentsAppService> _logger;
        private readonly ICurrentUser _currentUser;
        private readonly PaymentValidation _paymentValidation;
        private readonly IAggregatorFatouratiApiClient _aggregatorFatouratiApiClient;
        private readonly IAggregatorMerchantApiClient _aggregatorMerchantApiClient;
        private readonly IPaymentProcessingService _paymentProcessingService;
        private readonly IActorContextService _actorContextService;
        private readonly IActorPaymentModeRepository _actorPaymentModeRepository;
        private readonly IFatouratiStatusApiClient _fatouratiStatusClient;
        private readonly IReceiptsAppService _receiptsAppService;
        private readonly IDistributedEventBus _distributedEventBus;
        private readonly CMIBills.Payment.Services.Authorization.IAccessibleActorScopeResolver _scopeResolver;

        /// <summary>
        /// The DB-driven synchronous timeout for outbound Fatourati calls. Resolution is
        /// actor -> actor type -> DEFAULT row, cached, and already used by the retry/async jobs;
        /// the synchronous path never asked for it, so it silently fell back to appsettings.
        /// </summary>
        private readonly CMIBills.Payment.Entities.TimeoutConfigs.TimeoutConfigManager _timeoutConfigManager; // F-17


        //<suite-custom-code-autogenerated>
        public PaymentsAppService(IPaymentRepository paymentRepository, PaymentManager paymentManager, IDistributedCache<PaymentDownloadTokenCacheItem, string> downloadTokenCache, INotificationApiClient notificationApiClient, IFatouratiApiClient fatouratiApiClient, IActorPaymentMethodRepository actorPaymentMethodRepository, CMIBills.Payment.Grpc.InBound.Services.POSAuthenticationService posAuthService, ILogger<PaymentsAppService> logger, ICurrentUser currentUser, PaymentValidation paymentValidation, MerchantConfigService merchantConfigService, IAggregatorFatouratiApiClient aggregatorFatouratiApiClient, IPaymentProcessingService paymentProcessingService,IAggregatorMerchantApiClient aggregatorMerchantApiClient, IActorContextService actorContextService, IActorPaymentModeRepository actorPaymentModeRepository, IFatouratiStatusApiClient fatouratiStatusClient, IReceiptsAppService receiptsAppService, IDistributedEventBus distributedEventBus, CMIBills.Payment.Services.Authorization.IAccessibleActorScopeResolver scopeResolver, CMIBills.Payment.Entities.TimeoutConfigs.TimeoutConfigManager timeoutConfigManager)
            : base(paymentRepository, paymentManager, downloadTokenCache)
        {
            _notificationClient = notificationApiClient;
            _fatouratiClient = fatouratiApiClient;
            _actorPaymentMethodRepository = actorPaymentMethodRepository;
            _posAuthService = posAuthService;
            _logger = logger;
            _currentUser = currentUser;
            _paymentValidation = paymentValidation;
            _merchantConfigService = merchantConfigService;
            _aggregatorFatouratiApiClient = aggregatorFatouratiApiClient;
            _paymentProcessingService = paymentProcessingService;
            _aggregatorMerchantApiClient = aggregatorMerchantApiClient;
            _actorContextService = actorContextService;
            _actorPaymentModeRepository = actorPaymentModeRepository;
            LocalizationResource = typeof(PaymentResource);
            _fatouratiStatusClient = fatouratiStatusClient;
            _scopeResolver = scopeResolver; // F-17
            _timeoutConfigManager = timeoutConfigManager;
            _receiptsAppService = receiptsAppService;
            _distributedEventBus = distributedEventBus;
        }


        //</suite-custom-code-autogenerated>

        //Write your custom code...

        // Data-driven (PDV × mode) conditional-auth gate. Property injection keeps the
        // Suite-generated constructor block untouched (regeneration-safe).
        private CMIBills.Payment.Services.Authorization.IAuthRequirementEnforcer AuthRequirementEnforcer
            => LazyServiceProvider.LazyGetRequiredService<CMIBills.Payment.Services.Authorization.IAuthRequirementEnforcer>();

        // Correlation for the S1.4 deprecation telemetry. Resolved lazily and optionally so the
        // mismatch log never becomes a reason for a payment to fail.
        private string? CurrentCorrelationId
            => LazyServiceProvider.LazyGetService<Volo.Abp.Tracing.ICorrelationIdProvider>()?.Get();

        #region E1 — merchant derivation (ADR-006)

        // The operator a payment transacts as is DERIVED from the terminal's PDV, never accepted from
        // the request body. It becomes Payment.OperatorCode -> Fatourati AquereurID -> the first
        // component of the (AquereurID, TypeCanal, ModeID) triplet that selects the MAC signing secret,
        // so accepting it from the client let a caller sign with another merchant's key.
        //
        //     terminalCode -> terminal row -> PdvId -> PDV.ParentActorId -> Actor.Code
        //
        // InitiatePaymentAsync (PUSH) has always derived it this way and enforces the terminal/PDV leg
        // inline under PAYMENT_TERMINAL_NOT_LINKED_TO_PDV. It is deliberately left untouched here so its
        // recorded behaviour stays byte-identical; the helpers below bring EXTRACTIVE and DECLARATIVE up
        // to the same rule.

        /// <summary>
        /// Resolves the operator that owns <paramref name="pdv"/> and proves the (operator, PDV, terminal)
        /// triple is one chain, then reports — without acting on — any disagreement with the deprecated
        /// operator code the caller sent.
        /// </summary>
        /// <param name="pdv">The PDV named by the request.</param>
        /// <param name="terminal">The terminal row named by the request.</param>
        /// <param name="terminalCode">The terminal code as the caller wrote it, for diagnostics.</param>
        /// <param name="clientSuppliedOperatorCode">
        /// The deprecated body field. Compared and logged only (S1.4); never used.
        /// </param>
        /// <param name="flow">The payment mode this runs under, for the log line.</param>
        /// <returns>The operator to transact as.</returns>
        private async Task<OperatorCompleteInfo> ResolveOwningOperatorAsync(
            PdvCompleteInfo pdv,
            CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal,
            string terminalCode,
            string? clientSuppliedOperatorCode,
            string flow)
        {
            // S1.5 (a) — the named PDV must be the parent of the named terminal. Without this the
            // derivation would happily walk up a PDV the terminal does not belong to.
            EnsureTerminalBelongsToPdv(terminal, pdv, terminalCode, flow);

            // S1.1 / S1.2 / S1.3 — derive, exactly as the PUSH flow does.
            var derivedOperator = await _merchantConfigService.GetOperatorByActorIdAsync(pdv.ParentActorId.ToString());
            if (derivedOperator == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidOperator"], pdv.ParentActorId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_OPERATOR,
                    message: L["Exception:Payment:InvalidOperator"])
                    .WithData("PdvCode", pdv.ActorCode)
                    .WithData("ParentActorId", pdv.ParentActorId);
            }

            // S1.5 (b) — the named PDV must be the child of that operator. True by construction today;
            // asserted so that a directory that ever answers otherwise fails loudly instead of signing.
            if (derivedOperator.ActorId != pdv.ParentActorId)
            {
                ThrowInconsistentHierarchy(flow, terminalCode, pdv, derivedOperator.ActorCode);
            }

            EnforceDeprecatedOperatorCodeMismatch(clientSuppliedOperatorCode, derivedOperator, pdv, terminalCode, flow);

            return derivedOperator;
        }

        /// <summary>
        /// S1.5 — the terminal named by the request must hang off the PDV named by the request.
        /// Mirrors the PUSH flow's comparison (terminal.PdvId is the PDV's ActorId).
        /// </summary>
        private void EnsureTerminalBelongsToPdv(
            CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal,
            PdvCompleteInfo pdv,
            string terminalCode,
            string flow)
        {
            if (!string.Equals(terminal.PdvId, pdv.ActorId.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                ThrowInconsistentHierarchy(flow, terminalCode, pdv, derivedOperatorCode: null, terminalPdvId: terminal.PdvId);
            }
        }

        private void ThrowInconsistentHierarchy(
            string flow,
            string terminalCode,
            PdvCompleteInfo pdv,
            string? derivedOperatorCode,
            string? terminalPdvId = null)
        {
            // Structured, culture-independent template — like the F-17 line below, this is security
            // telemetry that has to stay greppable whatever locale the node runs in.
            _logger.LogWarning(
                "E1/S1.5: inconsistent actor hierarchy on {PaymentMode}. TerminalCode={TerminalCode} " +
                "TerminalPdvId={TerminalPdvId} PdvCode={PdvCode} PdvActorId={PdvActorId} " +
                "DerivedOperatorCode={DerivedOperatorCode} CorrelationId={CorrelationId}",
                flow, terminalCode, terminalPdvId, pdv.ActorCode, pdv.ActorId, derivedOperatorCode, CurrentCorrelationId);

            throw new BusinessException(
                code: PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT,
                message: L["Exception:Payment:ActorHierarchyInconsistent"])
                .WithData("PaymentMode", flow)
                .WithData("TerminalCode", terminalCode)
                .WithData("PdvCode", pdv.ActorCode)
                .WithData("PdvActorId", pdv.ActorId)
                .WithData("TerminalPdvId", terminalPdvId ?? string.Empty)
                .WithData("OperatorCode", derivedOperatorCode ?? string.Empty);
        }

        /// <summary>
        /// S1.4, transitional. The deprecated body field is still accepted, but only so that the release
        /// that removes it can be taken on evidence: a disagreement is counted and logged with the
        /// correlation id, and the DERIVED value is what the flow goes on to use.
        /// </summary>
        /// <summary>
        /// Per-node switch, the same name and the same default as MerchantConfiguration's
        /// <c>OwningOperatorResolver.RejectMismatchConfigKey</c>. It decides whether a disagreeing
        /// caller is TOLD, never which merchant is transacted with — the derived operator is used
        /// either way.
        /// </summary>
        public const string RejectOperatorCodeMismatchConfigKey =
            "Payment:MultiMerchant:RejectDeprecatedOperatorCodeMismatch";

        /// <summary>
        /// S1.4 — the body's <c>OperatorCode</c> is deprecated and never decides anything; the merchant
        /// is DERIVED from the named terminal's PDV. This compares the two and, when the node is
        /// configured to, refuses.
        ///
        /// <para>
        /// THE GAP THIS CLOSES. Until now this method only WARNED, under any configuration — Payment
        /// never read a switch at all. <c>PAYMENT_OPERATOR_CODE_MISMATCH</c> existed, was whitelisted
        /// by the extractive controller, and its own XML doc said it was "raised only when
        /// MultiMerchant:RejectDeprecatedOperatorCodeMismatch is true" — and it was thrown by nothing,
        /// anywhere in the service. The enforcement lived only in MerchantConfiguration, so a caller
        /// declaring somebody else's operator code on the PAYMENT path was logged and served.
        /// </para>
        /// <para>
        /// The derivation itself was never in doubt: <see cref="ResolveOwningOperatorAsync"/> has
        /// always used the PDV's parent and ignored the body. What was missing is telling the caller
        /// that what it sent was wrong, which is what stops a client shipping a bad code forever
        /// because nothing ever complained.
        /// </para>
        /// </summary>
        private void EnforceDeprecatedOperatorCodeMismatch(
            string? clientSuppliedOperatorCode,
            OperatorCompleteInfo derivedOperator,
            PdvCompleteInfo pdv,
            string terminalCode,
            string flow)
        {
            if (string.IsNullOrWhiteSpace(clientSuppliedOperatorCode))
            {
                return;
            }

            if (string.Equals(clientSuppliedOperatorCode, derivedOperator.ActorCode, StringComparison.Ordinal))
            {
                return;
            }

            // Structured, culture-independent template: this line is the evidence S1.4's removal
            // release is taken on, so it has to be countable by a log query, not by a human reading
            // whatever language the node happens to be configured in.
            _logger.LogWarning(
                "E1/S1.4: deprecated OperatorCode mismatch on {PaymentMode}. The body sent " +
                "{ClientOperatorCode}, the terminal's PDV resolves to {DerivedOperatorCode}; the derived " +
                "value is used. TerminalCode={TerminalCode} PdvCode={PdvCode} CorrelationId={CorrelationId}",
                flow,
                clientSuppliedOperatorCode,
                derivedOperator.ActorCode,
                terminalCode,
                pdv.ActorCode,
                CurrentCorrelationId);

            // Fully qualified: MiniExcelLibs also declares an IConfiguration and both namespaces are
            // in scope in this file.
            var reject = LazyServiceProvider
                .LazyGetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                .GetValue<bool>(RejectOperatorCodeMismatchConfigKey);

            if (!reject)
            {
                return;
            }

            // The derived operator is already what will be used. This refusal exists so the caller
            // learns its code is wrong, not to change who is transacted with.
            throw new BusinessException(
                code: PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH,
                message: L["Exception:Payment:OperatorCodeMismatch"])
                .WithData("TerminalCode", terminalCode)
                .WithData("PdvCode", pdv.ActorCode)
                .WithData("DeclaredOperatorCode", clientSuppliedOperatorCode)
                .WithData("DerivedOperatorCode", derivedOperator.ActorCode);
        }

        #endregion

        #region E6 — multi-merchant payment binding (S6.1 / S6.2 / S6.3)

        // One host, several hosted terminals. The host authenticates; the hosted terminals take the money.
        // Role is DERIVED from the row, never stored (ADR-008):
        //
        //     PdvId set,  no parent  -> STANDALONE   every terminal in production today
        //     no PdvId,   no parent  -> HOST         the box
        //     PdvId set,  parent set -> HOSTED       one merchant standing on a box
        //
        // Because no token ever names a hosted terminal, the parent link is verified ON EVERY REQUEST and
        // never at mint time: revoking a hosted terminal invalidates no session, and only these checks
        // stop it. For a standalone row every check below is a no-op — deliberately, since that is the
        // entire fleet today and the Epic 0 characterization is the contract for it.

        /// <summary>The claim a TPE session carries its terminal id in.</summary>
        private const string TerminalIdClaimType = "terminal_id";

        /// <summary>
        /// D10 — the ONE read of the caller's <c>terminal_id</c> claim in this service.
        ///
        /// <para>
        /// Three endpoints (history, last-bill, details) used to hand-roll
        /// <c>_currentUser.FindClaim("terminal_id")</c> while the E6 binding read it off the
        /// <c>ClaimsPrincipal</c>. One claim, four parsers, four slightly different verdicts on the same
        /// token. Everything now goes through here.
        /// </para>
        ///
        /// <para>
        /// Both accessors are consulted because they are two views of the SAME principal — ABP's
        /// <c>ICurrentUser</c> is a facade over <c>ICurrentPrincipalAccessor</c> — so in a running node
        /// they cannot disagree; only a test harness populates one and not the other.
        /// </para>
        ///
        /// <para>
        /// Returns null for absent, blank and unparseable. It deliberately does NOT reject
        /// <see cref="Guid.Empty"/>: the E6 binding compares the value against a host id and is correct
        /// either way, whereas an endpoint that USES the value as a scope key must refuse it. That
        /// refusal lives in <see cref="RequireCallerTerminalId"/>, one layer up, where it is visible.
        /// </para>
        /// </summary>
        /// <summary>
        /// The set of terminal ids the current caller may act for: its BOX.
        ///
        /// <para>
        /// <c>{ own id }</c> for a Standalone or Hosted row - which is every SoftPOS phone - and
        /// <c>{ host + its hosted merchants }</c> for a Host. Null when there is no terminal session
        /// at all, which is a back-office or batch caller and legitimately means "do not narrow".
        /// </para>
        ///
        /// <para>
        /// Used to scope the payment lookups that key on <c>TerminalRef</c>, the terminal CODE, now
        /// that a code can cover several devices. It must be the box rather than the session terminal
        /// because a payment row is banked against the MERCHANT's terminal, not the session's.
        /// </para>
        /// </summary>
        private async Task<IReadOnlyCollection<Guid>> ResolveCallerBoxAsync()
        {
            var sessionTerminalId = CurrentSessionTerminalId();

            if (!sessionTerminalId.HasValue || sessionTerminalId.Value == Guid.Empty)
            {
                return null;
            }

            return await _scopeResolver.ResolveBoxTerminalIdsAsync(sessionTerminalId.Value);
        }

        /// <summary>
        /// The terminal a request NAMES, resolved to the device that is actually acting.
        ///
        /// <para>
        /// A CMI terminal code can cover several devices of one merchant, so resolving by code alone
        /// returns one of them rather than the caller. That is fine for merchant-level questions and
        /// wrong here: <c>AuthRequirementEnforcer</c> refuses a request whose body-resolved terminal
        /// disagrees with the session claim, so phone 2 would be denied for naming its own code.
        /// </para>
        ///
        /// <para>
        /// So when the caller holds a terminal session, that device is resolved by id and checked to
        /// carry the code it named. Two cases fall through to the plain by-code lookup, both
        /// deliberately: a caller with no terminal session (back office, internal), and a
        /// multi-merchant box naming one of its merchants - there the session is the BOX, whose own
        /// code is <c>DEV-{serial}</c>, so the codes do not match and must not.
        /// </para>
        /// </summary>
        private async Task<CMIBills.POSAuthentication.GetTerminalByCodeResponse> ResolveNamedTerminalAsync(
            string terminalCode)
        {
            var named = await _posAuthService.GetTerminalByCodeAsync(terminalCode);

            var sessionTerminalId = CurrentSessionTerminalId();

            // THE COMMON PATH TAKES NO SECOND CALL. One device on the code, or no terminal session at
            // all, and the row just resolved is already the right one - which is every terminal in
            // the fleet today. The extra hop below is paid only by a caller that named a code
            // covering several devices, and only because it must be.
            if (named == null || !sessionTerminalId.HasValue || sessionTerminalId.Value == Guid.Empty)
            {
                return named;
            }

            if (!Guid.TryParse(named.Id, out var namedId) || namedId == sessionTerminalId.Value)
            {
                return named;
            }

            // The resolved row is not the caller. That is LEGITIMATE for a multi-merchant box naming
            // one of its merchants - the session is the box, the body is a hosted row - and the
            // hosted-binding checks downstream handle exactly that. Leave it alone.
            if (!string.IsNullOrWhiteSpace(named.ParentTerminalId))
            {
                return named;
            }

            // A standalone row that is not the caller means the code covers several devices and we
            // were handed a sibling. Resolve the caller's own row instead, and only accept it if it
            // really carries the code that was named.
            var own = await _posAuthService.GetTerminalByIdAsync(sessionTerminalId.Value);

            if (own != null && string.Equals(own.ExternalTerminalId, terminalCode, StringComparison.Ordinal))
            {
                _logger.LogDebug(
                    "Terminal code {TerminalCode} covers several devices; resolved the acting device {TerminalId} from the session instead of the sibling {SiblingId}",
                    terminalCode, own.Id, named.Id);

                return own;
            }

            return named;
        }

        /// <summary>What the entitlement check concluded about one payment.</summary>
        private enum BillEntitlement
        {
            /// <summary>The bill is in the group resolved for this terminal.</summary>
            Entitled,

            /// <summary>
            /// Neither the terminal nor its PDV names a bill group, so there is no catalogue to check
            /// against. NOT a violation: on live data today this is 13 of 17 terminals and about a
            /// third of all payments ever taken. Refusing it would be a configuration rollout, not a
            /// security control, so it is logged and allowed.
            /// </summary>
            NoCatalogue,

            /// <summary>
            /// A catalogue exists and this bill is not in it - the case this change was written for.
            /// </summary>
            NotEntitled
        }

        /// <summary>
        /// Is this payment for a bill the terminal's merchant is actually entitled to sell?
        ///
        /// <para>
        /// The catalogue read scopes what a terminal may SEE to its bill group, nearest-wins from the
        /// terminal then its PDV. The payment path then accepted a biller code and a bill code as
        /// free input and never consulted the group: entitlement was enforced by filtering what you
        /// are shown and never re-checked on what you submit. This asks the same question of the
        /// submission, with the same resolution order, so the two cannot drift.
        /// </para>
        ///
        /// <para>
        /// <b>It decides and logs; whether it REFUSES is a per-node switch,</b>
        /// <c>Payment:Entitlement:RejectUnentitledBill</c>, <b>which now ships true.</b> It shipped
        /// false first, deliberately: replaying the rule over the 4 108 payments on the dev database
        /// refused 5% outright and found no catalogue at all for a further 32%, including every
        /// declarative payment ever taken. Turning refusal on against that would have been an outage.
        ///
        /// What made it safe to flip is the 32% - not the 5%. "No catalogue" does not mean "refuse",
        /// it means <c>BillEntitlement.NoCatalogue</c>, allowed unchecked (see below). A terminal that
        /// names no bill group at terminal or PDV level is unaffected by this switch entirely. So the
        /// blast radius on a node whose catalogue is not configured yet - a fresh CMI environment, for
        /// instance - is zero, and on a configured node it is exactly the 5% that were submitting bills
        /// outside their own group, which is the behaviour being asked for.
        ///
        /// Anywhere that is NOT wanted, set
        /// <c>Payment__Entitlement__RejectUnentitledBill=false</c> in that node's env. The value is
        /// looked up from IConfiguration on every call, so there is no cache to clear - but the env
        /// var itself is only read at process start, so the container still has to be restarted.
        /// </para>
        /// </summary>
        private async Task<BillEntitlement> EvaluateBillEntitlementAsync(
            string terminalBillGroupId,
            string pdvBillGroupId,
            string billCode,
            string flow,
            string terminalCode)
        {
            // Nearest wins, terminal then PDV - the catalogue's own order, in BillsAppService.
            var groupCode = !string.IsNullOrWhiteSpace(terminalBillGroupId)
                ? terminalBillGroupId
                : pdvBillGroupId;

            if (string.IsNullOrWhiteSpace(groupCode))
            {
                _logger.LogInformation(
                    "BILL_ENTITLEMENT_NO_CATALOGUE: {Flow} terminal {TerminalCode} names no bill group at terminal or PDV level; bill {BillCode} allowed unchecked",
                    flow, terminalCode, billCode);

                return BillEntitlement.NoCatalogue;
            }

            if (await _merchantConfigService.IsBillEntitledAsync(groupCode, billCode))
            {
                return BillEntitlement.Entitled;
            }

            _logger.LogWarning(
                "BILL_ENTITLEMENT_REFUSED: {Flow} terminal {TerminalCode} submitted bill {BillCode}, which is not in its resolved bill group {GroupCode}",
                flow, terminalCode, billCode, groupCode);

            return BillEntitlement.NotEntitled;
        }

        /// <summary>
        /// Applies <see cref="EvaluateBillEntitlementAsync"/>, refusing only when the node is
        /// configured to. Reading the switch here and not inside the evaluation keeps the DECISION
        /// and the CONSEQUENCE apart, so the logs say the same thing whichever way the flag is set and
        /// flipping it changes nothing about what was observed.
        /// </summary>
        private async Task EnforceBillEntitlementAsync(
            string terminalBillGroupId,
            string pdvBillGroupId,
            string billCode,
            string flow,
            string terminalCode)
        {
            var decision = await EvaluateBillEntitlementAsync(
                terminalBillGroupId, pdvBillGroupId, billCode, flow, terminalCode);

            if (decision != BillEntitlement.NotEntitled)
            {
                return;
            }

            // Fully qualified: MiniExcelLibs also declares an IConfiguration and both namespaces are
            // in scope in this file.
            var reject = LazyServiceProvider
                .LazyGetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                .GetValue<bool>("Payment:Entitlement:RejectUnentitledBill");

            if (!reject)
            {
                return;
            }

            throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_BILL_NOT_ENTITLED,
                    message: L["Exception:Payment:BillNotEntitled"])
                .WithData("BillCode", billCode)
                .WithData("TerminalCode", terminalCode);
        }

        private Guid? CurrentSessionTerminalId()
        {
            var raw = _currentUser.FindClaim(TerminalIdClaimType)?.Value;

            if (string.IsNullOrWhiteSpace(raw))
            {
                raw = LazyServiceProvider
                    .LazyGetRequiredService<Volo.Abp.Security.Claims.ICurrentPrincipalAccessor>()
                    .Principal?.GetTerminalId();
            }

            return !string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out var id) ? id : null;
        }

        /// <summary>
        /// D9 + D10 — the caller's terminal id, for the endpoints that use it as a SCOPE KEY.
        ///
        /// <para>
        /// The all-zeros GUID parses. Before this guard a token carrying
        /// <c>terminal_id=00000000-0000-0000-0000-000000000000</c> passed the format check and then
        /// silently disabled scoping: <c>EfCorePaymentRepository</c> skips its terminal predicate on
        /// <c>Guid.Empty</c>, so payment history answered 200 with EVERY payment in the table. An id
        /// that matches no terminal is not a scope, it is the absence of one, and it is refused here as
        /// such.
        /// </para>
        /// </summary>
        /// <param name="unauthorizedMessage">
        /// Deliberately a parameter: the three endpoints answer with two different messages today
        /// (history's is a hard-coded English literal, the other two are localized), and that difference
        /// is pinned by the Epic 0 characterization. Consolidating the READ is this defect; changing what
        /// callers are TOLD is not, so the messages are carried through unchanged.
        /// </param>
        private Guid RequireCallerTerminalId(string unauthorizedMessage)
        {
            var terminalId = CurrentSessionTerminalId();

            if (terminalId == null || terminalId.Value == Guid.Empty)
            {
                throw new AbpAuthorizationException(unauthorizedMessage);
            }

            return terminalId.Value;
        }

        private static bool IsHostRole(CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal)
            => string.IsNullOrWhiteSpace(terminal.ParentTerminalId)
               && (string.IsNullOrWhiteSpace(terminal.PdvId)
                   || (Guid.TryParse(terminal.PdvId, out var pdv) && pdv == Guid.Empty));

        /// <summary>
        /// S6.2 — a HOST is hardware, not a merchant: it has no PDV and therefore nothing to settle for.
        /// Raised BEFORE the terminal/PDV linkage check on purpose, so a box is refused for what it is
        /// rather than for the null PDV that would otherwise make it look like a broken hierarchy.
        /// </summary>
        private void EnsureNamedTerminalIsNotAHost(
            CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal,
            string terminalCode,
            string flow)
        {
            if (!IsHostRole(terminal))
            {
                return;
            }

            _logger.LogWarning(
                "E6/S6.2: payment on {PaymentMode} named a HOST terminal. TerminalCode={TerminalCode} " +
                "TerminalId={TerminalId} CorrelationId={CorrelationId}",
                flow, terminalCode, terminal.Id, CurrentCorrelationId);

            throw new BusinessException(
                code: PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST,
                message: L["Exception:Payment:TerminalIsHost"])
                .WithData("PaymentMode", flow)
                .WithData("TerminalCode", terminalCode)
                .WithData("TerminalId", terminal.Id);
        }

        /// <summary>
        /// S6.1 — a HOSTED terminal may only be transacted for by the box it stands on.
        /// </summary>
        /// <param name="sessionRequired">
        /// True for the TPE-initiated flows, where the caller holds a terminal session and it is the only
        /// proof of which box is speaking: with no session there is nothing to compare the parent link
        /// against, so a hosted row is refused rather than accepted unchecked. False for PUSH, which is a
        /// server-to-server call from the biller platform carrying no session at all — there the box is
        /// proven by the serial number instead (S6.3).
        /// </param>
        /// <returns>
        /// The host terminal id when the named row is HOSTED, otherwise null. Callers hand it to
        /// <c>AuthRequirementEnforcer</c> so its session↔terminal binding knows the two ids are related.
        /// </returns>
        private Guid? EnsureHostedTerminalStandsOnTheCallersBox(
            CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal,
            string terminalCode,
            string flow,
            bool sessionRequired)
        {
            if (string.IsNullOrWhiteSpace(terminal.ParentTerminalId))
            {
                return null; // STANDALONE — nothing to bind; today's entire fleet takes this branch.
            }

            if (!Guid.TryParse(terminal.ParentTerminalId, out var hostTerminalId) || hostTerminalId == Guid.Empty)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalCode", terminalCode);
            }

            var callerTerminalId = CurrentSessionTerminalId();

            if (callerTerminalId == null)
            {
                if (!sessionRequired)
                {
                    return hostTerminalId;
                }

                DenyHostedBinding(flow, terminalCode, terminal.Id, hostTerminalId, callerTerminalId: null);
            }
            else if (callerTerminalId.Value != hostTerminalId)
            {
                DenyHostedBinding(flow, terminalCode, terminal.Id, hostTerminalId, callerTerminalId);
            }

            return hostTerminalId;
        }

        private void DenyHostedBinding(
            string flow, string terminalCode, string terminalId, Guid? hostTerminalId, Guid? callerTerminalId)
        {
            // Structured and culture-independent: this is the line an operator greps when a box starts
            // naming merchants it does not carry.
            _logger.LogWarning(
                "E6/S6.1: hosted terminal named by a caller that is not its host on {PaymentMode}. " +
                "TerminalCode={TerminalCode} TerminalId={TerminalId} HostTerminalId={HostTerminalId} " +
                "CallerTerminalId={CallerTerminalId} CorrelationId={CorrelationId}",
                flow, terminalCode, terminalId, hostTerminalId, callerTerminalId, CurrentCorrelationId);

            throw new BusinessException(
                code: PaymentErrorCodes.PAYMENT_TERMINAL_NOT_HOSTED_BY_CALLER,
                message: L["Exception:Payment:TerminalNotHostedByCaller"])
                .WithData("PaymentMode", flow)
                .WithData("TerminalCode", terminalCode)
                .WithData("HostTerminalId", hostTerminalId.HasValue ? hostTerminalId.Value : (object)string.Empty)
                .WithData("CallerTerminalId", callerTerminalId.HasValue ? callerTerminalId.Value : (object)string.Empty);
        }

        /// <summary>
        /// E8/S8.2 — the SESSION binding for an endpoint that takes a terminal code and nothing else.
        ///
        /// <para>
        /// S6.1 answers "does this hosted row stand on the caller's box?" and deliberately returns
        /// "nothing to bind" for every row with no parent — which is the entire standalone fleet. On
        /// the three payment flows that gap is closed one layer up, by
        /// <c>AuthRequirementEnforcer</c>'s session↔terminal binding (it denies when the body's
        /// terminal actor is neither the session's own nor a row hosted on it). The last-bill pull
        /// never reaches the enforcer — it has no payment-mode requirement to satisfy — so without
        /// this check a TPE holding a valid session could name ANY OTHER STANDALONE terminal's code
        /// and be handed that merchant's last bill, with a Payment row banked against them. The
        /// binding therefore has to be made here, in the same terms the enforcer uses.
        /// </para>
        ///
        /// <para>
        /// Two ways to pass, and no third: the caller named ITSELF (the standalone fleet, and the only
        /// shape that existed before this parameter did), or the named row stands on the caller's box
        /// — already proven by S6.1 immediately above, and re-stated here so this method is the whole
        /// answer to "whose bill may I pull?" rather than half of it.
        /// </para>
        /// </summary>
        private void EnsureNamedTerminalIsTheCallerOrStandsOnIt(
            CMIBills.POSAuthentication.GetTerminalByCodeResponse named,
            string terminalCode,
            Guid? hostTerminalId,
            Guid sessionTerminalId)
        {
            // HOSTED on the caller's own box. S6.1 has already refused every other host.
            if (hostTerminalId == sessionTerminalId)
            {
                return;
            }

            // The caller named itself.
            if (Guid.TryParse(named.Id, out var namedId)
                && namedId != Guid.Empty
                && namedId == sessionTerminalId)
            {
                return;
            }

            DenyHostedBinding(
                PaymentModeCodes.TPE_PUSH, terminalCode, named.Id, hostTerminalId, sessionTerminalId);
        }

        /// <summary>
        /// S6.2 + S6.1 for the three TPE-initiated flows, in that order.
        /// </summary>
        /// <returns>The host terminal id when the named row is hosted; null for a standalone terminal.</returns>
        private Guid? EnsureTerminalMaySettleForCaller(
            CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal,
            string terminalCode,
            string flow)
        {
            EnsureNamedTerminalIsNotAHost(terminal, terminalCode, flow);
            return EnsureHostedTerminalStandsOnTheCallersBox(terminal, terminalCode, flow, sessionRequired: true);
        }

        /// <summary>
        /// S6.3 — the row whose registered <c>SerialNumber</c> the PUSH guard compares the body against.
        /// A hosted row carries an EMPTY serial (the SoftPOS pattern), so comparing against it would let
        /// a request through on <c>SerialNumber = ""</c> and remove the hardware check entirely. The
        /// serial lives on the box, so the box is what answers. A standalone terminal answers for itself
        /// and costs no extra call — the behaviour the whole existing fleet is characterized on.
        ///
        /// <para>
        /// <c>ParentTerminalId</c> is a <c>Terminals.Id</c> (that is what the FK targets) while the gRPC
        /// by-id lookup keys on <c>ActorId</c>. The two are the same value under this system's invariant
        /// <c>Terminals.Id == ActorId</c>. If that invariant were ever broken for a box, the lookup finds
        /// nothing and the call throws PAYMENT_TERMINAL_NOT_FOUND — the payment is refused rather than
        /// waved through on an unverified serial, which is the outcome to want.
        /// </para>
        /// </summary>
        private async Task<CMIBills.POSAuthentication.GetTerminalByCodeResponse> ResolveSerialAuthorityAsync(
            CMIBills.POSAuthentication.GetTerminalByCodeResponse terminal,
            Guid? hostTerminalId)
        {
            return hostTerminalId.HasValue
                ? await _posAuthService.GetTerminalByIdAsync(hostTerminalId.Value)
                : terminal;
        }

        /// <summary>
        /// E8/S8.2 — which MERCHANT a last-bill pull is made for.
        ///
        /// <para>
        /// The endpoint used to resolve the session terminal and read its <c>PdvId</c>. On a box that
        /// PdvId is NULL by construction (ADR-004), so the pull died on PAYMENT_INVALID_PDV_ID — a
        /// message about a broken hierarchy for a row that is not broken at all. A box is not a merchant
        /// and has no last bill; one of the merchants standing on it does.
        /// </para>
        ///
        /// <para>
        /// Two paths, and the standalone fleet keeps the first one:
        /// no <paramref name="terminalCode"/> ⇒ the session terminal answers for itself, and is refused
        /// with PAYMENT_TERMINAL_IS_HOST if it is a box; a code ⇒ that row is resolved and put through
        /// the same E6 checks every payment path uses PLUS the session binding
        /// (<see cref="EnsureNamedTerminalIsTheCallerOrStandsOnIt"/>), so the only rows nameable are
        /// the caller itself and the merchants standing on it.
        /// </para>
        /// </summary>
        /// <returns>
        /// The merchant's terminal row, and the id of the box it stands on (null for a standalone row,
        /// where the terminal is its own box). The second value is what
        /// <see cref="ResolveSerialAuthorityAsync"/> needs to answer with the right serial.
        /// </returns>
        private async Task<(CMIBills.POSAuthentication.GetTerminalByCodeResponse Terminal, Guid? HostTerminalId)>
            ResolveLastBillMerchantTerminalAsync(Guid sessionTerminalId, string terminalCode)
        {
            if (!string.IsNullOrWhiteSpace(terminalCode))
            {
                var named = await ResolveNamedTerminalAsync(terminalCode);
                if (named == null)
                {
                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                        message: L["Exception:Payment:InvalidTerminal"])
                        .WithData("TerminalCode", terminalCode);
                }

                // S6.2 then S6.1, in that order and with a session required — identical to the three
                // TPE-initiated payment flows. A standalone row passes both untouched.
                var host = EnsureTerminalMaySettleForCaller(named, terminalCode, PaymentModeCodes.TPE_PUSH);

                // ...and then the SESSION binding, which S6.1 alone does not give this endpoint.
                EnsureNamedTerminalIsTheCallerOrStandsOnIt(named, terminalCode, host, sessionTerminalId);

                return (named, host);
            }

            var self = await _posAuthService.GetTerminalByIdAsync(sessionTerminalId);
            if (self == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalId", sessionTerminalId);
            }

            // A box that names nobody is refused for WHAT IT IS, not for the null PDV that follows from it.
            // The code is passed as NULL on purpose: the caller named none, and Data["TerminalCode"] is a
            // forensics field — filling it with the row's ExternalTerminalId ("DEV-SN-HOST-A" on a box)
            // would make an audit line assert a code that was never sent.
            EnsureNamedTerminalIsNotAHost(self, terminalCode: null, PaymentModeCodes.TPE_PUSH);

            // Not put through S6.1: the row IS the authenticated terminal, so there is no body-supplied
            // name to bind. A hosted row whose own session pulls its own bill therefore still works, and
            // its serial still resolves to the box below.
            return (self, string.IsNullOrWhiteSpace(self.ParentTerminalId)
                    || !Guid.TryParse(self.ParentTerminalId, out var ownHost) || ownHost == Guid.Empty
                ? (Guid?)null
                : ownHost);
        }

        #endregion



        /// <summary>
        /// C3'. Says out loud when a failure record is about to be lost.
        ///
        /// <para>
        /// <c>MarkAsFailed</c> is written inside the request's ambient unit of work, which the ABP
        /// middleware commits after the action returns. That normally works — the live table holds 334
        /// Failed rows, 95 of them recording a Fatourati refusal. But if the caller has already
        /// disconnected, <c>RequestAborted</c> is cancelled, the Npgsql commit is cancelled with it, and
        /// the whole transaction rolls back: the failure is recorded and then silently un-recorded, and
        /// the deliberate 400 becomes a bodyless 500. That is what happened on 2026-09-01 — three
        /// attempts, three <c>MarkAsFailed</c> calls, zero rows.
        /// </para>
        ///
        /// <para>
        /// Fixing it properly means taking the write out of the request's cancellation scope, and doing
        /// that safely means loading the entity inside its own unit of work so it never crosses a
        /// DbContext boundary — otherwise two contexts write one row in one request and the outer save
        /// fails on a stale ConcurrencyStamp. That is a per-call-site change and its own story. C4
        /// removes the trigger for this path by answering before the client gives up; this line makes
        /// the residual visible rather than silent, at zero risk.
        /// </para>
        /// </summary>
        /// <summary>
        /// Writes a failure record that must OUTLIVE the exception thrown right after it.
        ///
        /// <para>
        /// The record exists to say a terminal asked and could not be served, so it is worth nothing if it
        /// disappears with the refusal. A plain <c>InsertAsync</c> leaves the row for the request's unit of
        /// work to commit, and the <c>throw</c> that follows means it never does. <c>autoSave: true</c> does
        /// not fix that either — it writes INSIDE the ambient transaction, which the abandoned unit of work
        /// rolls back all the same. It only appears to work on a non-transactional host, which is exactly
        /// how a green test suite can hide the loss on PostgreSQL.
        /// </para>
        ///
        /// <para>
        /// So the write gets its own committing unit of work, the way <c>PaymentStatusHandler</c> and
        /// <c>ReconciliationBatchJob</c> persist across a boundary. Safe here because the entity is NEW: it
        /// was constructed in this method and has never been tracked by the outer context, so no row is
        /// written by two contexts in one request — the hazard <see cref="WarnIfTheFailureRecordIsAtRisk"/>
        /// describes. Do not reuse this for an entity that was LOADED in the request.
        /// </para>
        /// </summary>
        private async Task PersistFailureRecordAsync(Payment payment)
        {
            var unitOfWorkManager = LazyServiceProvider.LazyGetRequiredService<IUnitOfWorkManager>();

            using var uow = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await _paymentRepository.InsertAsync(payment, autoSave: true);
            await uow.CompleteAsync();
        }

        private void WarnIfTheFailureRecordIsAtRisk(string paymentReference, string upstreamCode)
        {
            var aborted = LazyServiceProvider
                .LazyGetService<Microsoft.AspNetCore.Http.IHttpContextAccessor>()
                ?.HttpContext?.RequestAborted.IsCancellationRequested == true;

            if (!aborted)
            {
                return;
            }

            _logger.LogWarning(
                "PAYMENT_FAILURE_RECORD_AT_RISK: the upstream answered after the client disconnected, " +
                "so the MarkAsFailed commit for {PaymentRef} will be rolled back with the request. " +
                "Upstream={UpstreamCode} CorrelationId={CorrelationId}",
                paymentReference, upstreamCode, CurrentCorrelationId);
        }

        #region Outbound Fatourati timeout (DB-driven)

        /// <summary>
        /// The synchronous timeout to give an outbound Fatourati call, read from the
        /// <c>TimeoutConfigs</c> table that the back office already edits.
        ///
        /// <para>
        /// <b>Why this exists.</b> <c>IFatouratiApiClient</c> has always accepted
        /// <c>int? timeoutSeconds</c>, and every synchronous call site passed <c>null</c> — so the
        /// value in force was whatever <c>FatouratiConnection</c> read out of appsettings at
        /// construction, while a fully built, cached, per-actor <c>TimeoutConfig</c> governed only the
        /// retry and async jobs. Three numbers disagreed and the one the operator could edit was the
        /// one being ignored.
        /// </para>
        ///
        /// <para>
        /// <b>Fail-soft, deliberately.</b> Returning <c>null</c> reproduces TODAY'S behaviour exactly
        /// — the appsettings value. So a missing DEFAULT row, a disabled config, a cache miss against
        /// a cold Redis, or any exception at all leaves this path behaving as it does now instead of
        /// failing a payment over a configuration read. <c>TimeoutConfigManager.GetDefaultAsync</c>
        /// THROWS when no default row exists, which is correct for the back office and unacceptable
        /// here, so it is caught rather than propagated.
        /// </para>
        /// </summary>
        private async Task<int?> ResolveFatouratiSyncTimeoutAsync()
        {
            try
            {
                // Resolves the DEFAULT row. ResolveAsync(actorType, actorId) is the same call the
                // back office uses, so making this per-operator later is a one-argument change — but
                // the live table holds only a DEFAULT row today and inventing an actor to key on
                // would be plumbing that resolves to the same value.
                var config = await _timeoutConfigManager.ResolveAsync(null, null);

                // A non-positive value is not a timeout; treat it as unset rather than as "give up
                // immediately", which is what TimeSpan.FromSeconds(0) would mean downstream.
                return config != null && config.SyncTimeoutSeconds > 0
                    ? config.SyncTimeoutSeconds
                    : (int?)null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not resolve the DB timeout config; falling back to the appsettings value.");

                return null;
            }
        }

        #endregion

        #region E7 — notification routing (S7.2 / S7.4)

        // ADR-002: one ntfy topic per BOX. A hosted terminal never registers notification settings, so
        // there is no topic to address it by; every push for a merchant standing on a box goes to the
        // BOX's topic and says which merchant it is about (ADR-003, TpePushPayloadBase).
        //
        // Two consequences shape this region:
        //   * ADDRESS and SUBJECT are now different values. TpePushTarget carries both so a producer
        //     cannot fill in one and forget the other, and so the pairing is resolved exactly once by
        //     the code that already proved the merchant stands on that box (E6/S6.1).
        //   * The topic no longer identifies the merchant, so the return paths (MethodSelection and
        //     CancellationRequest) have to name it — and a name a device supplies is not evidence.
        //     S7.4 compares it against the payment's own row and re-checks the parent link.

        /// <summary>
        /// The two payloads a device can answer, named by their own <c>PayloadType</c> so a log line and
        /// the message that produced it read the same.
        /// </summary>
        private const string ReturnPathMethodSelection = "MethodSelection";

        private const string ReturnPathCancellationRequest = "CancellationRequest";

        /// <summary>
        /// E7/S7.2 — where a TPE push goes, and which merchant it is about.
        /// For a Standalone terminal <see cref="HostTerminalId"/> is that terminal's own actor id, which
        /// is the address every push has always used: the whole fleet today is unaffected.
        /// </summary>
        /// <param name="HostTerminalId">Actor id of the BOX. This is the ntfy topic.</param>
        /// <param name="TerminalCode">The hosted row's <c>ExternalTerminalId</c> — the merchant's terminal.</param>
        /// <param name="PdvCode">ActorCode of that merchant's PDV.</param>
        private sealed record TpePushTarget(string HostTerminalId, string TerminalCode, string PdvCode)
        {
            /// <summary>Stamps the tuple onto a payload. Returns it so the call sites stay one expression.</summary>
            public TPayload Describe<TPayload>(TPayload payload) where TPayload : TpePushPayloadBase
            {
                payload.TerminalCode = TerminalCode;
                payload.PdvCode = PdvCode;
                return payload;
            }
        }

        /// <summary>
        /// The push target for a payment, for the two producers that run long after the request that
        /// created it (cancellation from the back office / SI, and the aggregator's status callback) and
        /// therefore hold no terminal row.
        ///
        /// <para>
        /// This is the ONE place a <c>ParentTerminalId</c> read happens on the notification path, and it
        /// is deliberately here rather than inside <c>INotificationApiClient</c>: the transport must not
        /// silently re-decide which box a message belongs to.
        /// </para>
        ///
        /// <para>
        /// If the directory cannot answer, the address falls back to the payment's own terminal id —
        /// exactly what these two paths sent before this change. For a standalone terminal that is the
        /// correct topic, so a POSAuthentication hiccup degrades to today's behaviour instead of turning
        /// a best-effort notification into a failed cancellation. For a hosted row it addresses a topic
        /// nobody subscribes to, so the message is dropped rather than delivered to the wrong merchant.
        /// </para>
        /// </summary>
        private async Task<TpePushTarget> ResolvePushTargetForPaymentAsync(Payment payment, Guid paymentTerminalId)
        {
            var self = paymentTerminalId.ToString();

            if (paymentTerminalId == Guid.Empty)
            {
                return new TpePushTarget(self, payment.TerminalRef, payment.PdvCode);
            }

            try
            {
                var terminal = await _posAuthService.GetTerminalByIdAsync(paymentTerminalId);

                var host = string.IsNullOrWhiteSpace(terminal?.ParentTerminalId)
                    ? self                      // STANDALONE (or a row with no parent): it is its own box.
                    : terminal.ParentTerminalId;

                var terminalCode = string.IsNullOrWhiteSpace(terminal?.ExternalTerminalId)
                    ? payment.TerminalRef
                    : terminal.ExternalTerminalId;

                return new TpePushTarget(host, terminalCode, payment.PdvCode);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "E7/S7.2: could not resolve the host of terminal {TerminalId} for payment {PaymentRef}; " +
                    "addressing the terminal itself, which is correct for a standalone terminal and " +
                    "undeliverable for a hosted one. CorrelationId={CorrelationId}",
                    paymentTerminalId, payment.Reference, CurrentCorrelationId);

                return new TpePushTarget(self, payment.TerminalRef, payment.PdvCode);
            }
        }

        /// <summary>
        /// E7/S7.4 — the return paths. MethodSelection (<c>GET {reference}/details/{methodCode}</c>) and
        /// CancellationRequest (<c>POST cancel-from-tpe</c>) come back from a device that was told which
        /// merchant the push was about, and may now echo that terminal code.
        ///
        /// <para>
        /// <b>The echoed value is never trusted and never used as a key.</b> The payment row is the
        /// authority: the terminal is resolved BY ID from <c>payment.TerminalId</c>, and the echoed code
        /// is only ever compared with what that row actually is. A wrong code therefore cannot select a
        /// different merchant — it can only be refused. Then the E6 role and parent-link checks run
        /// again on the resolved row, so a box that no longer carries this merchant (detached since the
        /// push was sent) is refused at the moment it acts, not at the moment it was notified.
        /// </para>
        ///
        /// <para>
        /// <b>Only the echo comparison is conditional.</b> The role and parent-link re-checks are not:
        /// they run on every call, against the row the PAYMENT names, so omitting <c>terminalCode</c>
        /// buys a caller nothing. An earlier revision returned immediately on an absent echo, which made
        /// the whole guard opt-in by the very party it guards against — a box holding a session could
        /// act on another box's merchant simply by leaving the field out.
        /// </para>
        ///
        /// <para>
        /// Still additive for the fleet that exists: a STANDALONE row has no parent and a PDV, so both
        /// E6 checks are a no-op on it whether or not the device sends a code. What changes for a
        /// pre-E7 client is only that the payment's terminal is now resolved — one by-id read — and a
        /// caller that has no business with that row is refused.
        /// </para>
        /// </summary>
        private async Task EnsureReturnedTerminalCodeMatchesPaymentAsync(
            Payment payment,
            string returnedTerminalCode,
            string returnPath)
        {
            var paymentTerminalId = payment.TerminalId ?? Guid.Empty;
            if (paymentTerminalId == Guid.Empty)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("PaymentRef", payment.Reference);
            }

            var terminal = await _posAuthService.GetTerminalByIdAsync(paymentTerminalId);

            if (terminal == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("PaymentRef", payment.Reference);
            }

            // Conditional — and the ONLY conditional part. There is nothing to compare when the device
            // echoed nothing, but that silence is not consent to skip what follows.
            if (!string.IsNullOrWhiteSpace(returnedTerminalCode)
                && !string.Equals(terminal.ExternalTerminalId, returnedTerminalCode, StringComparison.Ordinal))
            {
                _logger.LogWarning(
                    "E7/S7.4: {ReturnPath} echoed terminal {ReturnedTerminalCode}, but payment {PaymentRef} " +
                    "belongs to {PaymentTerminalCode} (TerminalId={TerminalId}). Refused. CorrelationId={CorrelationId}",
                    returnPath, returnedTerminalCode, payment.Reference, terminal.ExternalTerminalId,
                    paymentTerminalId, CurrentCorrelationId);

                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_RETURNED_TERMINAL_MISMATCH,
                    message: L["Exception:Payment:ReturnedTerminalMismatch"])
                    .WithData("ReturnPath", returnPath)
                    .WithData("TerminalCode", returnedTerminalCode)
                    .WithData("PaymentRef", payment.Reference);
            }

            // Unconditional. The subject is the payment's own row, named by what the DIRECTORY calls it —
            // never by what the caller sent, which may be absent and is in any case not evidence.
            var subjectTerminalCode = terminal.ExternalTerminalId;

            EnsureNamedTerminalIsNotAHost(terminal, subjectTerminalCode, returnPath);
            EnsureHostedTerminalStandsOnTheCallersBox(terminal, subjectTerminalCode, returnPath, sessionRequired: true);
        }

        #endregion

        #region E8 — merchant attribution (S8.4)

        // ADR-003 in the audit trail. On a box the session names the HOST and the money is taken by a
        // MERCHANT standing on it, so a log line that records only the token's terminal_id answers "which
        // box" when the question asked in an investigation is "which merchant". Every line below carries
        // BOTH ids, always, in one structured template — a standalone terminal simply reports the same
        // value twice, which is exactly the fact worth recording for it.

        /// <summary>
        /// E8/S8.4 — one attribution line per merchant-bound operation. Culture-independent and
        /// structured, like the E1/E6/E7 security lines, because this is the line an investigation
        /// filters on; it must be greppable whatever locale the node runs under.
        /// </summary>
        private void LogMerchantAttribution(
            string flow,
            string operation,
            Guid? merchantTerminalId,
            Guid? sessionTerminalId,
            string paymentReference)
        {
            _logger.LogInformation(
                "E8/S8.4: merchant attribution. Operation={Operation} PaymentMode={PaymentMode} " +
                "MerchantTerminalId={MerchantTerminalId} SessionTerminalId={SessionTerminalId} " +
                "IsHostedOnAnotherTerminal={IsHosted} PaymentRef={PaymentRef} CorrelationId={CorrelationId}",
                operation,
                flow,
                merchantTerminalId,
                sessionTerminalId,
                merchantTerminalId.HasValue && sessionTerminalId.HasValue
                    && merchantTerminalId.Value != sessionTerminalId.Value,
                paymentReference ?? string.Empty,
                CurrentCorrelationId);
        }

        #endregion

        [RemoteService(false)]
        public async Task<InitiatePaymentResultDto> InitiatePaymentAsync(InitiatePaymentDto input)
        {
            // 1. PDV validation
            var pdvResponse = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
            if (pdvResponse == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidPdv"], input.PdvCode);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_PDV,
                    message: L["Exception:Payment:InvalidPdv"])
                    .WithData("PdvCode", input.PdvCode);
            }

            // 2. Terminal validation.
            // The push DTO carries the device's SerialNumber, so this names the EXACT row rather than
            // resolving a sibling and then failing the serial guard below on a mismatch that is not a
            // mismatch. (code, serial) is unique among live enrolled rows.
            var terminalResponse = await _posAuthService.GetTerminalByCodeAsync(
                input.TerminalId, input.SerialNumber);
            if (terminalResponse == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidTerminal"], input.TerminalId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalId", input.TerminalId);
            }
            var terminalGuid = Guid.Parse(terminalResponse.Id);

            // 2b. MULTI-MERCHANT role checks (E6). PUSH is a server-to-server call from the biller
            // platform and normally carries no terminal session, so the box it names is proven by the
            // SERIAL below, not by a token; the session check here only bites if one is presented anyway.
            EnsureNamedTerminalIsNotAHost(terminalResponse, input.TerminalId, PaymentModeCodes.TPE_PUSH); // S6.2
            var pushHostTerminalId = EnsureHostedTerminalStandsOnTheCallersBox(                           // S6.1
                terminalResponse, input.TerminalId, PaymentModeCodes.TPE_PUSH, sessionRequired: false);

            // 3. Operator validation
            var operatorResponse = await _merchantConfigService.GetOperatorByActorIdAsync(pdvResponse.ParentActorId.ToString());
            if (operatorResponse == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidOperator"], input.MerchantCode);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_OPERATOR,
                    message: L["Exception:Payment:InvalidOperator"])
                    .WithData("MerchantCode", input.MerchantCode);
            }

            // Mode validation
            var requestedMode = await _actorPaymentModeRepository.FindModeByCodeAndActorAsync(
                PaymentModeCodes.TPE_PUSH,
                ActorType.Terminal,
                terminalGuid,
                pdvResponse.ActorId,
                operatorResponse.ActorId);


            if (requestedMode == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_MODE_NOT_ENABLED,
                    message: L["Exception:Payment:PaymentModeNotEnabled"])
                    .WithData("PaymentMode", PaymentModeCodes.TPE_PUSH)
                    .WithData("TerminalCode", input.TerminalId)
                    .WithData("ActorId", terminalResponse.ActorId);
            }

            // NOTE: no conditional-auth enforcement here. `initiate` is the external biller-platform
            // push ([Authorize("CmiPayment")]), a server-to-server call with NO TPE terminal/user
            // token. The TPE operator-auth decision belongs to the TPE-initiated flows (extractive /
            // declarative) and the terminal-only confirm/status endpoints keep [POSAuthorize].


            // 4. Biller validation
            var billerResponse = await _merchantConfigService.GetBillerByCodeAsync(input.CreancierId);
            if (billerResponse == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidBiller"], input.TerminalId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_BILLER,
                    message: L["Exception:Payment:InvalidBiller"])
                    .WithData("BillerCode", input.TerminalId);
            }

            // 5. Bill validation
            var billResponse = await _merchantConfigService.GetBillByCodeAsync(input.CreanceId);
            if (billResponse == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidBill"], input.TerminalId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_BILL,
                    message: L["Exception:Payment:InvalidBill"])
                    .WithData("BillCode", input.TerminalId);
            }



            // 5b. ENTITLEMENT. Everything above is existence or referential integrity: the biller
            // exists, the bill exists, the bill belongs to the biller. None of it asks whether this
            // terminal's merchant is allowed to SELL that bill. The catalogue read scopes what a
            // terminal may see to its bill group and the payment path never re-checked it, so a
            // caller knowing any (biller, bill) pair could pay it against any terminal.
            await EnforceBillEntitlementAsync(
                terminalBillGroupId: terminalResponse.BillGroupId,
                pdvBillGroupId: pdvResponse.BillGroupId,
                billCode: input.CreanceId,
                flow: PaymentModeCodes.TPE_PUSH,
                terminalCode: input.TerminalId);

            // S6.3 — the serial belongs to the BOX. For a standalone terminal the box and the merchant are
            // the same row, so this resolves to terminalResponse and the comparison is unchanged; for a
            // hosted row it resolves to its host, whose serial is the only real one in the pair.
            var serialAuthority = await ResolveSerialAuthorityAsync(terminalResponse, pushHostTerminalId);

            if (!string.Equals(serialAuthority.SerialNumber, input.SerialNumber, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH,
                    message: L["Terminal:SerialNumberMismatch"])
                    .WithData("SerialNumber", input.SerialNumber);
            }


            if (terminalResponse.PdvId != pdvResponse.ActorId.ToString())
            {
                _logger.LogWarning(L["Log:Payment:TerminalNotLinkedToPdv"], input.TerminalId, input.PdvCode);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_TERMINAL_NOT_LINKED_TO_PDV,
                    message: L["Exception:Payment:TerminalNotLinkedToPdv"])
                    .WithData("TerminalId", input.TerminalId);
            }

            if (billResponse.BillerId != billerResponse.BillerId)
            {
                _logger.LogWarning(L["Log:Payment:BillNotLinkedToBiller"], billResponse.BillId, billerResponse.ActorId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_BILL_NOT_LINKED_TO_BILLER,
                    message: L["Exception:Payment:BillNotLinkedToBiller"])
                    .WithData("BillId", billResponse.BillId);
            }


            // Aggregator boundary (ADR-002): the aggregator names the method (PAYMENT_CARD / QR_CODE_FATOURATI)
            // or sends an internal code; from here on only the internal code exists. Null when it sent none.
            var internalPaymentMethod = PaymentMethodCodeMapper.FromAggregatorMethod(input.PaymentMethod);



            var enabledMethods = await _actorPaymentMethodRepository
                .GetEnabledMethodsByActorHierarchyAsync(
                    ActorType.Terminal,
                    terminalGuid,
                    pdvResponse.ActorId,
                    operatorResponse.ActorId,
                    PaymentFlowType.Push);

            if (!enabledMethods.Any())
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NO_METHODS_CONFIGURED,
                    message: L["Exception:Payment:NoMethodsConfigured"])
                    .WithData("TerminalCode", input.TerminalId)
                    .WithData("ActorId", terminalGuid)
                    .WithData("PaymentFlow", PaymentFlowType.Push.ToString());
            }


            // --- Payment Creation ---
            var paymentId = Guid.NewGuid();

            var payment = new Payment(
                id: paymentId,
                reference: PaymentHelpers.GenerateReference(paymentId),
                terminalId: terminalGuid,
                terminalRef: input.TerminalId,
                totalAmount: input.TotalAmount,
                paymentStatus: PaymentStatus.Initiated,
                currency: input.Currency,
                transactionRef: input.TokenRef,
                paymentMethod: internalPaymentMethod,
                paymentMode: input.PaymentMode ?? PaymentModeCodes.TPE_PUSH,
                operatorCode: operatorResponse.ActorCode,
                store: input.Store,
                pdvCode: input.PdvCode,
                cashierId: input.CashierId,
                qrCode: input.QrCode,
                // D12 — the REGISTERED serial, not the one the body happened to spell. The guard above
                // is OrdinalIgnoreCase, so "sn-1" is accepted for a box registered as "SN-1"; persisting
                // the body value made a stored field caller-controlled and left the audit trail
                // disagreeing with the directory about the same piece of hardware. The confirm-side
                // comparison (NotifyPaymentStatusAsync -> ValidateEquality) is OrdinalIgnoreCase too, so
                // a device that keeps sending its own casing still matches.
                serialNumber: serialAuthority.SerialNumber,
                orderId: input.OrderId,
                creancierId: input.CreancierId,
                creanceId: input.CreanceId,
                merchantCode: input.MerchantCode,
                paymentChannel: PaymentConsts.DefaultPaymentChannel
            );

            //  NEW: Persist payment immediately so every attempt is recorded
            await _paymentRepository.InsertAsync(payment, autoSave: true);

            // E8/S8.4 — on PUSH the box is proven by the serial, not by a session, so the "session" id
            // recorded here is the box the merchant was found to stand on (null for a standalone row).
            LogMerchantAttribution(
                flow: PaymentModeCodes.TPE_PUSH,
                operation: "InitiatePayment",
                merchantTerminalId: terminalGuid,
                sessionTerminalId: pushHostTerminalId ?? terminalGuid,
                paymentReference: payment.Reference);

            // E7/S7.2 — resolved once, here, by the code that already proved (S6.1/S6.3) that this
            // merchant stands on this box. `pushHostTerminalId` is null for a standalone terminal, where
            // the box IS the terminal, so the address below is the same one PUSH has always used.
            var pushTarget = new TpePushTarget(
                HostTerminalId: (pushHostTerminalId ?? terminalGuid).ToString(),
                TerminalCode: terminalResponse.ExternalTerminalId,
                PdvCode: pdvResponse.ActorCode);

            //var enabledMethods = await _actorPaymentMethodRepository.GetEnabledMethodsByActorIdAndFlowTypeAsync(pdvResponse.ActorId, PaymentFlowType.Push);

            //if (!enabledMethods.Any())
            //{
            //    payment.MarkAsFailed(L["Exception:Payment:NoMethodsConfigured"]);
            //    _logger.LogWarning(L["Log:Payment:NoMethodsConfigured"], pdvResponse.ActorCode);
            //    throw new BusinessException(L["Exception:Payment:NoMethodsConfigured"]).WithData("TerminalId", pdvResponse.ActorCode);
            //}

            // --- CASE 1: Client provided method ---
            if (!string.IsNullOrWhiteSpace(internalPaymentMethod))
            {
                var selectedMethod = enabledMethods.FirstOrDefault(m => m.Code == internalPaymentMethod);
                if (selectedMethod == null)
                {
                    var errorMessage = string.Format(L["Exception:Payment:InvalidMethod"], internalPaymentMethod);
                    payment.MarkAsFailed(errorMessage);
                    await _paymentRepository.UpdateAsync(payment, autoSave: true);
                    _logger.LogWarning(L["Log:Payment:InvalidMethod"], input.TerminalId, internalPaymentMethod);
                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_INVALID_METHOD,
                        message: errorMessage)
                        .WithData("TerminalId", input.TerminalId)
                        .WithData("MethodCode", internalPaymentMethod);
                }
                await ProcessPaymentWithMethodAsync(payment, selectedMethod.Code, input, pdvResponse, operatorResponse, billerResponse, pushTarget);
            }
            else
            {
                if (enabledMethods.Count == 1)
                {
                    var singleMethod = enabledMethods.First();
                    await ProcessPaymentWithMethodAsync(payment, singleMethod.Code, input, pdvResponse, operatorResponse, billerResponse, pushTarget);
                }
                else
                {
                    payment.SetAwaitingMethodSelection();
                    await _paymentRepository.UpdateAsync(payment, autoSave: true);

                    // E7/S7.2 — addressed to the box, describing the merchant. The device answers this
                    // one on GET {reference}/details/{methodCode}, where S7.4 checks the echo.
                    var payload = pushTarget.Describe(new TpeMethodSelectPayload
                    {
                        Payload = NotificationPayloadMapper.ToMethodSelectDto(
                            input,
                            payment,
                            pdvResponse,
                            operatorResponse,
                            billerResponse)
                    });
                    await PushAfterCommitAsync("MethodSelection", payment.Reference,
                        () => _notificationClient.RequestPaymentMethodSelectionAsync(pushTarget.HostTerminalId, payload));
                }
            }

            return new InitiatePaymentResultDto
            {
                PaymentReference = payment.Reference,
                RequiresMethodSelection = (string.IsNullOrWhiteSpace(internalPaymentMethod) && enabledMethods.Count > 1)
            };
        }

        // E7/S7.2 — `pushTarget` is the box to notify and the merchant to name, resolved by the caller.
        // Passed in rather than re-derived so the two pushes below cannot disagree with the
        // method-selection push about which device is holding this transaction.
        private async Task ProcessPaymentWithMethodAsync(
            Payment payment,
            string methodCode,
            InitiatePaymentDto input,
            PdvCompleteInfo pdvInfo,
            OperatorCompleteInfo operatorInfo,
            BillerCompleteInfo billerInfo,
            TpePushTarget pushTarget)
        {
            payment.SetMethodAndPrepareForProcessing(methodCode);
            await _paymentRepository.UpdateAsync(payment, autoSave: true);

            // NEW: Skip Fatourati service call for method "2" (
            // )
            if (methodCode == PaymentMethodCodes.FATOURATI)
            {
                // For method "2", we don't need to call Fatourati service
                // Just set the appropriate waiting status and notify the terminal

                _paymentValidation.ValidateQrCode(payment.QrCode);

                var response = FatouratiRequestMapper.MapPaymentToFatouratiResponse(payment, input, pdvInfo, operatorInfo, billerInfo);

                var directPaymentPayload = pushTarget.Describe(new TpePaymentPushPayload
                {
                    PaymentReference = payment.Reference,
                    PaymentMethode = PaymentMethodCodes.FATOURATI,
                    Payload = response // No Fatourati details needed for method "2"
                });

                // Status first, THEN the push. The device reads the payment back as soon as it is
                // notified, so the row it finds must already carry its final status - pushing first
                // raced the device against this very update.
                payment.SetPushedWaitingFatourati();
                await _paymentRepository.UpdateAsync(payment, autoSave: true);

                await PushAfterCommitAsync("PaymentPush/Fatourati", payment.Reference,
                    () => _notificationClient.PushPaymentAsync(pushTarget.HostTerminalId, directPaymentPayload));

                return; // Exit early, no Fatourati call needed
            }

            // Continue with Fatourati flow only for PaymentByCardMethod
            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            var fatouratiDetails = await _fatouratiClient.GetPaymentDetailsAsync(
                request, await ResolveFatouratiSyncTimeoutAsync());
            if (fatouratiDetails == null)
            {
                payment.MarkAsFailed(L["Exception:Payment:NoFatouratiResponse"]);
                await _paymentRepository.UpdateAsync(payment, autoSave: true);
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE,
                    message: L["Exception:Payment:NoFatouratiResponse"]);
            }

            if (fatouratiDetails.CodeRetour != PaymentConsts.FatouratiSuccessCode)
            {
                var errorMessage = string.Format(L["Exception:Payment:FatouratiError"], fatouratiDetails.CodeRetour, fatouratiDetails.Msg);
                WarnIfTheFailureRecordIsAtRisk(payment.Reference, fatouratiDetails.CodeRetour);
                payment.MarkAsFailed($"{errorMessage} + GetImpayes Response: {fatouratiDetails.CodeRetour} + {fatouratiDetails.Msg}");
                await _paymentRepository.UpdateAsync(payment, autoSave: true);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                    message: errorMessage)
                    .WithData("CodeRetourFatourati", fatouratiDetails.CodeRetour)
                    .WithData("MsgFatourati", fatouratiDetails.Msg)
                    .WithData("RefTxFatourati", fatouratiDetails.RefTxFatourati);
            }

            payment.ExternalRef = fatouratiDetails.RefTxFatourati;
            payment.Articles = fatouratiDetails.ImpayesParams ?? new List<ImpayeParam>();
            MapGlobalParamsToExtraProperties(payment, fatouratiDetails.GlobalParams);

            // Persist before notifying external system
            await _paymentRepository.UpdateAsync(payment, autoSave: true);

            var pushPayload = pushTarget.Describe(new TpePaymentPushPayload
            {
                PaymentReference = payment.Reference,
                PaymentMethode = payment.PaymentMethod,
                Payload = fatouratiDetails
            });

            // Status first, THEN the push - same reason as the method "2" branch above. This is the
            // exact path the .132 incident came through.
            payment.SetPushedWaitingApp2App();
            await _paymentRepository.UpdateAsync(payment, autoSave: true);

            await PushAfterCommitAsync("PaymentPush/Card", payment.Reference,
                () => _notificationClient.PushPaymentAsync(pushTarget.HostTerminalId, pushPayload));
        }

        /// <summary>
        /// Sends a device push only once the current transaction has COMMITTED.
        ///
        /// <para>
        /// THE BUG THIS FIXES, measured on .132. A push was sent from inside the initiating
        /// transaction, so the device was told about a payment that no other connection could see yet:
        /// </para>
        /// <code>
        /// 14:54:15  POST /api/payment/initiate   starts
        /// 14:54:16  payment row created          (inside the open transaction)
        /// 14:54:17  PUSH sent to the device
        /// 14:54:20  device calls GET {ref}/details/1
        /// 14:54:21  -> PAYMENT_NOT_FOUND         the row is not visible yet
        /// 14:54:22  initiate finishes (7.4s)     COMMIT happens here
        /// 14:54:59  device retries               -> 200
        /// </code>
        /// <para>
        /// The call site already said "Persist before notifying external system" and used
        /// <c>autoSave: true</c>. That is a FLUSH, not a commit: under the ambient transaction the rows
        /// are written but stay invisible to every other connection until the request ends. The device
        /// is simply faster than the server - three seconds against seven.
        /// </para>
        /// <para>
        /// It also removes the worse, quieter failure: a push that SUCCEEDS and is then rolled back by
        /// a later step left the device holding a reference to a payment that never existed.
        /// </para>
        /// <para>
        /// THE TRADE ACCEPTED HERE: a push can no longer roll the payment back, so if it fails after
        /// the commit the payment exists and the device was never told. That is logged as a stable,
        /// alertable event and deliberately NOT rethrown - throwing from an OnCompleted handler would
        /// answer the caller an error for a payment that is committed and real, which is a worse lie
        /// than the one being fixed. The device also recovers by itself: it polls the same endpoint.
        /// </para>
        /// </summary>
        private async Task PushAfterCommitAsync(string kind, string reference, Func<Task> push)
        {
            var uow = CurrentUnitOfWork;

            if (uow == null)
            {
                // No ambient transaction to wait for - nothing is hidden, so send it now. Deferring
                // here would drop the push entirely.
                await push();
                return;
            }

            uow.OnCompleted(async () =>
            {
                try
                {
                    await push();
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "PAYMENT_PUSH_AFTER_COMMIT_FAILED Kind={Kind} PaymentRef={Reference} - the "
                        + "payment is committed but the device was not notified; it will recover only "
                        + "by polling",
                        kind, reference);
                }
            });
        }

        private void MapGlobalParamsToExtraProperties(Payment payment, List<GlobalParam> globalParams)
        {
            if (globalParams == null || !globalParams.Any())
                return;

            foreach (var globalParam in globalParams)
            {
                if (string.IsNullOrWhiteSpace(globalParam.NomChamp))
                    continue;

                // Store all three properties of GlobalParam
                payment.SetProperty($"{globalParam.NomChamp}_Libelle", globalParam.Libelle);
                payment.SetProperty($"{globalParam.NomChamp}_NomChamp", globalParam.NomChamp);
                payment.SetProperty($"{globalParam.NomChamp}_ValeurChamp", globalParam.ValeurChamp);
            }
        }

        [RemoteService(false)]
        public async Task<PaymentConfirmationResultDto> UpdatePaymentStatusAsync(UpdatePaymentStatusDto input, PaymentOperationType operation)
        {
            var payment = await _paymentRepository.FindByReferenceAsync(input.PaymentRef)
                ?? throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"]);

            // F-17: the caller may only act on a payment inside its accessible actor scope. Placed BEFORE
            // the state check and before anything upstream, so a refused caller changes nothing and
            // triggers nothing. The scope already includes the terminals hosted on a multi-merchant box
            // (AccessibleActorScopeResolver, E6/S6.4), so a host acting for its merchant still passes.
            await EnsurePaymentInCallerScopeAsync(payment, input.PaymentRef);

            switch (operation)
            {
                case PaymentOperationType.Confirmation:
                    if (!PaymentHelpers.CanTransitionToConfirmation(payment.PaymentStatus))
                        throw new UserFriendlyException(
                            code: PaymentErrorCodes.PAYMENT_INVALID_STATE_FOR_CONFIRMATION,
                            message: L["Exception:Payment:InvalidStateForDetails"]);

                    var confirmResult = await _paymentProcessingService.ProcessPaymentConfirmationAsync(payment, input);

                    // Persist the TPE-printed tickets out-of-band. Publishing to the (outboxed)
                    // distributed event bus runs the receipt save in a SEPARATE unit of work, so a
                    // receipt-persistence failure can never roll back this confirmed payment.
                    // The event is written to the outbox atomically with the payment update, so it
                    // is delivered if and only if the confirmation commits.
                    if (!string.IsNullOrWhiteSpace(input.TicketPorteur) ||
                        !string.IsNullOrWhiteSpace(input.TicketCommercant))
                    {
                        await _distributedEventBus.PublishAsync(new PaymentReceiptsReceivedEto
                        {
                            PaymentId = payment.Id,
                            PaymentReference = payment.Reference,
                            TicketPorteur = input.TicketPorteur,
                            TicketCommercant = input.TicketCommercant
                        });
                    }

                    return confirmResult;

                default:
                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.PAYMENT_UNSUPPORTED_OPERATION,
                        message: L["Exception:Payment:MethodNotSupported"]);
            }
        }

        [RemoteService(false)]
        public async Task<PaymentStatusDto> GetPaymentStatusAsync(string reference)
        {
            var payment = await _paymentRepository.FindByReferenceAsync(reference);
            if (payment == null)
            {
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"]);
            }

            // F-17: the caller may only act on a payment inside its accessible actor scope. Placed BEFORE
            // the state check and before anything upstream, so a refused caller changes nothing and
            // triggers nothing. The scope already includes the terminals hosted on a multi-merchant box
            // (AccessibleActorScopeResolver, E6/S6.4), so a host acting for its merchant still passes.
            await EnsurePaymentInCallerScopeAsync(payment, reference);

            return new PaymentStatusDto
            {
                Reference = payment.Reference,
                Status = payment.PaymentStatus.ToString(),
                FailureReason = payment.FailureReason
            };

        }

        [RemoteService(false)]
        public async Task<GetImpayesResponse> GetPaymentDetailsAsync(string reference, string methodCode, string terminalCode = null)
        {
            // 1. Find payment by reference
            var payment = await _paymentRepository.FindByReferenceAsync(reference);
            if (payment == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"])
                    .WithData("Reference", reference);
            }


            var terminalId = RequireCallerTerminalId(L["Exception:Payment:UserNotAutorize"]);

            // D8 (F-17 family) — horizontal BOLA guard, the same one every sibling by-reference read
            // uses. This endpoint read the terminal claim and then never compared it with
            // payment.TerminalId: the claim was a lookup key for the method hierarchy and nothing else,
            // so any terminal sharing the payment's PDV/operator method configuration could read another
            // terminal's impayés by quoting its reference. Out-of-scope is answered as not-found, byte
            // for byte what GetPaymentByReferenceAsync answers, so existence is not disclosed.
            //
            // Placed after the claim check, not before it, so a caller with no terminal session is still
            // told that rather than being handed a not-found for a payment that does exist.
            await EnsurePaymentInCallerScopeAsync(payment, reference);

            // E7/S7.4 — the MethodSelection return path. `terminalCode` is the echo of what the push said;
            // it is compared against the payment's own row and then thrown away. Nothing below is looked
            // up by it. Omitting it skips only that comparison — the role and parent-link checks on the
            // payment's own terminal run either way, so leaving the field out is not a way past them.
            await EnsureReturnedTerminalCodeMatchesPaymentAsync(payment, terminalCode, ReturnPathMethodSelection);

            // 2. PDV validation
            var pdvResponse = await _merchantConfigService.GetPdvByCodeAsync(payment.PdvCode);
            if (pdvResponse == null)
            {
                _logger.LogWarning(L["Log:Payment:InvalidPdv"], payment.PdvCode);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_PDV,
                    message: L["Exception:Payment:InvalidPdv"])
                    .WithData("PdvCode", payment.PdvCode);
            }
            // 2. Operator validation
            var operatorResponse = await _merchantConfigService.GetOperatorByCodeAsync(payment.OperatorCode);
            if (operatorResponse == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_OPERATOR,
                    message: L["Exception:Payment:InvalidOperator"])
                    .WithData("OperatorCode", payment.OperatorCode);

            // 2. Biller validation
            var billerResponse = await _merchantConfigService.GetBillerByCodeAsync(payment.CreancierId);
            if (billerResponse == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_BILLER,
                    message: L["Exception:Payment:InvalidBiller"])
                    .WithData("BillerCode", payment.CreancierId);

            // 2. Validate method
            //var enabledMethods = await _actorPaymentMethodRepository.GetEnabledMethodsByActorIdAndFlowTypeAsync(pdvResponse.ActorId, PaymentHelpers.MapPaymentModeToFlowType(payment.PaymentMode));

            //var selectedMethod = enabledMethods.FirstOrDefault(m => m.Code == methodCode);
            //if (selectedMethod == null)
            //{
            //    payment.MarkAsFailed(string.Format(L["Exception:Payment:InvalidMethod"], methodCode));
            //    await _paymentRepository.UpdateAsync(payment, autoSave: true);
            //    _logger.LogWarning(L["Log:Payment:InvalidMethod"], pdvResponse.ActorId, methodCode);
            //    throw new BusinessException(L["Exception:Payment:InvalidMethod"]).WithData("PdvCode", pdvResponse.ActorId).WithData("MethodCode", methodCode);
            //}

            var selectedMethod = await _actorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(
                    methodCode,
                    ActorType.Terminal,
                    terminalId,
                    pdvResponse.ActorId,
                    operatorResponse.ActorId,
                    PaymentHelpers.MapPaymentModeToFlowType(payment.PaymentMode));

            if (selectedMethod == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_PAYMENT_METHOD_NOT_ENABLED,
                    message: L["Exception:Payment:PaymentMethodNotEnabled"])
                    .WithData("PaymentMethod", methodCode)
                    .WithData("TerminalId", terminalId)
                    .WithData("PaymentFlow", PaymentHelpers.MapPaymentModeToFlowType(payment.PaymentMode).ToString());
            }

            // Idempotency + history support.
            // The Fatourati GetImpayes call (which mints a new refTxFatourati) must happen ONLY when the
            // payment method has not been selected yet. initiate leaves the payment in
            // WaitingMethodSelection only when no method was specified (multi-method). In EVERY other
            // status — method already selected (active) OR settled/history (Completed, Rejected,
            // Canceled, Reversal, Void, ...) — we return the impayés already stored on the payment,
            // WITHOUT calling Fatourati and WITHOUT regenerating refTxFatourati. This keeps /details
            // idempotent (no ref drift on repeated calls) and makes it usable from the history screen.
            if (payment.PaymentStatus != PaymentStatus.WaitingMethodSelection)
            {
                _logger.LogInformation(
                    "Returning stored impayés for payment {Reference} (status={Status}) without calling Fatourati.",
                    reference, payment.PaymentStatus?.ToString() ?? "null");

                // Card returns the stored impayés (real refTxFatourati). QR/Fatourati (method "2") or a
                // never-fetched payment has no refTxFatourati -> derive from the payment fields.
                // Never a placeholder ref.
                if (methodCode == PaymentMethodCodes.FATOURATI || string.IsNullOrWhiteSpace(payment.ExternalRef))
                {
                    return FatouratiRequestMapper.MapPaymentToFatouratiResponse(
                        payment, pdvResponse, operatorResponse, billerResponse);
                }

                return FatouratiRequestMapper.BuildImpayesResponseFromStoredPayment(payment);
            }

            // --- Method not selected yet (WaitingMethodSelection): select it and fetch impayés once. ---
            payment.SetMethodAndPrepareForProcessing(methodCode);
            await _paymentRepository.UpdateAsync(payment);



            // Skip Fatourati service call for method "2"(PaymentByFatouratiMethod)
            if (methodCode == PaymentMethodCodes.FATOURATI)
            {
                // For method "2", we don't need to call Fatourati service
                _logger.LogInformation(L["Log:Payment:SkippingFatouratiForMethodQR"], reference, methodCode);

                _paymentValidation.ValidateQrCode(payment.QrCode);
                // Set waiting status for method "2"
                payment.SetPushedWaitingFatourati();
                await _paymentRepository.UpdateAsync(payment);

                // Return a mock/default response for method "2"
                var response = FatouratiRequestMapper.MapPaymentToFatouratiResponse(payment, pdvResponse, operatorResponse, billerResponse);
                return response;
            }

            // The mapper derives the wire modeID from payment.PaymentMethod (set to methodCode just above) and
            // keeps the internal code for the key. Nothing may reassign ModeID after this point (ADR-002).
            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);
            // 5. Call external Fatourati service
            _logger.LogInformation(L["Log:Payment:CallingFatouratiForDetails"], reference, methodCode);
            var fatouratiDetails = await _fatouratiClient.GetPaymentDetailsAsync(
                request, await ResolveFatouratiSyncTimeoutAsync());

            if (fatouratiDetails == null)
            {
                payment.MarkAsFailed("No response from Fatourati.");
                await _paymentRepository.UpdateAsync(payment);
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE,
                    message: L["Exception:Payment:NoFatouratiResponse"]);
            }

            // 6. Enrich entity with external data
            payment.ExternalRef = fatouratiDetails.RefTxFatourati;
            payment.Articles = fatouratiDetails.ImpayesParams ?? new List<ImpayeParam>();
            MapGlobalParamsToExtraProperties(payment, fatouratiDetails.GlobalParams);

            if (fatouratiDetails.CodeRetour != "000")
            {
                var errorMessage = $"Fatourati error {fatouratiDetails.CodeRetour}: {fatouratiDetails.Msg}";
                payment.MarkAsFailed(errorMessage);
                await _paymentRepository.UpdateAsync(payment);
                throw new UserFriendlyException(errorMessage);
            }

            // 7. Transition to the correct "waiting" state
            if (methodCode == PaymentMethodCodes.CARD)
            {
                payment.SetPushedWaitingApp2App();
            }

            await _paymentRepository.UpdateAsync(payment);

            // 8. Map the final, updated entity to a DTO and return it
            _logger.LogInformation(L["Log:Payment:DetailsRetrieved"], reference);
            return fatouratiDetails;
        }

        [RemoteService(false)]
        public async Task<GetImpayesResponse> GetFatouratiImpaysAsync(GetFatouratiImpayesRequest input)
        {
            // S1.2 — the merchant this consultation is made as is DERIVED from the named terminal's PDV,
            // never taken from input.OperatorCode. This path persists nothing: the value goes straight out
            // as the AquereurID and selects the MAC signing secret, so the body must not be able to pick it.
            var pdvEntity = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
            if (pdvEntity == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_PDV,
                    message: L["Exception:Payment:InvalidPdv"])
                    .WithData("PdvCode", input.PdvCode);

            var terminalResponse = await ResolveNamedTerminalAsync(input.TerminalCode);
            if (terminalResponse == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalCode", input.TerminalCode);
            if (!Guid.TryParse(terminalResponse.Id, out var terminalId))
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalId", terminalResponse.Id);

            // E6/S6.2 + S6.1 — role and parent-link checks, BEFORE the merchant is derived: a box never
            // settles, and a merchant may only be transacted for by the box it stands on. Null for a
            // standalone terminal, in which case everything below is exactly what it was.
            var hostTerminalId = EnsureTerminalMaySettleForCaller(
                terminalResponse, input.TerminalCode, PaymentModeCodes.EXTRACTIVE);

            // E8/S8.4 — this path persists nothing, but it signs a Fatourati call as a merchant, which is
            // exactly the kind of act an investigation has to be able to attribute past the box.
            LogMerchantAttribution(
                flow: PaymentModeCodes.EXTRACTIVE,
                operation: "GetFatouratiImpayes",
                merchantTerminalId: terminalId,
                sessionTerminalId: hostTerminalId ?? CurrentSessionTerminalId() ?? terminalId,
                paymentReference: null);

#pragma warning disable CS0618 // S1.4: the deprecated field is read for the mismatch count only.
            var operatorEntity = await ResolveOwningOperatorAsync(
                pdvEntity, terminalResponse, input.TerminalCode, input.OperatorCode, PaymentModeCodes.EXTRACTIVE);
#pragma warning restore CS0618

            // Conditional (PDV x mode) authentication enforcement (data-driven, cached; legacy fallback).
            // Same actor hierarchy and terminal-id expression as CreatePaymentAsync (Terminal -> PDV -> Operator).
            await AuthRequirementEnforcer.EnsureSatisfiedAsync(
                ActorType.Terminal, terminalId, pdvEntity.ActorId, operatorEntity.ActorId, PaymentModeCodes.EXTRACTIVE,
                hostTerminalId);

            // ENTITLEMENT. Refused here rather than after the Fatourati round trip: a consultation for
            // a bill the merchant may not sell still reaches the biller as that merchant, and the
            // answer discloses whether the bill exists and what is owed on it. Cheaper and quieter to
            // refuse before asking.
            await EnforceBillEntitlementAsync(
                terminalBillGroupId: terminalResponse.BillGroupId,
                pdvBillGroupId: pdvEntity.BillGroupId,
                billCode: input.BillCode,
                flow: PaymentModeCodes.EXTRACTIVE,
                terminalCode: input.TerminalCode);

            var request = FatouratiRequestMapper.MapImpayesToFatouratiRequest(input, operatorEntity.ActorCode);

            var fatouratiDetails = await _fatouratiClient.GetPaymentDetailsAsync(
                request, await ResolveFatouratiSyncTimeoutAsync());

            if (fatouratiDetails == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NO_FATOURATI_RESPONSE,
                    message: L["Exception:Payment:NoFatouratiResponse"])
                    .WithData("TerminalCode", input.TerminalCode);
            }

            if (fatouratiDetails.CodeRetour != PaymentConsts.FatouratiSuccessCode)
            {
                var errorMessage = string.Format(L["Exception:Payment:FatouratiError"], fatouratiDetails.CodeRetour, fatouratiDetails.Msg);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                    message: errorMessage)
                    .WithData("CodeRetourFatourati", fatouratiDetails.CodeRetour)
                    .WithData("MsgFatourati", fatouratiDetails.Msg)
                    .WithData("RefTxFatourati", fatouratiDetails.RefTxFatourati)
                    .WithData("TerminalCode", input.TerminalCode);
            }

            return fatouratiDetails;
        }

        [RemoteService(false)]
        public async Task<PaymentCreateDto> CreatePaymentAsync(CreatePaymentRequest input)
        {
            // Input validation using validation class
            await _paymentValidation.ValidateCreatePaymentRequestAsync(input);

            // Extract and validate terminal ID from input
            var terminalResponse = await ResolveNamedTerminalAsync(input.TerminalCode);
            if (terminalResponse == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalCode", input.TerminalCode);
            }
            if (!Guid.TryParse(terminalResponse.Id, out var terminalId))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalId", terminalResponse.Id);
            }


            // Ensure external reference is unique
            var existingPayment = await _paymentRepository.FindByExternalRefAsync(input.RefTxFatourati);
            if (existingPayment != null)
            {
                _logger.LogWarning(L["Log:Payment:DuplicateExternalRef"], input.RefTxFatourati);
                throw new UserFriendlyException(L["Exception:Payment:DuplicateExternalRef"]);
            }

            var pdvEntity = await _merchantConfigService.GetPdvByCodeAsync(input.PdvCode);
            if (pdvEntity == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_PDV,
                    message: L["Exception:Payment:InvalidPdv"])
                    .WithData("PdvCode", input.PdvCode);

            // E6/S6.2 + S6.1 — role and parent-link checks before anything is derived or banked.
            var hostTerminalId = EnsureTerminalMaySettleForCaller(
                terminalResponse, input.TerminalCode, PaymentModeCodes.EXTRACTIVE);

            // S1.1 — the merchant this payment is created as is DERIVED from the named terminal's PDV,
            // never taken from input.OperatorCode. What is banked here becomes the AquereurID on every
            // later Fatourati call for this payment, so this is the authorization decision.
#pragma warning disable CS0618 // S1.4: the deprecated field is read for the mismatch count only.
            var operatorEntity = await ResolveOwningOperatorAsync(
                pdvEntity, terminalResponse, input.TerminalCode, input.OperatorCode, PaymentModeCodes.EXTRACTIVE);
#pragma warning restore CS0618

            var requestedMode = await _actorPaymentModeRepository.FindModeByCodeAndActorAsync(
                PaymentModeCodes.EXTRACTIVE,
                ActorType.Terminal,
                terminalId,
                pdvEntity.ActorId,
                operatorEntity.ActorId);


            if (requestedMode == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_MODE_NOT_ENABLED,
                    message: L["Exception:Payment:PaymentModeNotEnabled"])
                    .WithData("PaymentMode", PaymentModeCodes.EXTRACTIVE)
                    .WithData("TerminalId", terminalId);
            }

            // Conditional (PDV × mode) authentication enforcement (data-driven, cached; legacy fallback).
            // Same actor hierarchy as the mode resolution above (Terminal → PDV → Operator).
            await AuthRequirementEnforcer.EnsureSatisfiedAsync(
                ActorType.Terminal, terminalId, pdvEntity.ActorId, operatorEntity.ActorId, PaymentModeCodes.EXTRACTIVE,
                hostTerminalId);


            // ENTITLEMENT - the same rule the push and declarative flows apply. Extractive was the
            // third path carrying a bill code and the survey found 20 live payments here that a strict
            // check refuses, so leaving it out would have made the rule enforceable on two flows and
            // bypassable on the third.
            await EnforceBillEntitlementAsync(
                terminalBillGroupId: terminalResponse.BillGroupId,
                pdvBillGroupId: pdvEntity.BillGroupId,
                billCode: input.BillCode,
                flow: PaymentModeCodes.EXTRACTIVE,
                terminalCode: input.TerminalCode);

            var requestedMethod = await _actorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(
                    input.PaymentMode,
                    ActorType.Terminal,
                    terminalId,
                    pdvEntity.ActorId,
                    operatorEntity.ActorId,
                    PaymentFlowType.Extractive);

            if (requestedMethod == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_PAYMENT_METHOD_NOT_ENABLED,
                    message: L["Exception:Payment:PaymentMethodNotEnabled"])
                    .WithData("PaymentMethod", input.PaymentMode)
                    .WithData("TerminalCode", input.TerminalCode)
                    .WithData("PaymentFlow", PaymentFlowType.Declarative.ToString());
            }


            // Validate total amount matches articles sum
            _paymentValidation.ValidateTotalAmountConsistency(input);

            //var qrcodeRequest = FatouratiRequestMapper.MapFromCreatePaymentRequestToCreateQrRequest(input);
            var paymentId = Guid.NewGuid();
            var paymentStatus = _paymentValidation.DeterminePaymentStatus(input.PaymentMode);

            // Create payment entity with proper mapping
            var payment = new Payment(
                id: paymentId,
                reference: PaymentHelpers.GenerateReference(paymentId),
                terminalId: terminalId,
                terminalRef: input.TerminalCode,
                totalAmount: input.TotalAmountTTC,
                paymentStatus: paymentStatus,
                currency: input.CodeDevise,
                transactionRef: input.TokenRef,
                paymentMethod: input.PaymentMode,
                paymentMode: input.PaymentType ?? PaymentModeCodes.EXTRACTIVE,
                operatorCode: operatorEntity.ActorCode, // S1.1 — derived, never the body's
                store: input.PdvCode,
                pdvCode: input.PdvCode,
                serialNumber: input.TerminalCode,
                orderId: input.OrderId,
                creancierId: input.BillerCode,
                creanceId: input.BillCode,
                paymentChannel: PaymentConsts.DefaultPaymentChannel,
                articles: _paymentValidation.MapArticlesWithExtraParams(input.Articles),
                isTotal: input.IsTotal,
                externalRef: input.RefTxFatourati
            );

            // Apply extra properties from input params
            _paymentValidation.ApplyExtraProperties(payment, input.Params);

            // Persist the payment with transaction handling
            await _paymentRepository.InsertAsync(payment, autoSave: true);

            // E8/S8.4 — the row is banked against the MERCHANT's terminal id; the line below is what ties
            // that row back to the box whose session created it.
            LogMerchantAttribution(
                flow: PaymentModeCodes.EXTRACTIVE,
                operation: "CreatePayment",
                merchantTerminalId: terminalId,
                sessionTerminalId: hostTerminalId ?? CurrentSessionTerminalId() ?? terminalId,
                paymentReference: payment.Reference);

            _logger.LogInformation(L["Log:Payment:CreateSuccess"], paymentId, payment.Reference);

            // Map entity to DTO
            var dto = ObjectMapper.Map<Payment, PaymentCreateDto>(payment);
            return dto;
        }

        [RemoteService(false)]
        public async Task<PaymentOperationResultDto> CancelPaymentAsync(PushCancelRequestDto input)
        {
            try
            {
                _logger.LogInformation(L["Log:Payment:AttemptingCancel"], input.TokenRef, input.TerminalId);

                // Narrow a shared terminal code to the caller's BOX. Without it a phone can cancel a
                // payment its neighbour took - same code, same PDV, same creancier, and the query
                // simply returns the most recent match.
                //
                // The BOX, not the session terminal: a payment is banked against the MERCHANT's
                // terminal while the session belongs to the box, so on a multi-merchant terminal the
                // two differ and narrowing to the session id would stop a host cancelling for its own
                // merchants. For a SoftPOS phone the box is just itself.
                var payment = await _paymentRepository.FindForCancellationAsync(
                    input.TokenRef, input.TerminalId, input.PdvCode, input.CreancierId,
                    callerTerminalIds: await ResolveCallerBoxAsync());
                if (payment == null)
                {
                    _logger.LogWarning(L["Log:Payment:CancelNotFound"], input.TokenRef, input.TerminalId);
                    return new PaymentOperationResultDto
                    {
                        Code = "404",
                        Message = $"Payment with token reference '{input.TokenRef}' for terminal '{input.TerminalId}' not found.",
                        Timestamp = DateTime.UtcNow
                    };
                }

                // If payment is in a cancellable state (Completed/Autorized), trigger full annulation flow
                if (PaymentHelpers.CanTransitionToCancelation(payment.PaymentStatus))
                {
                    var annulationInput = PaymentHelpers.BuildAnnulationInputFromPayment(payment);
                    var result = await _paymentProcessingService.ProcessPaymentAnnulationAsync(payment, annulationInput);

                    // For CARD payments requiring monetique cancellation, push to TPE
                    if (result.RequiresTpeAction == true && result.TpeAction == "CANCEL_MONETIQUE")
                    {
                        await PushCancellationToTpeAsync(payment, result.PaymentStatus);
                    }

                    _logger.LogInformation(L["Log:Payment:CancelSuccess"], input.TokenRef);

                    return new PaymentOperationResultDto
                    {
                        Code = "200",
                        Message = result.IsSuccess ? "Payment cancelled successfully" : $"Cancellation initiated: {result.Message}",
                        Timestamp = DateTime.UtcNow
                    };
                }

                // Pre-confirmation state: just mark as canceled directly (no Fatourati call needed)
                var cancellationReason = L["CanceledFromSI"];
                payment.MarkAsCanceled(cancellationReason);
                await _paymentRepository.UpdateAsync(payment, autoSave: true);

                // Push status update to TPE so it knows the transaction was cancelled
                await PushCancellationToTpeAsync(payment, payment.PaymentStatus.ToString());

                _logger.LogInformation(L["Log:Payment:CancelSuccess"], input.TokenRef);

                return new PaymentOperationResultDto
                {
                    Code = "200",
                    Message = "Payment successfully canceled",
                    Timestamp = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, L["Log:Payment:CancelError"], input.TokenRef);
                return new PaymentOperationResultDto
                {
                    Code = "500",
                    Message = $"An error occurred while canceling payment: {ex.Message}",
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        [RemoteService(false)]
        public async Task<PaymentConfirmationResultDto> CancelFromTpeAsync(TpeCancelRequestDto input)
        {
            var payment = await _paymentRepository.FindByReferenceAsync(input.PaymentRef)
                ?? throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"]);

            // E7/S7.4 — the CancellationRequest return path. Checked BEFORE the state transition, so a
            // device answering for a merchant it no longer carries cancels nothing.
            await EnsureReturnedTerminalCodeMatchesPaymentAsync(
                payment, input.TerminalCode, ReturnPathCancellationRequest);

            // F-17. EnsureReturnedTerminalCodeMatchesPaymentAsync above compares a code the DEVICE
            // ECHOES in the body, and skips that comparison entirely when the device echoes nothing —
            // it is a consistency check on client-supplied input, not an authorization check on the
            // session. This is the authorization check. Both are kept: the echo catches a device
            // answering for a merchant it no longer carries, this catches a session acting outside
            // its scope.
            await EnsurePaymentInCallerScopeAsync(payment, input.PaymentRef);

            if (!PaymentHelpers.CanTransitionToCancelation(payment.PaymentStatus))
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_STATE_FOR_CANCELLATION,
                    message: L["Exception:Payment:InvalidStateForCancellation"]);

            var annulationInput = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

            return await _paymentProcessingService.ProcessPaymentAnnulationAsync(payment, annulationInput);
        }

        [RemoteService(false)]
        public async Task<PaymentConfirmationResultDto> CancelFromBackofficeAsync(BackofficeCancelRequestDto input)
        {
            var payment = await _paymentRepository.FindByReferenceAsync(input.PaymentRef)
                ?? throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"]);

            // F-17: the caller may only act on a payment inside its accessible actor scope. Placed BEFORE
            // the state check and before anything upstream, so a refused caller changes nothing and
            // triggers nothing. The scope already includes the terminals hosted on a multi-merchant box
            // (AccessibleActorScopeResolver, E6/S6.4), so a host acting for its merchant still passes.
            await EnsurePaymentInCallerScopeAsync(payment, input.PaymentRef);

            if (!PaymentHelpers.CanTransitionToCancelation(payment.PaymentStatus))
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_STATE_FOR_CANCELLATION,
                    message: L["Exception:Payment:InvalidStateForCancellation"]);

            var annulationInput = PaymentHelpers.BuildAnnulationInputFromPayment(payment);

            var result = await _paymentProcessingService.ProcessPaymentAnnulationAsync(payment, annulationInput);

            if (result.RequiresTpeAction == true && result.TpeAction == "CANCEL_MONETIQUE")
            {
                await PushCancellationToTpeAsync(payment, result.PaymentStatus);
            }

            return result;
        }

        private async Task PushCancellationToTpeAsync(Payment payment, string status)
        {
            var terminalId = payment.TerminalId;
            if (terminalId == null || terminalId == Guid.Empty)
            {
                _logger.LogWarning("Cannot push cancellation to TPE: no terminal ID for payment {PaymentRef}", payment.Reference);
                return;
            }

            var cancellationType = status == PaymentStatus.Void.ToString() ? "Void" : "Reversal";

            var payload = new TpeCancellationPushPayload
            {
                PaymentReference = payment.Reference,
                PaymentStatus = status,
                CancellationType = cancellationType,
                Message = "Annulation demandée"
            };

            try
            {
                // E7/S7.2 — this producer runs long after the request that created the payment and holds
                // no terminal row, so the box is resolved here, once, from the payment's own terminal.
                var pushTarget = await ResolvePushTargetForPaymentAsync(payment, terminalId.Value);

                await PushAfterCommitAsync("CancellationRequest", payment.Reference,
                    () => _notificationClient.PushCancellationRequestAsync(
                        pushTarget.HostTerminalId, pushTarget.Describe(payload)));

                _logger.LogInformation(
                    "Pushed cancellation request to host {HostTerminalId} for terminal {TerminalCode} " +
                    "and payment {PaymentRef}",
                    pushTarget.HostTerminalId, pushTarget.TerminalCode, payment.Reference);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to push cancellation request to TPE for payment {PaymentRef}", payment.Reference);
            }
        }

        [RemoteService(false)]
        public async Task<PaymentOperationResultDto> NotifyPaymentStatusAsync(NotifyPaymentStatusDto input)
        {
            try
            {
                _logger.LogInformation(L["Log:Payment:NotifyReceived"], input.FatouratiTransactionNumber);

                // Validate FatouratiTransactionNumber is not empty
                _paymentValidation.ValidateNotEmpty(input.FatouratiTransactionNumber, "FATOURATI_TRANSACTION_NUMBER_EMPTY", "Fatourati transaction number is required.");

                // 1. Find payment by terminalId, pdvCode, tokenRef, and status
                // The echoed serial identifies WHICH device's payment this callback is about. A
                // terminal code can cover several phones, so without it the most recent sibling's
                // payment is fetched and the serial check below then rejects a valid callback.
                var payment = await _paymentRepository.FindByTerminalPdvTokenRefAndStatusAsync(
                    input.TerminalId, input.PdvCode, input.TokenRef, PaymentStatus.PushedWaitingFatourati,
                    serialNumber: input.SerialNumber);
                if (payment == null)
                {
                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_TOKEN_REF_NOT_FOUND,
                        message: L["Exception:Payment:PaymentNotFound"]);
                }

                // 2. Validations
                _paymentValidation.ValidateEquality(payment.SerialNumber, input.SerialNumber, "SERIAL_NUMBER_MISMATCH", "Serial Number mismatch");
                _paymentValidation.ValidateAmount(payment.TotalAmount, input.TotalAmount, "TOTAL_AMOUNT_MISMATCH", "Total amount mismatch");
                _paymentValidation.ValidateEquality(payment.OrderId, input.OrderId, "ORDER_ID_MISMATCH", "Order ID mismatch");

                payment.ExternalRef = input.FatouratiTransactionNumber;

                // 3. Update payment status
                if (PaymentHelpers.IsPaid(input.TransactionStatus))
                {
                    payment.MarkAsCompleted();
                    _logger.LogInformation(L["Log:Payment:NotifyCompleted"], payment.Reference);
                }
                else if (PaymentHelpers.IsAuthorized(input.TransactionStatus))
                {
                    payment.MarkAsAutorized();
                    _logger.LogInformation(L["Log:Payment:NotifyAutorized"], payment.Reference);
                }
                else if (PaymentHelpers.IsCancelled(input.TransactionStatus))
                {
                    var cancelReason = $"Cancelled from aggregator: Status {input.TransactionStatus}";
                    payment.MarkAsCanceled(cancelReason);
                    _logger.LogInformation(L["Log:Payment:NotifyCancelled"], payment.Reference);
                }
                else if (PaymentHelpers.IsFailed(input.TransactionStatus))
                {
                    var failureReason = $"Failed from aggregator: Status {input.TransactionStatus}";
                    payment.MarkAsFailed(failureReason);
                    _logger.LogInformation(L["Log:Payment:NotifyFailed"], payment.Reference, failureReason);
                }
                else
                {
                    _logger.LogWarning("Unknown payment status received: {Status}", input.TransactionStatus);
                }


                // 4. Persist update
                await _paymentRepository.UpdateAsync(payment, autoSave: true);

                // 5. Push notification to TPE — E7/S7.2: to the BOX's topic, naming the merchant. This is
                // the aggregator's server-to-server callback, so like the cancellation producer it holds
                // no terminal row and resolves the box from the payment.
                var terminalGuid = payment.TerminalId ?? Guid.Empty;
                var statusPushPayload = new TpePaymentStatusPushPayload
                {
                    PaymentReference = payment.Reference,
                    PaymentStatus = payment.PaymentStatus.ToString(),
                    Payload = input
                };

                var statusPushTarget = await ResolvePushTargetForPaymentAsync(payment, terminalGuid);

                await PushAfterCommitAsync("PaymentStatus", payment.Reference,
                    () => _notificationClient.PushPaymentStatusAsync(
                        statusPushTarget.HostTerminalId, statusPushTarget.Describe(statusPushPayload)));
                _logger.LogInformation(L["Log:Payment:NotifyStatusPushed"], payment.Reference);

                // 6. Return OK
                return new PaymentOperationResultDto
                {
                    Code = "200",
                    Message = "Payment status updated successfully",
                    Timestamp = DateTime.UtcNow
                };
            }
            catch (BusinessException ex)
            {
                _logger.LogWarning(ex, "Business validation failed for payment {ExternalRef}", input.FatouratiTransactionNumber);
                return new PaymentOperationResultDto
                {
                    Code = "404",
                    Message = ex.Message,
                    Timestamp = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, L["Log:Payment:NotifyError"], input.FatouratiTransactionNumber);
                return new PaymentOperationResultDto
                {
                    Code = "500",
                    Message = $"An error occurred while processing payment status: {ex.Message}",
                    Timestamp = DateTime.UtcNow
                };
            }
        }

        [RemoteService(false)]
        public async Task<LastBillResponseDto> RetrieveLastBillAsync(LastBillRequestDto input)
        {
            try
            {
                _logger.LogInformation(L["Log:Payment:RetrieveLastBillAttempt"], input.TerminalId, input.PdvCode);

                // Narrowed to the caller's BOX: "the last bill" means the last bill THIS box took, not
                // the last one anyone sharing the terminal code took. For a SoftPOS phone the box is
                // just itself, so N phones on one code stop being handed each other's bills; for a
                // multi-merchant terminal it stays the whole box, which is what it always meant.
                var payment = await _paymentRepository.FindByBdvAndTerminalAsync(
                    input.PdvCode, input.TerminalId,
                    callerTerminalIds: await ResolveCallerBoxAsync());

                if (payment == null)
                {
                    _logger.LogWarning(L["Log:Payment:RetrieveLastBillNotFound"], input.TerminalId, input.PdvCode);

                    // Throw with specific code
                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_NO_LAST_BILL_FOUND,
                        message: L["Exception:Payment:NoLastBillFound"])
                        .WithData("TerminalId", input.TerminalId)
                        .WithData("PdvCode", input.PdvCode);
                }

                _logger.LogInformation(L["Log:Payment:RetrieveLastBillSuccess"], input.TerminalId, input.PdvCode, payment.Reference);

                return new LastBillResponseDto
                {
                    MerchantCode = payment.MerchantCode,
                    Store = payment.Store,
                    PdvCode = payment.PdvCode,
                    TerminalId = payment.TerminalRef,
                    TokenRef = payment.TransactionRef,
                    TotalAmount = payment.TotalAmount,
                    Currency = payment.Currency,
                    // Internal code, like every other TPE-facing field (ADR-002, decision Q3). This used to hand
                    // the TPE the aggregator's names (PAYMENT_CARD / QR_CODE_FATOURATI) for card and QR only.
                    PaymentMethod = payment.PaymentMethod,
                    PaymentMode = payment.PaymentMode,
                    OrderId = payment.OrderId,
                    CreancierId = payment.CreancierId,
                    CreanceId = payment.CreanceId
                };
            }
            catch (BusinessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, L["Log:Payment:RetrieveLastBillError"], input.TerminalId, input.PdvCode);
                // Throw with specific code
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_RETRIEVE_LAST_BILL_UNEXPECTED_ERROR,
                    message: L["Exception:Payment:RetrieveLastBillUnexpectedError"]);
            }
        }

        [RemoteService(false)]
        public async Task<PagedResultDto<PaymentHistoryDto>> GetPaymentHistoryAsync(GetPaymentHistoryInput input)
        {
            // Validate terminal access. D9 — an all-zeros claim is refused here rather than turning the
            // page below into "every payment in the table" (EfCorePaymentRepository skips its terminal
            // predicate on Guid.Empty).
            var terminalId = RequireCallerTerminalId("Terminal ID claim is missing or invalid.");

            // MULTI-MERCHANT (E8/S8.1, decision D1) — history is the caller's whole BOX: the terminal the
            // session names PLUS every merchant standing on it. The payments a box takes are keyed on the
            // MERCHANT's terminal id (E6/S6.1), so a box reading only its own id would get an empty page
            // with a 200 — the exact failure mode this story exists to prevent.
            //
            // Not the caller's full ActorScope: that would hand an admin the entire payments table (see
            // IAccessibleActorScopeResolver.ResolveBoxTerminalIdsAsync). The key widens by one derived
            // hop; the endpoint's [RequireDualAuth] user identity and its permission still gate the call.
            // For a Standalone or Hosted terminal the set is exactly { terminalId } — today's behaviour.
            var boxTerminalIds = await _scopeResolver.ResolveBoxTerminalIdsAsync(terminalId);

            var pagedResult = await _paymentManager.GetPaymentHistoryAsync(boxTerminalIds, input);

            var paymentHistoryDtos = ObjectMapper.Map<List<Payment>, List<PaymentHistoryDto>>(pagedResult.Items.ToList());

            return new PagedResultDto<PaymentHistoryDto>(pagedResult.TotalCount, paymentHistoryDtos);
        }

        [RemoteService(false)]
        public async Task<PaymentHistoryDto> RetrieveLastBillFatouratiAsync(string terminalCode = null)
        {
            var sessionTerminalId = RequireCallerTerminalId(L["Exception:Payment:UserNotAutorize"]);

            // 1. Terminal validation — E8/S8.2: resolve the MERCHANT this pull is for, which is the
            //    session terminal for the whole standalone fleet and a named hosted terminal on a box.
            var (terminalResponse, hostTerminalId) =
                await ResolveLastBillMerchantTerminalAsync(sessionTerminalId, terminalCode);

            // From here on `terminalId` is the merchant's, not the session's. On a standalone terminal the
            // two are the same value, so every line below behaves exactly as it did.
            if (!Guid.TryParse(terminalResponse.Id, out var terminalId))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalId", terminalResponse.Id);
            }

            LogMerchantAttribution(
                flow: PaymentModeCodes.TPE_PUSH,
                operation: "RetrieveLastBillFatourati",
                merchantTerminalId: terminalId,
                sessionTerminalId: sessionTerminalId,
                paymentReference: null);

            // 2. PDV validation. D11 — two DIFFERENT faults, and they used to be indistinguishable: same
            //    code, same message, same Data key. An operator reading the response could not tell
            //    "this terminal's PdvId is not a GUID" (fix the terminal row) from "it is a GUID that
            //    names no PDV" (the PDV is missing or was deleted under it).
            if (!Guid.TryParse(terminalResponse.PdvId, out var pdvGuid))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_PDV_ID,
                    message: L["Exception:Payment:InvalidPdvId"])
                    .WithData("TerminalPdvId", terminalResponse.PdvId);
            }

            var pdvResponse = await _merchantConfigService.GetPdvByIdAsync(pdvGuid);
            if (pdvResponse == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_TERMINAL_PDV_NOT_FOUND,
                    message: L["Exception:Payment:TerminalPdvNotFound"])
                    .WithData("TerminalPdvId", pdvGuid);
            }

            _logger.LogInformation(L["Log:Payment:RetrieveLastBillAttempt"], terminalId);

            // 3. ExternalTerminalId validation. D11 — the code says the external terminal id is
            //    malformed; the message used to say "Invalid PDV code." and sent operators to the wrong
            //    row entirely.
            if (!long.TryParse(terminalResponse.ExternalTerminalId, out var externalTerminalIdLong))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT,
                    message: L["Exception:Payment:InvalidExternalTerminalIdFormat"])
                    .WithData("ExternalTerminalId", terminalResponse.ExternalTerminalId);
            }

            // 4. Call GetLastTokenAsync.
            //    E8/S8.2 + E6/S6.3 — the PDV and the external terminal id are the MERCHANT's, because
            //    that is what the bill belongs to; the SERIAL is the box's, because a hosted row carries
            //    an empty serial (the SoftPOS pattern) and the hardware the aggregator is being asked
            //    about is the box. For a standalone terminal the serial authority IS the terminal, so
            //    this is the same third argument the endpoint has always sent.
            var serialAuthority = await ResolveSerialAuthorityAsync(terminalResponse, hostTerminalId);

            var lastBill = await _aggregatorFatouratiApiClient.GetLastTokenAsync(
                pdvResponse.ActorCode,
                externalTerminalIdLong,
                serialAuthority.SerialNumber
            );

            if (lastBill == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NO_LAST_BILL_FOUND,
                    message: L["Exception:Payment:NoLastBillFound"])
                    .WithData("TerminalId", terminalId);
            }

            var operatorResponse = await _merchantConfigService.GetOperatorByActorIdAsync(pdvResponse.ParentActorId.ToString());
            if (operatorResponse == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_OPERATOR_ID,
                    message: L["Exception:Payment:InvalidOperator"])
                    .WithData("OperatorActorId", pdvResponse.ParentActorId.ToString());
            }

            // Aggregator boundary (ADR-002): the last token names the method the aggregator's way.
            var internalPaymentMethod = PaymentMethodCodeMapper.FromAggregatorMethod(lastBill.PaymentMethod);

            // 5. Create Payment
            var paymentId = Guid.NewGuid();
            var payment = new Payment(
                id: paymentId,
                reference: PaymentHelpers.GenerateReference(paymentId),
                terminalId: terminalId,
                terminalRef: lastBill.TerminalId,
                totalAmount: lastBill.TotalAmount,
                paymentStatus: PaymentStatus.Initiated,
                currency: lastBill.Currency,
                transactionRef: lastBill.TokenRef,
                paymentMethod: internalPaymentMethod,
                paymentMode: lastBill.PaymentMode ?? PaymentModeCodes.TPE_PUSH,
                operatorCode: operatorResponse.ActorCode,
                store: lastBill.Store,
                pdvCode: lastBill.PdvCode,
                cashierId: lastBill.CashierId,
                qrCode: lastBill.QrCode,
                serialNumber: lastBill.SerialNumber,
                orderId: lastBill.OrderId,
                creancierId: lastBill.CreancierId,
                creanceId: lastBill.CreanceId,
                merchantCode: lastBill.MerchantCode,
                paymentChannel: PaymentConsts.DefaultPaymentChannel
            );

            // 6. Get enabled methods
            var enabledMethods = await _actorPaymentMethodRepository.GetEnabledMethodsByActorHierarchyAsync(
                ActorType.Terminal,
                terminalId,
                pdvResponse.ActorId,
                operatorResponse.ActorId,
                PaymentFlowType.Push);

            if (!enabledMethods.Any())
            {
                payment.MarkAsFailed("No payment methods configured for the terminal.");
                await PersistFailureRecordAsync(payment);

                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NO_METHODS_CONFIGURED,
                    message: L["Exception:Payment:NoMethodsConfigured"])
                    .WithData("TerminalId", lastBill.TerminalId);
            }

            // 7. Prepare payment based on method
            if (!string.IsNullOrWhiteSpace(lastBill.PaymentMethod))
            {
                var selectedMethod = enabledMethods.FirstOrDefault(m => m.Code == internalPaymentMethod);
                if (selectedMethod == null)
                {
                    payment.MarkAsFailed($"Payment method '{lastBill.PaymentMethod}' is not enabled.");
                    await PersistFailureRecordAsync(payment);

                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_INVALID_METHOD,
                        message: string.Format(L["Exception:Payment:InvalidMethod"], lastBill.PaymentMethod))
                        .WithData("TerminalId", lastBill.TerminalId)
                        .WithData("MethodCode", lastBill.PaymentMethod);
                }

                payment = await PreparePaymentWithMethodAsync(payment, selectedMethod.Code);
            }
            else
            {
                // --- CASE 2: Auto-select or request selection ---
                if (enabledMethods.Count == 1)
                {
                    var singleMethod = enabledMethods.First();
                    payment = await PreparePaymentWithMethodAsync(payment, singleMethod.Code);
                }
                else
                {
                    payment.SetAwaitingMethodSelection();
                    await _paymentRepository.InsertAsync(payment);
                }
            }

            // 8. Safety check
            if (payment == null)
            {
                _logger.LogWarning(L["Log:Payment:RetrieveLastBillNotFound"], terminalId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"])
                    .WithData("TerminalId", terminalId);
            }

            _logger.LogInformation(L["Log:Payment:RetrieveLastBillSuccess"], terminalId, payment.PdvCode, payment.Reference);

            return ObjectMapper.Map<Payment, PaymentHistoryDto>(payment);
        }

        private async Task<Payment> PreparePaymentWithMethodAsync(Payment payment, string methodCode)
        {

            payment.SetMethodAndPrepareForProcessing(methodCode);
            await _paymentRepository.InsertAsync(payment);

            // NEW: Skip Fatourati service call for method "2" (PaymentByFatouratiMethod)
            if (methodCode == PaymentMethodCodes.FATOURATI)
            {
                // validate QR code and set the appropriate waiting status
                _paymentValidation.ValidateQrCode(payment.QrCode);
                // Set waiting status for method "2"
                payment.SetPushedWaitingFatourati();
                await _paymentRepository.UpdateAsync(payment);

                return payment; // Exit early, no Fatourati call needed
            }

            // Card / cash / cheque go to Fatourati. The mapper derives the wire modeID from payment.PaymentMethod
            // (set to methodCode above) and keeps the internal code for the key; ModeID is never reassigned (ADR-002).
            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            var fatouratiDetails = await _fatouratiClient.GetPaymentDetailsAsync(
                request, await ResolveFatouratiSyncTimeoutAsync());
            if (fatouratiDetails == null)
            {
                payment.MarkAsFailed(L["Exception:Payment:NoFatouratiResponse"]);
                await _paymentRepository.UpdateAsync(payment);
                throw new UserFriendlyException(L["Exception:Payment:NoFatouratiResponse"]);
            }

            if (fatouratiDetails.CodeRetour != PaymentConsts.FatouratiSuccessCode)
            {
                var errorMessage = string.Format(L["Exception:Payment:FatouratiError"], fatouratiDetails.CodeRetour, fatouratiDetails.Msg);
                WarnIfTheFailureRecordIsAtRisk(payment.Reference, fatouratiDetails.CodeRetour);
                payment.MarkAsFailed(errorMessage);
                await _paymentRepository.UpdateAsync(payment);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                    message: errorMessage)
                    .WithData("CodeRetourFatourati", fatouratiDetails.CodeRetour)
                    .WithData("MsgFatourati", fatouratiDetails.Msg)
                    .WithData("RefTxFatourati", fatouratiDetails.RefTxFatourati);
            }

            // Success: store external reference
            payment.ExternalRef = fatouratiDetails.RefTxFatourati;
            payment.Articles = fatouratiDetails.ImpayesParams ?? new List<ImpayeParam>();
            MapGlobalParamsToExtraProperties(payment, fatouratiDetails.GlobalParams);

            // Set waiting status for card payment
            payment.SetPushedWaitingApp2App();
            await _paymentRepository.UpdateAsync(payment);

            return payment;
        }

        [RemoteService(false)]
        public async Task<PaymentQrCodeDto> GetPaymentQrCodeAsync(string reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_REFERENCE,
                    message: L["Exception:Payment:InvalidReference"])
                    .WithData("Reference", reference);
            }

            _logger.LogInformation(L["Log:Payment:QrAttempt"], reference);

            // Fetch the payment by reference
            var payment = await _paymentRepository.FindByReferenceAsync(reference);

            if (payment == null)
            {
                _logger.LogWarning(L["Log:Payment:QrNotFound"], reference);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_QR_CODE_NOT_FOUND,
                    message: L["Exception:Payment:QrCodeNotFound"])
                    .WithData("Reference", reference);
            }

            // F-17: scope check before the QR is handed over. A payable artifact is the last thing
            // that should reach a caller outside the payment's actor scope.
            await EnsurePaymentInCallerScopeAsync(payment, reference);

            if (string.IsNullOrWhiteSpace(payment.QrCode))
            {
                _logger.LogWarning(L["Log:Payment:QrEmpty"], reference);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_QR_CODE_NOT_FOUND,
                    message: L["Exception:Payment:QrCodeNotFound"])
                    .WithData("Reference", reference);
            }

            _paymentValidation.ValidateQrCode(payment.QrCode);

            _logger.LogInformation(L["Log:Payment:QrSuccess"], reference);

            var QrObj = new PaymentQrCodeDto { };
            QrObj.QrCode = payment.QrCode;

            return QrObj;
        }

        [RemoteService(false)]
        public async Task<PaymentHistoryDto> GetPaymentByReferenceAsync(string reference)
        {
            var payment = await _paymentRepository.FindByReferenceAsync(reference);

            if (payment == null)
            {
                _logger.LogWarning(L["Log:Payment:PaymentNotFound"], reference);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"]);
            }

            _logger.LogInformation(L["Log:Payment:PaymentFound"], payment.TerminalRef, payment.PdvCode, payment.Reference);

            // F-17: horizontal BOLA guard. A caller may only read a payment within their accessible actor
            // scope (terminal → own chain; backoffice → anchors∪descendants; super-admin/cmiuser → all).
            // Out-of-scope is treated as not-found (never confirm existence). Payments with no TerminalId
            // are visible only to unrestricted callers (owner decision (a)).
            await EnsurePaymentInCallerScopeAsync(payment, reference);

            return ObjectMapper.Map<Payment, PaymentHistoryDto>(payment);
        }

        // F-17: shared scope guard for by-reference payment reads.
        private async Task EnsurePaymentInCallerScopeAsync(Payment payment, string reference)
        {
            var scope = await _scopeResolver.ResolveForCurrentCallerAsync();
            if (scope.IsUnrestricted)
            {
                return;
            }
            if (payment.TerminalId.HasValue && scope.ActorIds.Contains(payment.TerminalId.Value))
            {
                return;
            }

            _logger.LogWarning("F-17: payment {Reference} is outside the caller's actor scope; returning not-found.", reference);
            throw new BusinessException(
                code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                message: L["Exception:Payment:PaymentNotFound"]);
        }



        [RemoteService(false)]
        public async Task<PaymentHistoryDto> DeclarePaymentAsync(DeclarePaymentRequest request)
        {
            _logger.LogInformation(L["Log:Payment:DeclareAttempt"], request.BillCode, request.PdvCode);

            

            // --- 1. Validation des Entit�s ---
            var pdvEntity = await _merchantConfigService.GetPdvByCodeAsync(request.PdvCode);
            if (pdvEntity == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_PDV,
                    message: L["Exception:Payment:InvalidPdv"])
                    .WithData("PdvCode", request.PdvCode);

            var terminalEntity = await ResolveNamedTerminalAsync(request.TerminalCode);
            if (terminalEntity == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_TERMINAL,
                    message: L["Exception:Payment:InvalidTerminal"])
                    .WithData("TerminalId", request.TerminalCode);

            // E6/S6.2 + S6.1 — role and parent-link checks before the merchant is derived.
            var hostTerminalId = EnsureTerminalMaySettleForCaller(
                terminalEntity, request.TerminalCode, PaymentModeCodes.DECLARATIVE);

            // S1.3 — the merchant this declaration is made as is DERIVED from the named terminal's PDV,
            // never taken from request.OperatorCode.
#pragma warning disable CS0618 // S1.4: the deprecated field is read for the mismatch count only.
            var operatorEntity = await ResolveOwningOperatorAsync(
                pdvEntity, terminalEntity, request.TerminalCode, request.OperatorCode, PaymentModeCodes.DECLARATIVE);
#pragma warning restore CS0618

            // REMOVED 2026-09-15 — the HasActorAccess call that used to sit here.
            //
            // It asked whether the CALLER'S OWN CLAIM LIST covers these ids, reading
            // `assigned_actor_type` / `user_operators` / `user_pdvs` / `user_terminals` — claims seeded
            // from UserActorAssignments for a BACK-OFFICE USER. A POS session carries `terminal_id` and
            // none of them, and ActorType has no zero member (Operator=1, PDV=2, Terminal=3), so the
            // switch inside fell through to `_ => false` for every terminal, every time. It was not a
            // strict rule, it was a closed door: declare-payment answered 403 with a ZERO-BYTE body to
            // every TPE that ever reached it. Reproduced on .132 with SoftPOS 18000023 / PDV 1800000003
            // / operator 789 before removing it.
            //
            // It also contradicted this endpoint's own gate. [ConditionalPaymentAuth] had already
            // decided the terminal may declare — PDV 1800000003 carries AuthRequirement = 0, terminal
            // only, no user — and this overrode that unconditionally, which is what made the
            // data-driven AuthRequirement decorative on the declarative path.
            //
            // Removing rather than weakening, because the swept evidence says it was a leftover:
            // HasActorAccess had exactly ONE call site in the whole repository, this one, while
            // EnsureTerminalMaySettleForCaller has four — TPE_PUSH, both initiate paths, and here.
            // Every other payment path, extractive included, gates with the terminal-aware check alone.
            // Declare was the odd one out, and the only mode a terminal could not complete.
            //
            // What still gates this call, unchanged:
            //   - [ConditionalPaymentAuth] on the controller — the (PDV × mode) decision, and a valid
            //     terminal session is required unconditionally by it
            //   - EnsureTerminalMaySettleForCaller above — role and parent-link checks (E6/S6.2, S6.1)
            //   - ResolveOwningOperatorAsync — the merchant is DERIVED from the terminal's PDV and never
            //     taken from request.OperatorCode (S1.3), so a caller cannot declare as someone else
            //   - the ActorPaymentModes lookup below — DECLARATIVE must be enabled for this actor
            //
            // A back-office-initiated declaration, if one is ever built, needs its own check on its own
            // route; it must not be expressed as a user-scope test on the terminal's path.

            var requestedMode = await _actorPaymentModeRepository.FindModeByCodeAndActorAsync(
                PaymentModeCodes.DECLARATIVE,
                ActorType.Terminal,
                Guid.Parse(terminalEntity.ActorId),
                pdvEntity.ActorId,
                operatorEntity.ActorId);


            if (requestedMode == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_MODE_NOT_ENABLED,
                    message: L["Exception:Payment:PaymentModeNotEnabled"])
                    .WithData("PaymentMode", PaymentModeCodes.DECLARATIVE)
                    .WithData("TerminalCode", request.TerminalCode)
                    .WithData("ActorId", terminalEntity.ActorId);
            }

            // Conditional (PDV × mode) authentication enforcement (data-driven, cached; legacy fallback).
            // Same actor hierarchy as the mode resolution above (Terminal → PDV → Operator).
            await AuthRequirementEnforcer.EnsureSatisfiedAsync(
                ActorType.Terminal, Guid.Parse(terminalEntity.ActorId), pdvEntity.ActorId, operatorEntity.ActorId, PaymentModeCodes.DECLARATIVE,
                hostTerminalId);


            var billerResponse = await _merchantConfigService.GetBillerByCodeAsync(request.BillerCode);
            if (billerResponse == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_BILLER,
                    message: L["Exception:Payment:InvalidBiller"])
                    .WithData("BillerCode", request.BillerCode);

            var billResponse = await _merchantConfigService.GetBillByCodeAsync(request.BillCode);
            if (billResponse == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_INVALID_BILL,
                    message: L["Exception:Payment:InvalidBill"])
                    .WithData("BillCode", request.BillCode);

            // --- 1b. ENTITLEMENT ---
            // The declarative flow is [POSAuthorize] and reachable FROM A TERMINAL, which makes this
            // the weaker of the two paths: it checks the biller exists and the bill exists, and does
            // not even check the bill belongs to the biller as the push flow does. Asking whether the
            // merchant may sell the bill is the check that was missing entirely.
            await EnforceBillEntitlementAsync(
                terminalBillGroupId: terminalEntity.BillGroupId,
                pdvBillGroupId: pdvEntity.BillGroupId,
                billCode: request.BillCode,
                flow: PaymentModeCodes.DECLARATIVE,
                terminalCode: request.TerminalCode);

            // --- 2. Form validation ---
            var formResponse = await _merchantConfigService.GetFormByBillIdAsync(billResponse.BillId);
            if (formResponse == null)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NO_FORM_FOUND,
                    message: L["Exception:Payment:NoFormFound"])
                    .WithData("BillId", billResponse.BillId);

            // --- 3. Get System Keys ---
            var systemKeys = await _merchantConfigService.GetAllSystemKeysAsync();
            if (systemKeys == null || systemKeys.Count == 0)
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_ERROR_FETCHING_SYSTEM_KEYS,
                    message: L["Exception:Payment:ErrorFetchingSystemKeys"]);

            //// --- 4. Get enabled payment methods for Declarative flow ---
            //var enabledMethods = await _actorPaymentMethodRepository
            //    .GetEnabledMethodsByActorIdAndFlowTypeAsync(pdvEntity.ActorId, PaymentFlowType.Declarative);

            //if (!enabledMethods.Any())
            //{
            //    throw new BusinessException(L["Exception:Payment:NoDeclarativeMethodsEnabled"])
            //        .WithData("ActorId", pdvEntity.ActorId)
            //        .WithData("PDVCode", request.PdvCode);
            //}

            //// --- 5. Validate that the requested payment method is enabled ---
            //var requestedMethod = enabledMethods
            //    .FirstOrDefault(m => m.Code.Equals(request.PaymentMode, StringComparison.OrdinalIgnoreCase));

            var requestedMethod = await _actorPaymentMethodRepository
                .FindMethodByCodeAndActorHierarchyAsync(
                    request.PaymentMode,
                    ActorType.Terminal,
                    Guid.Parse(terminalEntity.ActorId),
                    pdvEntity.ActorId,
                    operatorEntity.ActorId,
                    PaymentFlowType.Declarative);

            if (requestedMethod == null)
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_PAYMENT_METHOD_NOT_ENABLED,
                    message: L["Exception:Payment:PaymentMethodNotEnabled"])
                    .WithData("PaymentMethod", request.PaymentMode)
                    .WithData("TerminalCode", request.TerminalCode)
                    .WithData("ActorId", terminalEntity.ActorId)
                    .WithData("PaymentFlow", PaymentFlowType.Declarative.ToString());
            }

            // --- 6. Map request to aggregator format (includes validation) ---
            _logger.LogInformation(L["Log:Payment:DeclareValidatingForm"], request.BillCode);

            GenerateTokenRequestDto generateTokenRequest = FatouratiRequestMapper
                .MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
                    request,
                    formResponse,
                    systemKeys,
                    billerResponse);

            // --- 7. Call aggregator API to generate token ---
            _logger.LogInformation(L["Log:Payment:DeclareGeneratingToken"], request.BillCode);

            GenerateTokenResponseDto paymentToken = await _aggregatorMerchantApiClient
                .GeneratePaymentTokenAsync(
                    request.BillerCode,
                    request.BillCode,
                    generateTokenRequest);

            if (paymentToken == null || string.IsNullOrWhiteSpace(paymentToken.TokenRef))
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_TOKEN_GENERATION_FAILED,
                    message: L["Exception:Payment:TokenGenerationFailed"]);
            }

            _logger.LogInformation(L["Log:Payment:DeclareTokenGenerated"],
                request.BillCode, paymentToken.TokenRef);

            // --- 8. Create and save local Payment entity ---
            var paymentId = Guid.NewGuid();
            var paymentStatus = PaymentStatus.MethodSelected;
            var terminalGuid = Guid.Parse(terminalEntity.Id);

            var payment = new Payment(
                id: paymentId,
                reference: PaymentHelpers.GenerateReference(paymentId),
                terminalId: terminalGuid,
                terminalRef: request.TerminalCode,
                totalAmount: generateTokenRequest.TotalAmount, // Use validated amount
                paymentStatus: paymentStatus,
                currency: generateTokenRequest.Currency.ToString(),
                transactionRef: paymentToken.TokenRef,
                paymentMethod: request.PaymentMode,
                paymentMode: PaymentModeCodes.DECLARATIVE,
                operatorCode: operatorEntity.ActorCode, // S1.3 — derived, never the body's
                store: request.BillCode,
                pdvCode: request.PdvCode,
                cashierId: request.TerminalCode,
                qrCode: paymentToken.QrCode,
                serialNumber: terminalEntity.SerialNumber,
                orderId: paymentToken.OrderId,
                creancierId: PaymentConsts.DefaultDeclarativeBillerCode,
                creanceId: PaymentConsts.DefaultDeclarativeBillCode,
                merchantCode: request.BillerCode,
                paymentChannel: PaymentConsts.DefaultPaymentChannel,
                isTotal: true
            );
            await _paymentRepository.InsertAsync(payment, autoSave: true);

            // E8/S8.4 — same attribution as the extractive flow, on the declarative one.
            LogMerchantAttribution(
                flow: PaymentModeCodes.DECLARATIVE,
                operation: "DeclarePayment",
                merchantTerminalId: payment.TerminalId,
                sessionTerminalId: hostTerminalId ?? CurrentSessionTerminalId() ?? payment.TerminalId,
                paymentReference: payment.Reference);

            _logger.LogInformation(L["Log:Payment:DeclareEntityCreated"],
                payment.Id, payment.Reference);

            await ProcessDeclarativePaymentWithMethodAsync(payment);

            _logger.LogInformation(L["Log:Payment:DeclareSuccess"],
                payment.Id, payment.Reference);

            return ObjectMapper.Map<Payment, PaymentHistoryDto>(payment);
        }

        private async Task ProcessDeclarativePaymentWithMethodAsync(Payment payment)
        {
            
            // Skip Fatourati service call for method fatourati
            if (payment.PaymentMethod == PaymentMethodCodes.FATOURATI)
            {
                _paymentValidation.ValidateQrCode(payment.QrCode);

                payment.SetPushedWaitingFatourati();
                await _paymentRepository.UpdateAsync(payment, autoSave: true);
                return; 
            }

            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            var fatouratiDetails = await _fatouratiClient.GetPaymentDetailsAsync(
                request, await ResolveFatouratiSyncTimeoutAsync());
            if (fatouratiDetails == null)
            {
                payment.MarkAsFailed(L["Exception:Payment:NoFatouratiResponse"]);
                await _paymentRepository.UpdateAsync(payment, autoSave: true);
                throw new UserFriendlyException(L["Exception:Payment:NoFatouratiResponse"]);
            }

            if (fatouratiDetails.CodeRetour != PaymentConsts.FatouratiSuccessCode)
            {
                var errorMessage = string.Format(L["Exception:Payment:FatouratiError"], fatouratiDetails.CodeRetour, fatouratiDetails.Msg);
                WarnIfTheFailureRecordIsAtRisk(payment.Reference, fatouratiDetails.CodeRetour);
                payment.MarkAsFailed(errorMessage);
                await _paymentRepository.UpdateAsync(payment, autoSave: true);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_FATOURATI_ERROR,
                    message: errorMessage)
                    .WithData("CodeRetourFatourati", fatouratiDetails.CodeRetour)
                    .WithData("MsgFatourati", fatouratiDetails.Msg)
                    .WithData("RefTxFatourati", fatouratiDetails.RefTxFatourati);
            }

            payment.ExternalRef = fatouratiDetails.RefTxFatourati;
            payment.Articles = fatouratiDetails.ImpayesParams ?? new List<ImpayeParam>();
            MapGlobalParamsToExtraProperties(payment, fatouratiDetails.GlobalParams);

            // Set waiting status for card payment
            payment.SetPushedWaitingApp2App();
            await _paymentRepository.UpdateAsync(payment, autoSave: true);
        }



        /// <summary>
        /// Checks and synchronizes payment status with Fatourati
        /// </summary>
        [RemoteService(false)]
        public async Task<PaymentStatusSyncResultDto> CheckPaymentStatusAsync(string reference)
        {
            _logger.LogInformation(L["Log:Payment:StatusCheckAttempt"], reference);

            // 1. Find payment by reference
            var payment = await _paymentRepository.FindByReferenceAsync(reference);
            if (payment == null)
            {
                _logger.LogWarning(L["Log:Payment:StatusCheckNotFound"], reference);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_NOT_FOUND,
                    message: L["Exception:Payment:PaymentNotFound"])
                    .WithData("Reference", reference);
            }

            // F-17: scope check before the state transition and before anything upstream. See the note on
            // UpdatePaymentStatusAsync — the scope covers a multi-merchant box's hosted terminals.
            await EnsurePaymentInCallerScopeAsync(payment, reference);


            // 2. Check if payment can be synchronized
            if (!PaymentHelpers.CanSyncWithFatourati(payment.PaymentStatus))
            {
                _logger.LogWarning(L["Log:Payment:StatusCheckInvalidState"], reference, payment.PaymentStatus);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_CANNOT_SYNC_STATUS,
                    message: L["Exception:Payment:CannotSyncStatus"])
                    .WithData("Reference", reference)
                    .WithData("CurrentStatus", payment.PaymentStatus.ToString());
            }

            // 3. Validate required fields for Fatourati consultation
            if (string.IsNullOrWhiteSpace(payment.ExternalRef))
            {
                _logger.LogWarning(L["Log:Payment:StatusCheckMissingExternalRef"], reference);
                throw new BusinessException(message: L["Exception:Payment:MissingExternalRef"])
                    .WithData("Reference", reference);
            }

            if (string.IsNullOrWhiteSpace(payment.TransactionRef))
            {
                _logger.LogWarning(L["Log:Payment:StatusCheckMissingTransactionRef"], reference);
                throw new BusinessException(message: L["Exception:Payment:MissingTransactionRef"])
                    .WithData("Reference", reference);
            }

            // 4. Store previous status for comparison
            var previousStatus = payment.PaymentStatus.ToString();

            // 5. Call Fatourati Status API
            _logger.LogInformation(L["Log:Payment:StatusCheckCallingFatourati"], reference, payment.ExternalRef);

            var fatouratiStatus = await _fatouratiStatusClient.ConsultTransactionStatusAsync(
                payment.ExternalRef,
                payment.RefTxSysPmt
            );

            if (fatouratiStatus == null)
            {
                throw new BusinessException(message: L["Exception:Payment:NoFatouratiStatusResponse"])
                    .WithData("Reference", reference);
            }

            _logger.LogInformation(L["Log:Payment:StatusCheckFatouratiResponse"],
                reference, fatouratiStatus.Statut);

            // 6. Update payment with Fatourati status
            payment.UpdateFromFatouratiStatus(fatouratiStatus);
            await _paymentRepository.UpdateAsync(payment, autoSave: true);

            var currentStatus = payment.PaymentStatus.ToString();
            var statusChanged = previousStatus != currentStatus;

            _logger.LogInformation(L["Log:Payment:StatusCheckSuccess"],
                reference, previousStatus, currentStatus, statusChanged);

            // 7. Return sync result
            return new PaymentStatusSyncResultDto
            {
                Reference = payment.Reference,
                PreviousStatus = previousStatus,
                CurrentStatus = currentStatus,
                StatusChanged = statusChanged,
                FatouratiStatus = fatouratiStatus.Statut,
                DateStatut = fatouratiStatus.DateStatut,
                CodeReconciliation = fatouratiStatus.CodeReconciliation,
                RefReglement = fatouratiStatus.RefReglement,
                MontantTotalTTC = fatouratiStatus.MontantTotalTTC,
                RefTxFatourati = fatouratiStatus.RefTxFatourati,
                SyncTimestamp = DateTime.UtcNow
            };
        }
    }
}