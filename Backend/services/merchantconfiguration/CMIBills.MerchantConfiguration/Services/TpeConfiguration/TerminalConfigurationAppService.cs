using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.Helpers;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Users;

namespace CMIBills.MerchantConfiguration.TpeConfiguration
{
    /// <summary>
    /// Service d'application pour la gestion de la configuration TPE
    /// Implémente le pattern CRUD standard d'ABP
    /// </summary>

    [RemoteService(isEnabled: false)]
    public class TerminalConfigurationAppService : ApplicationService, ITerminalConfigurationAppService
    {

        private readonly ITerminalConfigurationRepository _terminalConfigurationRepository;
        private readonly IMenuLinesAppService _menuLinesAppService;
        private readonly IActorRepository _actorRepository;
        private readonly ICurrentUser _currentUser;
        private readonly CachedTerminalConfigurationService _cachedTerminalService;
        private readonly IActorMenuLineVisibilityResolver _menuVisibilityResolver;
        private readonly ITerminalActorHierarchyRepository _terminalActorHierarchyRepository;

        public TerminalConfigurationAppService(
            ITerminalConfigurationRepository terminalConfigurationRepository,
            IMenuLinesAppService menuLinesAppService,
            IActorRepository actorRepository,
            ICurrentUser currentUser,
            CachedTerminalConfigurationService cachedTerminalService,
            IActorMenuLineVisibilityResolver menuVisibilityResolver,
            ITerminalActorHierarchyRepository terminalActorHierarchyRepository)
        {
            _terminalConfigurationRepository = terminalConfigurationRepository;
            _menuLinesAppService = menuLinesAppService;
            _actorRepository = actorRepository;
            _currentUser = currentUser;
            _cachedTerminalService = cachedTerminalService;
            _menuVisibilityResolver = menuVisibilityResolver;
            _terminalActorHierarchyRepository = terminalActorHierarchyRepository;
        }

        public async Task<TpeConfigurationDto> GetTpeConfigurationAsync(Guid terminalId)
        {
            // 🔹 Always use cache first - distributed cache from Redis
            var terminalView = await _cachedTerminalService
                .GetByTerminalIdAsync(terminalId)
                .ConfigureAwait(false);

            if (terminalView == null)
                throw TerminalNotFound();

            return await MapToTpeConfigurationAsync(terminalView).ConfigureAwait(false);
        }

        /// <summary>
        /// D16. The ONE refusal for "no such terminal", shared by both configuration routes so they
        /// cannot become distinguishable probes for whether a terminal exists.
        ///
        /// <para>
        /// Carries <see cref="MerchantConfigurationDomainErrorCodes.TerminalNotFound"/>, which
        /// <c>CMIBillsMerchantConfigurationModule</c> maps to HTTP 404. Previously this was a bare
        /// <see cref="UserFriendlyException"/>, and ABP's default status finder turns any
        /// <c>IBusinessException</c> into 403 — so a terminal asking for its own configuration before
        /// its view row existed was told it was FORBIDDEN, which sent field engineers hunting a
        /// permission problem that was not there.
        /// </para>
        ///
        /// <para>
        /// The message no longer echoes the requested id. Reflecting caller input back is a habit worth
        /// breaking even where it is currently harmless, and it was never load-bearing: nothing keys on
        /// the sentence, and the caller supplied the id.
        /// </para>
        /// </summary>
        private static UserFriendlyException TerminalNotFound()
        {
            return new UserFriendlyException(
                message: "Terminal not found.",
                code: MerchantConfigurationDomainErrorCodes.TerminalNotFound);
        }

