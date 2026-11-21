// ---------------------------------------------------------------------------------------------------
// CHARACTERIZATION TEST SUPPORT — S0.4 "TPE configuration golden master".
//
// Everything in the S0.4 files describes behaviour that ALREADY EXISTS on this branch. The tests are
// expected to be GREEN. A failure means exactly one of two things:
//   (a) a REAL REGRESSION was introduced, or
//   (b) a DELIBERATE behaviour change that must be reviewed and re-baselined here on purpose.
// Several assertions deliberately pin behaviour that is arguably WRONG (each is flagged "CONCERN").
// Do NOT change production code to make a red test green without that review.
//
// This file contains no [Fact]s — it is the shared fixture/harness for the S0.4 suite.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// Canonical, hand-built <see cref="TerminalConfigurationView"/> rows for the S0.4 characterization
    /// suite. The physical view (<c>vw_terminal_configuration2</c>) is PostgreSQL-only (jsonb,
    /// DISTINCT ON, ::uuid) and is excluded from migrations under SQLite, so the payload behaviour is
    /// driven by substituting <see cref="ITerminalConfigurationRepository"/> and feeding view rows that
    /// mirror the SQL's exact jsonb key names (see TerminalConfigurationViewGoldenMasterTests, which
    /// pins that SQL).
    /// </summary>
    internal static class TpeFixtures
    {
        // For a TERMINAL this system's invariant is Terminals.Id == Terminals.ActorId (see
        // ActorAccessResolver.ResolveAncestryChainAsync), so the internal id and the actor id are equal.
        public static readonly Guid TerminalId = Guid.Parse("5b1f1111-1111-1111-1111-111111111111");
        public static readonly Guid PdvActorId = Guid.Parse("5b1f2222-2222-2222-2222-222222222222");
        public static readonly Guid OperatorActorId = Guid.Parse("5b1f3333-3333-3333-3333-333333333333");
        public static readonly Guid CreditorThemeId = Guid.Parse("5b1f4444-4444-4444-4444-444444444444");

        public static readonly DateTime LastConfigUpdate =
            new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);

        /// <summary>The distributed-cache key the production code builds: "TerminalConfigurationView:{guid}".</summary>
        public static string CacheKey(Guid terminalId) => $"TerminalConfigurationView:{terminalId}";

        /// <summary>
        /// One enabled CASH method, written with the EXACT jsonb keys the view emits
        /// (method_id / method_name / method_type / is_active / priority / configuration /
        ///  min_amount / max_amount / transaction_fee / supported_payment_flows / limits_override).
        /// Note the view emits NO "limits" and NO "commission" key — that is the point of B22/B23.
        /// </summary>
        public const string PaymentMethodsJson =
            """
            [{"method_id":"CASH","method_name":"Espèces","method_type":"Cash payment","is_active":true,"priority":1,"configuration":{"a":1},"min_amount":10.0,"max_amount":900.0,"transaction_fee":1.5,"supported_payment_flows":6,"limits_override":null}]
            """;

        /// <summary>Two methods, jsonb_agg-ordered by Priority (the view's ORDER BY).</summary>
        public const string TwoPaymentMethodsJson =
            """
            [{"method_id":"CASH","method_name":"Espèces","method_type":"Cash payment","is_active":true,"priority":1,"configuration":null,"min_amount":10.0,"max_amount":900.0,"transaction_fee":1.5,"supported_payment_flows":6,"limits_override":null},
             {"method_id":"CARD","method_name":"Carte","method_type":"Card payment","is_active":true,"priority":2,"configuration":null,"min_amount":1.0,"max_amount":100.0,"transaction_fee":0.9,"supported_payment_flows":1,"limits_override":null}]
            """;

        /// <summary>
        /// Modes consistent with the golden view's mode flags (EXTRACTIVE on, TPE_PUSH on,
        /// DECLARATIVE off), in the view's alphabetical-by-code jsonb_agg order.
        /// </summary>
        public const string PaymentModesJson =
            """
            [{"mode_id":1,"mode_code":"EXTRACTIVE","mode_name":"Extractif","mode_description":"Paiement extractif","auth_requirement":null},
             {"mode_id":3,"mode_code":"TPE_PUSH","mode_name":"Push","mode_description":"Paiement push","auth_requirement":2}]
            """;

        /// <summary>A fully-populated creditor theme, carrying only the keys the view's jsonb_build_object emits.</summary>
        public const string CreditorThemeJson =
            """
            {"id":"5b1f4444-4444-4444-4444-444444444444",
             "creditor_id":"5b1f3333-3333-3333-3333-333333333333",
             "logo_url":"https://cdn.cmibills.ma/logo.png",
             "is_active":true,
             "primary_color":"#004B8D","secondary_color":"#00A0DF","accent_color":"#F5A623",
             "background_color":"#FFFFFF","surface_color":"#F7F7F7","text_color":"#111111",
             "text_secondary_color":"#666666","border_color":"#DDDDDD","success_color":"#2E7D32",
             "warning_color":"#ED6C02","error_color":"#D32F2F","info_color":"#0288D1",
             "font_family_primary":"Roboto","font_family_secondary":"Open Sans",
             "font_size_title":24,"font_size_subtitle":18,"font_size_body":14,"font_size_caption":12,
             "font_weight_bold":700,"font_weight_medium":500,"font_weight_regular":400,
             "line_height_title":1.25,"line_height_body":1.5,
             "button_radius":8,"card_radius":12,"border_width":1,"shadow_elevation":"medium",
             "animation_duration":250,"focus_ring_color":"#00A0DF",
             "show_logo_on_screen":true,"show_logo_on_ticket":false,
             "logo_position":"center","logo_size":"large","theme_mode":"light","compact_layout":true,
             "show_creditor_name":false,"show_amount_highlight":true,"enable_animations":false,
             "payment_button_style":"rounded"}
            """;

        /// <summary>A theme carrying ONLY the two non-nullable CLR members, so every "?? default" fires.</summary>
        public const string MinimalCreditorThemeJson =
            """
            {"id":"5b1f4444-4444-4444-4444-444444444444","is_active":true}
            """;

        /// <summary>
        /// What the view actually produces for a terminal whose operator has NO CreditorThemes row:
        /// jsonb_build_object always builds an OBJECT, never SQL NULL, so every value is JSON null.
        /// </summary>
        public const string AllNullCreditorThemeJson =
            """
            {"id":null,"creditor_id":null,"logo_url":null,"is_active":null,"primary_color":null}
            """;

        /// <summary>The canonical, fully-populated view row used by most payload assertions.</summary>
        public static TerminalConfigurationView GoldenView() => new TerminalConfigurationView
        {
            TerminalInternalId = TerminalId,
            TerminalExternalId = "TPE-0001",
            TerminalSerialNumber = "SN-123",
            TerminalMacAddress = "AA:BB:CC:DD:EE:FF",
            TerminalModel = "PAX A920",
            TerminalFirmwareVersion = "1.4.2",
            TerminalLastConfigUpdate = LastConfigUpdate,
            TerminalStatus = "ACTIF",
            TerminalPushModeActive = true,
            TerminalExtractiveModeActive = true,
            TerminalDeclarativeModeActive = false,
            MerchantId = "OP-001",
            MerchantName = "Operateur Un",
            MerchantActorId = OperatorActorId,
            PdvId = "PDV-01",
            PdvName = "Agence Centre",
            NtfyServerUrl = $"https://ntfy.cmibills.ma/{TerminalId}",
            NtfyTopic = TerminalId.ToString(),
            PaymentMethodsData = PaymentMethodsJson,
            PaymentModesData = PaymentModesJson,
            CreditorThemeData = CreditorThemeJson,
            PrintMode = ReceiptPrintMode.DirectFromTpe,
            PrintReceiptTypes = "CLIENT,MERCHANT"
        };

        /// <summary>
        /// What the view produces when the Terminals -> PointsOfServices -> Operators chain is broken:
        /// every LEFT JOIN misses, so the merchant/pdv/ntfy/print columns are NULL, the two jsonb
        /// aggregates fall back to their COALESCE '[]' default, and creditor_theme_data is an
        /// all-null OBJECT. PrintMode has no nullable CLR counterpart, so it lands on 0 = SystemCaisse.
        /// </summary>
        public static TerminalConfigurationView BrokenChainView() => new TerminalConfigurationView
        {
            TerminalInternalId = TerminalId,
            TerminalExternalId = "TPE-0001",
            TerminalSerialNumber = "SN-123",
            TerminalMacAddress = null,
            TerminalModel = null,
            TerminalFirmwareVersion = null,
            TerminalLastConfigUpdate = null,
            TerminalStatus = null,
            TerminalPushModeActive = false,
            TerminalExtractiveModeActive = false,
            TerminalDeclarativeModeActive = false,
            MerchantId = null,
            MerchantName = null,
            MerchantActorId = null,
            PdvId = null,
            PdvName = null,
            NtfyServerUrl = null,
            NtfyTopic = null,
            PaymentMethodsData = "[]",
            PaymentModesData = "[]",
            CreditorThemeData = AllNullCreditorThemeJson,
            PrintMode = default,
            PrintReceiptTypes = null
        };

        /// <param name="configure">
        /// Registers the services a harness's property-injected dependencies need. Property injection resolves
        /// through this provider, so anything a service under test reaches for via LazyServiceProvider must be
        /// here or the resolution throws — which is how a harness finds out it is missing a collaborator.
        /// </param>
        public static IAbpLazyServiceProvider LazyServices(Action<IServiceCollection>? configure = null)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddOptions();
            configure?.Invoke(services);
            return new AbpLazyServiceProvider(services.BuildServiceProvider());
        }
    }

    /// <summary>
    /// Wires a REAL <see cref="CachedTerminalConfigurationService"/> and a REAL
    /// <see cref="TerminalConfigurationAppService"/> over substituted infrastructure, with a
    /// dictionary-backed <see cref="IDistributedCache{TCacheItem}"/> so miss/hit/evict sequences behave
    /// the way Redis does while still being fully assertable through NSubstitute's received-calls.
    /// </summary>
    internal sealed class TpeHarness
    {
        public Dictionary<string, TerminalConfigurationView> Store { get; } = new();

        public ITerminalConfigurationRepository Repository { get; }
        public IDistributedCache<TerminalConfigurationView> Cache { get; }
        public IMenuLinesAppService MenuLines { get; }
        public IActorMenuLineVisibilityResolver VisibilityResolver { get; }
        public ITerminalActorHierarchyRepository Hierarchy { get; }
        public IActorRepository Actors { get; }
        public ICurrentUser CurrentUser { get; }

        public CachedTerminalConfigurationService CachedService { get; }
        public TerminalConfigurationAppService Service { get; }

        public TpeHarness()
        {
            Repository = Substitute.For<ITerminalConfigurationRepository>();
            Cache = Substitute.For<IDistributedCache<TerminalConfigurationView>>();
            MenuLines = Substitute.For<IMenuLinesAppService>();
            VisibilityResolver = Substitute.For<IActorMenuLineVisibilityResolver>();
            Hierarchy = Substitute.For<ITerminalActorHierarchyRepository>();
            Actors = Substitute.For<IActorRepository>();
            CurrentUser = Substitute.For<ICurrentUser>();

            // Dictionary-backed distributed cache (models Redis semantics for the miss/hit/evict tests).
            Cache.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Task.FromResult<TerminalConfigurationView?>(
                    Store.TryGetValue((string)call[0]!, out var cached) ? cached : null));

            Cache.When(c => c.SetAsync(
                    Arg.Any<string>(),
                    Arg.Any<TerminalConfigurationView>(),
                    Arg.Any<DistributedCacheEntryOptions>(),
                    Arg.Any<bool?>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>()))
                .Do(call => Store[(string)call[0]!] = (TerminalConfigurationView)call[1]!);

            Cache.When(c => c.RemoveAsync(
                    Arg.Any<string>(),
                    Arg.Any<bool?>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>()))
                .Do(call => Store.Remove((string)call[0]!));

            // Default: an empty menu catalog, so the payload tests are not coupled to menu composition
            // (B36 characterizes that this short-circuits before any hierarchy/visibility lookup).
            MenuLines.GetForCurrentUserAsync().Returns(_ => Task.FromResult(new List<MenuLineDto>()));

            CachedService = new CachedTerminalConfigurationService(
                Repository,
                Cache,
                Substitute.For<ILogger<CachedTerminalConfigurationService>>())
            {
                LazyServiceProvider = TpeFixtures.LazyServices()
            };

            Service = new TerminalConfigurationAppService(
                Repository,
                MenuLines,
                Actors,
                CurrentUser,
                CachedService,
                VisibilityResolver,
                Hierarchy)
            {
                LazyServiceProvider = TpeFixtures.LazyServices()
            };
        }

        /// <summary>Make the repository resolve <paramref name="view"/> for the golden terminal id.</summary>
        public TpeHarness WithRepositoryRow(TerminalConfigurationView? view, Guid? terminalId = null)
        {
            Repository.GetByTerminalIdAsync(terminalId ?? TpeFixtures.TerminalId).Returns(_ => Task.FromResult(view!));
            return this;
        }

        /// <summary>Pre-populate the distributed cache as if a previous request had already warmed it.</summary>
        public TpeHarness WithCachedRow(TerminalConfigurationView view, Guid? terminalId = null)
        {
            Store[TpeFixtures.CacheKey(terminalId ?? TpeFixtures.TerminalId)] = view;
            return this;
        }

        /// <summary>Number of times the underlying repository (i.e. the DB) was actually hit.</summary>
        public int RepositoryCallCount(Guid? terminalId = null)
        {
            var id = terminalId ?? TpeFixtures.TerminalId;
            var count = 0;
            foreach (var call in Repository.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name != nameof(ITerminalConfigurationRepository.GetByTerminalIdAsync))
                {
                    continue;
                }

                var args = call.GetArguments();
                if (args.Length > 0 && args[0] is Guid g && g == id)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Every (key, value, options) triple handed to the distributed cache's SetAsync.</summary>
        public List<(string Key, TerminalConfigurationView Value, DistributedCacheEntryOptions? Options)> SetCalls()
        {
            var result = new List<(string, TerminalConfigurationView, DistributedCacheEntryOptions?)>();
            foreach (var call in Cache.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name != "SetAsync")
                {
                    continue;
                }

                var args = call.GetArguments();
                result.Add((
                    (string)args[0]!,
                    (TerminalConfigurationView)args[1]!,
                    args[2] as DistributedCacheEntryOptions));
            }

            return result;
        }

        /// <summary>Every key handed to the distributed cache's RemoveAsync.</summary>
        public List<string> RemoveKeys()
        {
            var result = new List<string>();
            foreach (var call in Cache.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name == "RemoveAsync")
                {
                    result.Add((string)call.GetArguments()[0]!);
                }
            }

            return result;
        }
    }
}