        /// <summary>
        /// MULTI-MERCHANT (S5.1 / ADR-009). Compose one box's configuration from the SAME unchanged
        /// view, read once per row.
        ///
        /// <para>
        /// <b>Composition, not a new query.</b> The box's row and every merchant's row go through
        /// <see cref="CachedTerminalConfigurationService"/> exactly as the legacy route does, under the
        /// same <c>TerminalConfigurationView:{id}</c> keys. Nothing here knows how the nearest-wins
        /// resolution works; it asks the same question N+1 times and staples the answers together.
        /// </para>
        ///
        /// <para>
        /// <b>The composed payload is deliberately NOT cached.</b> Caching it would create a second
        /// entry that says the same thing as N+1 others and can disagree with them — and it would need
        /// its own invalidation on every merchant change. Instead the per-row entries carry the cache
        /// and invalidation fans UP (S5.2, <see cref="TerminalConfigCacheInvalidator"/>), so a change
        /// to one merchant costs one eviction and the box re-reads N-1 warm rows.
        /// </para>
        ///
        /// <para>
        /// The rows are fetched sequentially. A DbContext is not thread-safe and the reads are cache
        /// hits in the normal case; parallelising N+1 warm reads to save microseconds would trade a
        /// real correctness hazard for nothing.
        /// </para>
        /// </summary>
        public async Task<HostConfigurationDto> GetHostConfigurationAsync(Guid hostId)
        {
            var hostView = await _cachedTerminalService
                .GetByTerminalIdAsync(hostId)
                .ConfigureAwait(false);

            if (hostView == null)
            {
                // Same refusal object as the legacy route: an unknown id is an unknown id, and the two
                // routes must not become distinguishable probes for whether a terminal exists.
                throw TerminalNotFound();
            }

            if (hostView.MerchantActorId != null)
            {
                // The row resolves a merchant, so it is a Standalone or Hosted terminal, not a box — a
                // Host has a null PdvId (ADR-004) and therefore never resolves one. Composing anyway
                // would answer "this terminal has no merchants", which is true of the box shape and
                // wrong about this row: it HAS a merchant, it is just not hosting anyone. Say so.
                //
                // The test is one-directional on purpose. A merchant chain broken for unrelated reasons
                // also yields a null MerchantActorId, so a null does not prove the row is a box — but a
                // NON-null proves it is not, which is all this guard claims.
                throw new UserFriendlyException(
                    $"Terminal {hostId} is not a multi-merchant host; read its configuration from " +
                    "{terminalId}/tpe-configuration.");
            }

            var hostedIds = await _terminalActorHierarchyRepository
                .GetHostedTerminalIdsAsync(hostId)
                .ConfigureAwait(false);

            var hosted = new List<TpeConfigurationDto>(hostedIds.Count);

            foreach (var hostedId in hostedIds)
            {
                var hostedView = await _cachedTerminalService
                    .GetByTerminalIdAsync(hostedId)
                    .ConfigureAwait(false);

                if (hostedView == null)
                {
                    // The id came from the Terminals table and the view reads that same table, so this
                    // is only reachable if the row disappeared between the two reads. Drop the merchant
                    // rather than failing the whole box: the other merchants on it can still trade.
                    Logger.LogWarning(
                        "Hosted terminal {HostedTerminalId} of host {HostId} has no configuration view row; omitted from the composed configuration.",
                        hostedId, hostId);
                    continue;
                }

                hosted.Add(await MapToTpeConfigurationAsync(hostedView).ConfigureAwait(false));
            }

            if (string.IsNullOrEmpty(hostView.NtfyTopic))
            {
                // ADR-002: the box owns the one topic. Without it nothing on this box can be pushed to.
                // Logged, not thrown — a config read is how an operator diagnoses the box, and failing
                // it would take away the diagnostic along with the box.
                Logger.LogWarning(
                    "Host {HostId} has no ntfy topic; no merchant on this box can receive a push until it is provisioned.",
                    hostId);
            }

            return new HostConfigurationDto
            {
                Host = new HostDeviceDto
                {
                    TerminalId = hostView.TerminalExternalId,
                    SerialNumber = hostView.TerminalSerialNumber,
                    Ntfy = new HostNtfyDto
                    {
                        ServerUrl = hostView.NtfyServerUrl,
                        Topic = hostView.NtfyTopic
                    }
                },
                Hosted = hosted
            };
        }

        /// <inheritdoc/>
        public async Task InvalidateConfigCacheAsync(Guid terminalId)
        {
            await _cachedTerminalService.InvalidateCacheAsync(terminalId).ConfigureAwait(false);
            Logger.LogInformation("Manual terminal-config cache invalidation for terminal {TerminalId}", terminalId);
        }

        private async Task<TpeConfigurationDto> MapToTpeConfigurationAsync(TerminalConfigurationView view)
        {
            // D15. All three blobs go through the same fail-soft reader. Before, each was a bare
            // Deserialize with an IsNullOrEmpty guard, and they failed in three different ways:
            // payment_methods_data deserialising to null took the request down with an
            // ArgumentNullException out of Enumerable.Select, payment_modes_data quietly shipped
            // `enabled_modes: null` to the TPE, and whitespace or malformed JSON in any of them threw
            // JsonException uncaught -> 500. One bad blob on one terminal must not cost that terminal
            // its configuration; it degrades to the empty default and says so in the log.
            var paymentMethods =
                ReadBlob<List<TerminalPaymentMethodRow>>(view.PaymentMethodsData, "payment_methods_data", view)
                ?? new List<TerminalPaymentMethodRow>();

            var paymentModes =
                ReadBlob<List<PaymentModeDto>>(view.PaymentModesData, "payment_modes_data", view)
                ?? new List<PaymentModeDto>();

            var creditorTheme =
                ReadBlob<CreditorThemeDto>(view.CreditorThemeData, "creditor_theme_data", view);

            if (creditorTheme?.Id == null)
            {
                // D14. The theme LEFT JOIN missed (or the blob was unusable): the operator has no
                // CreditorThemes row. Served with the default theme rather than refused — a terminal
                // must be able to boot and take payments unbranded — but said out loud, because
                // unbranded is a provisioning gap someone has to close.
                Logger.LogWarning(
                    "Terminal {TerminalId}: operator {MerchantActorId} has no creditor theme; the configuration is served with the default theme.",
                    view.TerminalInternalId, view.MerchantActorId);
            }

            // Parallelize async calls if possible (MenuConfiguration fetch)
            var menuTask = GetMenuConfigurationAsync(view);

            // Await only once at the end — better performance than multiple awaits
            await Task.WhenAll(menuTask).ConfigureAwait(false);

            return new TpeConfigurationDto
            {
                Status = "success",
                Message = "Configuration TPE récupérée avec succès",
                Data = new TpeConfigurationDataDto
                {
                    TpeInfo = new TpeInfoDto
                    {
                        TerminalId = view.TerminalExternalId,
                        SerialNumber = view.TerminalSerialNumber,
                        MacAddress = view.TerminalMacAddress,
                        Model = view.TerminalModel,
                        FirmwareVersion = view.TerminalFirmwareVersion,
                        LastConfigUpdate = view.TerminalLastConfigUpdate,
                        Status = view.TerminalStatus?.ToLower(),
                        ExtractiveModeActive = view.TerminalExtractiveModeActive,
                        DeclarativeModeActive = view.TerminalDeclarativeModeActive,
                        MerchantAffiliation = new MerchantAffiliationDto
                        {
                            MerchantId = view.MerchantId,
                            MerchantName = view.MerchantName,
                            PdvId = view.PdvId,
                            PdvName = view.PdvName,

                            // Null when this PDV does not accept SoftPOS. Passed through exactly as
                            // configured - never defaulted to the operator's merchant code, because
                            // the presence of this value is the only thing that says the PDV is
                            // SoftPOS-capable and a fallback would make every PDV look capable.
                            SoftPosMerchantCode = view.SoftPosMerchantCode
                        }
                    },
                    PushConfiguration = new PushConfigurationDto
                    {
                        PushModeActive = view.TerminalPushModeActive,
                        NtfyConfig = new NtfyConfigDto
                        {
                            ServerUrl = view.NtfyServerUrl,
                            Topic = view.NtfyTopic
                        }
                    },
                    MenuConfiguration = await menuTask.ConfigureAwait(false),
                    PaymentMethods = new PaymentMethodsConfigDto
                    {
                        EnabledMethods = paymentMethods.Select(pm => new PaymentMethodDto
                        {
                            MethodId = pm.MethodId,
                            MethodName = pm.MethodName,
                            MethodType = pm.MethodType,
                            IsActive = pm.IsActive,
                            Priority = pm.Priority,
                            Configuration = pm.Configuration,
                            SupportedPaymentFlowsRaw = pm.SupportedPaymentFlowsRaw,
                            SupportedPayments = ConfigurationHelpers.ConvertFlowTypeToStringList(pm.SupportedPaymentFlowsRaw),
                            Limits = ResolveLimits(pm, view),
                            Commission = ResolveCommission(pm)
                        }).ToList(),
                        DefaultMethod = paymentMethods.FirstOrDefault()?.MethodId,
                        MethodSelectionRules = new MethodSelectionRulesDto
                        {
                            AutoSelectSingleMethod = true,
                            ShowMethodsIfMultiple = true,
                            AllowMethodSwitching = true
                        }
                    },
                    PaymentModes = new PaymentModesConfigDto
                    {
                        EnabledModes = paymentModes
                    },
                    SecurityConfig = GetDefaultSecurityConfig(),
                    PrintingConfig = MapPrintingConfig(view),
                    CreditorConfig = MapCreditorConfig(creditorTheme),
                    NetworkConfig = GetDefaultNetworkConfig(),
                    Compliance = GetDefaultCompliance(),
                    Maintenance = GetDefaultMaintenance()
                },
                Metadata = new MetadataDto
                {
                    ResponseTimestamp = DateTime.UtcNow,
                    ApiVersion = "1.1.0",
                    RequestId = $"REQ_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString()[..8]}"
                }
            };
        }
        // =====================================================================================
        // D13 / D15 — reading vw_terminal_configuration2's three JSON blobs.
        // =====================================================================================

        /// <summary>
        /// Last-resort limits, used only when a row carries NO usable limit information at all.
        ///
        /// <para>
        /// <b>These are close to unreachable for a real view row, and that is worth stating plainly.</b>
        /// <c>PaymentMethods."MinAmount"/"MaxAmount"</c> are both NOT NULL
        /// (<c>PaymentDbContext</c>), so <c>jsonb_build_object</c> always emits numbers for
        /// <c>min_amount</c> and <c>max_amount</c> and the catalogue link in the chain always answers.
        /// An earlier version of this comment claimed these constants let "a row that says nothing keep
        /// behaving the way it always has" — that case cannot occur, and the claim hid the real effect
        /// of D13: before it, EVERY terminal in the fleet enforced 0.5 / 50000 because the nested
        /// binding failed; after it, every terminal enforces its configured catalogue values instead.
        /// That is the fix working, but it IS a fleet-wide change in enforced limits and must be
        /// audited against production data before release, not assumed to be a no-op.
        /// </para>
        ///
        /// <para>
        /// What still reaches these constants: a hand-written or older-producer blob that omits the
        /// keys entirely, and <see cref="EnsureUsableRange"/> when even the catalogue pair is
        /// contradictory.
        /// </para>
        /// </summary>
        private const decimal FallbackMinAmount = 0.5m;
        private const decimal FallbackMaxAmount = 50000m;

        /// <summary>
        /// D15. Deserialise one of the view's JSON blobs, degrading to <c>null</c> — never throwing —
        /// when the blob is absent, blank, malformed, or the literal <c>null</c>. Every failure is
        /// logged with the terminal and the blob name so a single bad row is diagnosable without
        /// costing that terminal its configuration.
        ///
        /// <para>
        /// Note the whitespace case: the old <c>IsNullOrEmpty</c> guard let <c>" "</c> through to
        /// System.Text.Json, which threw. <see cref="string.IsNullOrWhiteSpace"/> catches it.
        /// </para>
        /// </summary>
        private T? ReadBlob<T>(string? json, string blobName, TerminalConfigurationView view)
            where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            T? value;
            try
            {
                value = System.Text.Json.JsonSerializer.Deserialize<T>(json);
            }
            catch (System.Text.Json.JsonException ex)
            {
                Logger.LogWarning(
                    ex,
                    "Terminal {TerminalId}: {BlobName} from vw_terminal_configuration2 is not valid JSON; the configuration is served with this section empty.",
                    view.TerminalInternalId, blobName);
                return null;
            }

            if (value == null)
            {
                Logger.LogWarning(
                    "Terminal {TerminalId}: {BlobName} from vw_terminal_configuration2 deserialised to null; the configuration is served with this section empty.",
                    view.TerminalInternalId, blobName);
            }

            return value;
        }

        /// <summary>
        /// D13. Resolve one payment method's effective limits from what the view ACTUALLY emits.
        ///
        /// <para>
        /// <b>Source of truth, strongest first.</b>
        /// <list type="number">
        /// <item><c>limits_override</c> — <c>ActorPaymentMethods."LimitsOverride"</c>, the per-actor
        /// override. It WINS over the catalogue where the two disagree, because that is the precedence
        /// the view itself already encodes for the sibling column: <c>transaction_fee</c> is
        /// <c>COALESCE(apm."FeesOverride", pm."TransactionFee")</c>. Limits are not coalesced in SQL for
        /// a mechanical reason, not a semantic one — <c>LimitsOverride</c> is one free-form text column
        /// and cannot be merged field-by-field into two numeric ones in the view. Applying a different
        /// precedence here would mean an operator's fee override took effect while its limit override
        /// silently did not.</item>
        /// <item>the nested <c>limits</c> object — never emitted by this view; honoured for blobs
        /// written by hand or by an older producer.</item>
        /// <item><c>min_amount</c> / <c>max_amount</c> — <c>PaymentMethods."MinAmount"/"MaxAmount"</c>,
        /// the catalogue default for the method.</item>
        /// <item><see cref="FallbackMinAmount"/> / <see cref="FallbackMaxAmount"/> — only when the row
        /// carries none of the above.</item>
        /// </list>
        /// The override is applied PER FIELD: <c>{"max_amount": 200}</c> raises the ceiling and leaves
        /// the catalogue floor standing.
        /// </para>
        /// </summary>
        private LimitsDto ResolveLimits(TerminalPaymentMethodRow method, TerminalConfigurationView view)
        {
            var over = ParseLimitsOverride(method, view);

            var resolved = new LimitsDto
            {
                MinAmount = over?.MinAmount
                            ?? method.Limits?.MinAmount
                            ?? method.CatalogueMinAmount
                            ?? FallbackMinAmount,
                MaxAmount = over?.MaxAmount
                            ?? method.Limits?.MaxAmount
                            ?? method.CatalogueMaxAmount
                            ?? FallbackMaxAmount,
                DailyLimit = over?.DailyLimit ?? method.Limits?.DailyLimit,
                MonthlyLimit = over?.MonthlyLimit ?? method.Limits?.MonthlyLimit
            };

            return EnsureUsableRange(resolved, method, view);
        }

        /// <summary>
        /// D13. The floor and the ceiling are resolved INDEPENDENTLY — each walks its own
        /// override → nested → catalogue → constant chain — so nothing in that resolution guarantees
        /// the two agree with each other. This is the check that they do.
        ///
        /// <para>
        /// <b>Why it is needed only now.</b> Before D13 both values were the same two constants for
        /// every terminal in the fleet, so a contradictory pair was unreachable. Per-field override
        /// precedence makes it reachable from ordinary back-office configuration:
        /// <c>{"max_amount": 5}</c> over a catalogue floor of 100 resolves to
        /// <c>MinAmount 100 / MaxAmount 5</c>, and a terminal handed that pair is being told, with a
        /// 200 and no warning, to accept nothing at all. A wrong limit is worse than a default, and a
        /// limit that cannot be satisfied is the worst of the three.
        /// </para>
        ///
        /// <para>
        /// Fail-soft, matching the posture <see cref="ParseLimitsOverride"/> already takes for an
        /// unusable override: drop back to the catalogue pair, and to the constants if the catalogue
        /// is itself contradictory. Never throw — one bad configuration row must not cost that
        /// terminal its whole configuration.
        /// </para>
        ///
        /// <para>
        /// <b>The test is <c>MaxAmount &lt; MinAmount</c> and nothing more.</b> Two neighbouring cases
        /// are deliberately LEFT ALONE because they are configurations, not contradictions:
        /// <c>MinAmount == MaxAmount</c> is a method that transacts one fixed amount, and an
        /// all-zero <c>0 / 0</c> pair is an operator who has explicitly configured zero (the view
        /// emits <c>0</c> and <c>null</c> distinguishably, and treating a configured zero as "unset"
        /// is the separate bug <c>D13_ZeroIsARealLimit_NotAMissingOne</c> pins shut). A zero ceiling
        /// under a NON-zero floor is still caught here, because that pair genuinely contradicts
        /// itself.
        /// </para>
        ///
        /// <para>
        /// Note what this deliberately does NOT do: it does not "repair" a catalogue whose own
        /// <c>MaxAmount</c> is zero. Silently substituting a working number there would hide exactly
        /// the data problem the release audit needs to find. See the FallbackMinAmount remarks.
        /// </para>
        /// </summary>
        private LimitsDto EnsureUsableRange(
            LimitsDto limits,
            TerminalPaymentMethodRow method,
            TerminalConfigurationView view)
        {
            if (limits.MaxAmount >= limits.MinAmount)
            {
                return limits;
            }

            var catalogueMin = method.CatalogueMinAmount ?? FallbackMinAmount;
            var catalogueMax = method.CatalogueMaxAmount ?? FallbackMaxAmount;
            var catalogueIsUsable = catalogueMax >= catalogueMin;

            Logger.LogWarning(
                "Terminal {TerminalId}, payment method {MethodCode}: the resolved amount limits are not " +
                "a usable range (min {ResolvedMin}, max {ResolvedMax}), so the terminal would have been " +
                "told to accept nothing. Falling back to the {FallbackSource} pair " +
                "(min {FallbackMin}, max {FallbackMax}). Check ActorPaymentMethods.\"LimitsOverride\" " +
                "and PaymentMethods.\"MinAmount\"/\"MaxAmount\" for this method.",
                view.TerminalInternalId,
                method.MethodId,
                limits.MinAmount,
                limits.MaxAmount,
                catalogueIsUsable ? "catalogue" : "last-resort constant",
                catalogueIsUsable ? catalogueMin : FallbackMinAmount,
                catalogueIsUsable ? catalogueMax : FallbackMaxAmount);

            return new LimitsDto
            {
                MinAmount = catalogueIsUsable ? catalogueMin : FallbackMinAmount,
                MaxAmount = catalogueIsUsable ? catalogueMax : FallbackMaxAmount,
                DailyLimit = limits.DailyLimit,
                MonthlyLimit = limits.MonthlyLimit
            };
        }

        /// <summary>
        /// D13. <c>transaction_fee</c> is the view's ALREADY-RESOLVED effective fee
        /// (<c>COALESCE(apm."FeesOverride", pm."TransactionFee")</c>), so it is carried straight across.
        ///
        /// <para>
        /// It lands on <see cref="CommissionDto.FixedFee"/> and not on <c>Percentage</c> because it is a
        /// per-transaction amount: <c>PaymentMethods."TransactionFee"</c> and
        /// <c>ActorPaymentMethods."FeesOverride"</c> are both plain <c>decimal</c> money columns, and no
        /// table in this system stores a commission RATE. <c>Percentage</c> therefore stays 0 — not as a
        /// fallback for a value that failed to bind, but because there is nothing to bind it to.
        /// </para>
        /// </summary>
        private static CommissionDto ResolveCommission(TerminalPaymentMethodRow method)
        {
            return new CommissionDto
            {
                Percentage = method.Commission?.Percentage ?? 0m,
                FixedFee = method.EffectiveTransactionFee
                           ?? method.Commission?.FixedFee
                           ?? 0m
            };
        }

        /// <summary>
        /// D13. Read <c>ActorPaymentMethods."LimitsOverride"</c>, the one value the view hands over
        /// unresolved. The column is free-form <c>text</c>, so <c>jsonb_build_object</c> wraps it as a
        /// JSON STRING containing JSON; an embedded object is also accepted in case a deployment ever
        /// types the column as jsonb.
        ///
        /// <para>
        /// Anything that is not a parseable object — blank, not JSON, a scalar, a wrong-shaped field —
        /// is logged and ignored, and the catalogue limits stand. An operator typing a malformed
        /// override must not be able to 500 a terminal's configuration, and must not silently widen or
        /// narrow a limit either: an override that cannot be read is an override that does not apply.
        /// Field names are matched case- and underscore-insensitively against the only limits shape this
        /// system defines, <see cref="LimitsDto"/>.
        /// </para>
        /// </summary>
        private LimitsOverrideValues? ParseLimitsOverride(
            TerminalPaymentMethodRow method,
            TerminalConfigurationView view)
        {
            if (method.LimitsOverride is not System.Text.Json.JsonElement raw)
            {
                return null;
            }

            System.Text.Json.JsonDocument? parsed = null;
            System.Text.Json.JsonElement element;

            try
            {
                switch (raw.ValueKind)
                {
                    case System.Text.Json.JsonValueKind.Null:
                    case System.Text.Json.JsonValueKind.Undefined:
                        return null;

                    case System.Text.Json.JsonValueKind.Object:
                        element = raw;
                        break;

                    case System.Text.Json.JsonValueKind.String:
                        var text = raw.GetString();
                        if (string.IsNullOrWhiteSpace(text))
                        {
                            return null;
                        }

                        try
                        {
                            parsed = System.Text.Json.JsonDocument.Parse(text);
                        }
                        catch (System.Text.Json.JsonException ex)
                        {
                            Logger.LogWarning(
                                ex,
                                "Terminal {TerminalId}, payment method {MethodId}: LimitsOverride is not valid JSON; the catalogue limits are served instead.",
                                view.TerminalInternalId, method.MethodId);
                            return null;
                        }

                        element = parsed.RootElement;
                        break;

                    default:
                        Logger.LogWarning(
                            "Terminal {TerminalId}, payment method {MethodId}: LimitsOverride is a {ValueKind}, not a limits object; the catalogue limits are served instead.",
                            view.TerminalInternalId, method.MethodId, raw.ValueKind);
                        return null;
                }

                if (element.ValueKind != System.Text.Json.JsonValueKind.Object)
                {
                    Logger.LogWarning(
                        "Terminal {TerminalId}, payment method {MethodId}: LimitsOverride parsed to a {ValueKind}, not a limits object; the catalogue limits are served instead.",
                        view.TerminalInternalId, method.MethodId, element.ValueKind);
                    return null;
                }

                var values = new LimitsOverrideValues();
                var any = false;

                foreach (var property in element.EnumerateObject())
                {
                    var name = Normalize(property.Name);

                    switch (name)
                    {
                        case "minamount":
                            any |= TryReadDecimal(property.Value, v => values.MinAmount = v);
                            break;
                        case "maxamount":
                            any |= TryReadDecimal(property.Value, v => values.MaxAmount = v);
                            break;
                        case "dailylimit":
                            any |= TryReadDecimal(property.Value, v => values.DailyLimit = v);
                            break;
                        case "monthlylimit":
                            any |= TryReadDecimal(property.Value, v => values.MonthlyLimit = v);
                            break;
                    }
                }

                if (!any)
                {
                    Logger.LogWarning(
                        "Terminal {TerminalId}, payment method {MethodId}: LimitsOverride carries no readable min_amount/max_amount/daily_limit/monthly_limit; the catalogue limits are served instead.",
                        view.TerminalInternalId, method.MethodId);
                    return null;
                }

                return values;
            }
            finally
            {
                parsed?.Dispose();
            }
        }

        private static bool TryReadDecimal(System.Text.Json.JsonElement value, Action<decimal> assign)
        {
            if (value.ValueKind == System.Text.Json.JsonValueKind.Number && value.TryGetDecimal(out var number))
            {
                assign(number);
                return true;
            }

            // An override written through a form often arrives as a quoted number.
            if (value.ValueKind == System.Text.Json.JsonValueKind.String
                && decimal.TryParse(
                    value.GetString(),
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var text))
            {
                assign(text);
                return true;
            }

            return false;
        }

        private static string Normalize(string name)
        {
            return name.Replace("_", string.Empty).ToLowerInvariant();
        }

        /// <summary>The subset of <see cref="LimitsDto"/> a per-actor override actually supplied.</summary>
        private sealed class LimitsOverrideValues
        {
            public decimal? MinAmount { get; set; }
            public decimal? MaxAmount { get; set; }
            public decimal? DailyLimit { get; set; }
            public decimal? MonthlyLimit { get; set; }
        }

        /// <summary>
        /// Produce the effective (actor-conditioned, mode-gated, group-collapsed) menu for a terminal.
        /// Shared by the TPE and SoftPOS paths.
        ///
        /// Filter order (see <see cref="TpeMenuComposer"/>):
        ///   1. IsActive, 2. junk drop, 3. per-actor visibility (resolver), 4. mode-AND vs the view's
        ///   TerminalExtractiveModeActive / TerminalDeclarativeModeActive / TerminalPushModeActive flags
        ///   (reused, NOT recomputed), 5. group/child collapse.
        /// The mode-AND is applied inside TpeMenuComposer.Compose (Services/MenuResolution/TpeMenuComposer.cs).
        /// </summary>
        private async Task<List<MenuItemDto>> GetMenuConfigurationAsync(TerminalConfigurationView view)
        {
            var menuLines = await _menuLinesAppService.GetForCurrentUserAsync().ConfigureAwait(false);

            if (menuLines == null || menuLines.Count == 0)
                return new List<MenuItemDto>();

            // 3. Per-actor visibility: resolve the terminal's Terminal → PDV → Operator actor chain and
            //    walk ActorMenuLine per-line nearest-wins.
            var hierarchy = await _terminalActorHierarchyRepository
                .GetHierarchyAsync(view.TerminalInternalId)
                .ConfigureAwait(false);

            var menuLineIds = menuLines.Select(m => m.Id);
            var visibility = await _menuVisibilityResolver
                .ResolveVisibilityAsync(
                    hierarchy.TerminalActorId,
                    hierarchy.PdvActorId,
                    hierarchy.OperatorActorId,
                    menuLineIds)
                .ConfigureAwait(false);

            // 1,2,4,5 + emit: composed against the view's already-derived per-mode flags.
            return TpeMenuComposer.Compose(
                menuLines,
                visibility,
                extractiveActive: view.TerminalExtractiveModeActive,
                declarativeActive: view.TerminalDeclarativeModeActive,
                pushActive: view.TerminalPushModeActive);
        }


        private SecurityConfigDto GetDefaultSecurityConfig()
        {
            return new SecurityConfigDto
            {
                Authentication = new AuthenticationDto
                {
                    Method = "cryptographic_challenge",
                    KeyRotationEnabled = true,
                    LastKeyRotation = DateTime.UtcNow.AddDays(-10),
                    NextKeyRotation = DateTime.UtcNow.AddDays(80)
                },
                Encryption = new EncryptionDto
                {
                    Algorithm = "AES-256",
                    KeyLength = 256,
                    TlsVersion = "1.3"
                },
                SessionManagement = new SessionManagementDto
                {
                    SessionTimeout = 3600,
                    MaxConcurrentSessions = 1,
                    AutoLogout = true
                }
            };
        }

        private PrintingConfigDto MapPrintingConfig(TerminalConfigurationView view)
        {
            return new PrintingConfigDto
            {
                TicketTemplate = "default",
                LogoEnabled = true,
                MerchantInfoDisplay = true,
                QrCodeOnTicket = true,
                DuplicateSupport = true,
                PrintMode = view.PrintMode,
                PrintReceiptTypes = view.PrintReceiptTypes
            };
        }

        /// <summary>
        /// D14. A terminal whose operator has no <c>CreditorThemes</c> row must still boot.
        ///
        /// <para>
        /// The view's <c>jsonb_build_object</c> always builds an OBJECT, so an unmatched LEFT JOIN
        /// arrives as <c>{"id": null, …, "is_active": null}</c>, not as SQL NULL — which is why the old
        /// <c>if (creditorTheme == null) return new CreditorConfigDto();</c> guard could never fire for
        /// real data, and why deserialising it threw (see <see cref="CreditorThemeDto"/>). It now
        /// deserialises cleanly into an empty theme and falls through to the same per-field defaults a
        /// partially-populated theme gets.
        /// </para>
        ///
        /// <para>
        /// The <c>null</c> case (no blob at all — reachable only from a synthetic or legacy cache entry)
        /// is folded into the SAME default theme rather than returning a bare
        /// <see cref="CreditorConfigDto"/>. Every "no usable theme" input therefore produces ONE shape,
        /// with <c>brand_colors</c> / <c>typography</c> / <c>ui_elements</c> / <c>display_preferences</c>
        /// present and empty rather than absent. A TPE reading <c>brand_colors.primary_color</c> gets a
        /// null colour and falls back to its built-in palette; before, one of these paths handed it a
        /// null object to dereference and the other 500'd before it could.
        /// </para>
        ///
        /// <para>
        /// Deliberately NOT invented: no substitute colours, fonts or sizes. The absence of a theme is
        /// reported as absence — the numeric defaults are the mapper's existing <c>?? 0</c> convention —
        /// so the terminal trades under its own default branding instead of under a palette this service
        /// made up.
        /// </para>
        /// </summary>
        private CreditorConfigDto MapCreditorConfig(CreditorThemeDto creditorTheme)
        {
            creditorTheme ??= new CreditorThemeDto();

            return new CreditorConfigDto
            {
                CreditorId = creditorTheme.CreditorId,
                CreditorName = creditorTheme.CreditorName,
                CreditorShortName = creditorTheme.CreditorShortName,
                LogoUrl = creditorTheme.LogoUrl,
                BrandColors = new BrandColorsDto
                {
                    PrimaryColor = creditorTheme.PrimaryColor,
                    SecondaryColor = creditorTheme.SecondaryColor,
                    AccentColor = creditorTheme.AccentColor,
                    BackgroundColor = creditorTheme.BackgroundColor,
                    SurfaceColor = creditorTheme.SurfaceColor,
                    TextColor = creditorTheme.TextColor,
                    TextSecondaryColor = creditorTheme.TextSecondaryColor,
                    BorderColor = creditorTheme.BorderColor,
                    SuccessColor = creditorTheme.SuccessColor,
                    WarningColor = creditorTheme.WarningColor,
                    ErrorColor = creditorTheme.ErrorColor,
                    InfoColor = creditorTheme.InfoColor
                },
                Typography = new TypographyDto
                {
                    FontFamilyPrimary = creditorTheme.FontFamilyPrimary,
                    FontFamilySecondary = creditorTheme.FontFamilySecondary,
                    FontSizeTitle = creditorTheme.FontSizeTitle ?? 0,
                    FontSizeSubtitle = creditorTheme.FontSizeSubtitle ?? 0,
                    FontSizeBody = creditorTheme.FontSizeBody ?? 0,
                    FontSizeCaption = creditorTheme.FontSizeCaption ?? 0,
                    FontWeightBold = creditorTheme.FontWeightBold ?? 0,
                    FontWeightMedium = creditorTheme.FontWeightMedium ?? 0,
                    FontWeightRegular = creditorTheme.FontWeightRegular ?? 0,
                    LineHeightTitle = creditorTheme.LineHeightTitle ?? 0,
                    LineHeightBody = creditorTheme.LineHeightBody ?? 0
                },
                UiElements = new UiElementsDto
                {
                    ButtonRadius = creditorTheme.ButtonRadius ?? 0,
                    CardRadius = creditorTheme.CardRadius ?? 0,
                    BorderWidth = creditorTheme.BorderWidth ?? 0,
                    ShadowElevation = creditorTheme.ShadowElevation ?? "",
                    AnimationDuration = creditorTheme.AnimationDuration ?? 0,
                    FocusRingColor = creditorTheme.FocusRingColor ?? ""
                },
                DisplayPreferences = new DisplayPreferencesDto
                {
                    ShowLogoOnScreen = creditorTheme.ShowLogoOnScreen ?? true,
                    ShowLogoOnTicket = creditorTheme.ShowLogoOnTicket ?? true,
                    LogoPosition = creditorTheme.LogoPosition ?? "",
                    LogoSize = creditorTheme.LogoSize ?? "",
                    ThemeMode = creditorTheme.ThemeMode ?? "",
                    CompactLayout = creditorTheme.CompactLayout ?? false,
                    ShowCreditorName = creditorTheme.ShowCreditorName ?? true,
                    ShowAmountHighlight = creditorTheme.ShowAmountHighlight ?? true,
                    EnableAnimations = creditorTheme.EnableAnimations ?? true,
                    PaymentButtonStyle = creditorTheme.PaymentButtonStyle ?? ""
                }
            };
        }

        private NetworkConfigDto GetDefaultNetworkConfig()
        {
            return new NetworkConfigDto
            {
                PrimaryEndpoint = "https://api.cmibills.ma/v1",
                BackupEndpoint = "https://api-backup.cmibills.ma/v1",
                HeartbeatInterval = 300,
                ConnectionTimeout = 30,
                RetryAttempts = 3
            };
        }

        private ComplianceDto GetDefaultCompliance()
        {
            return new ComplianceDto
            {
                PciDssCompliant = true,
                EmvCompliant = true,
                LocalRegulations = new List<string> { "Bank Al-Maghrib", "CMI" },
                LastComplianceCheck = DateTime.UtcNow.AddDays(-5)
            };
        }

        private MaintenanceDto GetDefaultMaintenance()
        {
            return new MaintenanceDto
            {
                AutoUpdateEnabled = true,
                UpdateChannel = "stable",
                LastUpdateCheck = DateTime.UtcNow.AddHours(-12),
                NextUpdateCheck = DateTime.UtcNow.AddHours(12),
                MaintenanceWindow = new MaintenanceWindowDto
                {
                    StartTime = "02:00",
                    EndTime = "04:00",
                    Timezone = "Africa/Casablanca"
                }
            };
        }

    }
}