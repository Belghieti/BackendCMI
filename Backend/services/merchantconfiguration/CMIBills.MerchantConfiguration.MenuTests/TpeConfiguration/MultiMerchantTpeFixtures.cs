// ---------------------------------------------------------------------------------------------------
// MULTI-MERCHANT TEST SUPPORT — Epic 5 (S5.1 / S5.2 / S5.3).
//
// This file contains no [Fact]s. It is the fixture set and the harness for the composed host
// configuration, and it is deliberately SEPARATE from TpeCharacterizationFixtures.cs: that file is the
// Epic 0 golden-master harness and must keep describing the world as it was before this epic.
//
// The harness here is HAND-WRITTEN rather than NSubstitute-based, for one reason: S5.2 requires a
// 50-iteration CONCURRENT poisoning test, and a test that guards against cross-contamination is
// worthless if the guard itself can race. Every collaborator below is thread-safe by construction and
// records what it was asked to do, so the concurrent test asserts on real values instead of hoping a
// mocking framework's call log survives parallel access.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Data.Terminals;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Caching;
using Volo.Abp.Content;
using Volo.Abp.Users;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// One physical box (the Host) with three merchants on it, each belonging to a DIFFERENT operator.
    /// Three, not two, because two merchants make an A/B swap look like a pass whenever the code
    /// happens to return "the other one".
    /// </summary>
    internal static class HostFixtures
    {
        public static readonly Guid HostId = Guid.Parse("5c1f0000-0000-0000-0000-000000000001");

        public static readonly Guid MerchantAId = Guid.Parse("5c1f000a-000a-000a-000a-00000000000a");
        public static readonly Guid MerchantBId = Guid.Parse("5c1f000b-000b-000b-000b-00000000000b");
        public static readonly Guid MerchantCId = Guid.Parse("5c1f000c-000c-000c-000c-00000000000c");

        public static readonly Guid OperatorAActorId = Guid.Parse("5c1faaa0-0000-0000-0000-0000000000a1");
        public static readonly Guid OperatorBActorId = Guid.Parse("5c1fbbb0-0000-0000-0000-0000000000b1");
        public static readonly Guid OperatorCActorId = Guid.Parse("5c1fccc0-0000-0000-0000-0000000000c1");

        public static readonly Guid PdvAActorId = Guid.Parse("5c1faaa0-0000-0000-0000-0000000000a2");
        public static readonly Guid PdvBActorId = Guid.Parse("5c1fbbb0-0000-0000-0000-0000000000b2");
        public static readonly Guid PdvCActorId = Guid.Parse("5c1fccc0-0000-0000-0000-0000000000c2");

        /// <summary>A standalone terminal that exists alongside the box and must be unaffected by all of this.</summary>
        public static readonly Guid StandaloneId = Guid.Parse("5c1f5555-5555-5555-5555-555555555555");

        public const string HostSerial = "BOX-9001";
        public const string HostExternalId = "DEV-BOX-9001";
        public const string HostNtfyServerUrl = "https://ntfy.cmibills.ma";

        /// <summary>The cache key the production code builds — identical to the legacy route's (S5.3).</summary>
        public static string CacheKey(Guid terminalId) => $"{nameof(TerminalConfigurationView)}:{terminalId}";

        /// <summary>Two modes for merchant A: EXTRACTIVE + TPE_PUSH.</summary>
        public const string ExtractiveAndPushModesJson =
            """
            [{"mode_id":1,"mode_code":"EXTRACTIVE","mode_name":"Extractif","mode_description":null,"auth_requirement":null},
             {"mode_id":3,"mode_code":"TPE_PUSH","mode_name":"Push","mode_description":null,"auth_requirement":2}]
            """;

        /// <summary>One mode for merchant B: DECLARATIVE only.</summary>
        public const string DeclarativeOnlyModesJson =
            """
            [{"mode_id":2,"mode_code":"DECLARATIVE","mode_name":"Declaratif","mode_description":null,"auth_requirement":null}]
            """;

        public const string CashOnlyMethodsJson =
            """
            [{"method_id":"CASH","method_name":"Espèces","method_type":"Cash payment","is_active":true,"priority":1,"configuration":null,"min_amount":10.0,"max_amount":900.0,"transaction_fee":1.5,"supported_payment_flows":6,"limits_override":null}]
            """;

        public const string CardOnlyMethodsJson =
            """
            [{"method_id":"CARD","method_name":"Carte","method_type":"Card payment","is_active":true,"priority":1,"configuration":null,"min_amount":1.0,"max_amount":100.0,"transaction_fee":0.9,"supported_payment_flows":1,"limits_override":null}]
            """;

        /// <summary>
        /// The box as <c>vw_terminal_configuration2</c> emits it: a real serial, the one ntfy topic, and
        /// a NULL merchant on every column of the LEFT-joined merchant chain (ADR-004). It is a real row
        /// in the view, which is why the by-id read deliberately does not filter host rows out.
        /// </summary>
        public static TerminalConfigurationView HostView() => new TerminalConfigurationView
        {
            TerminalInternalId = HostId,
            TerminalExternalId = HostExternalId,
            TerminalSerialNumber = HostSerial,
            TerminalMacAddress = "AA:BB:CC:00:90:01",
            TerminalModel = "PAX A920",
            TerminalFirmwareVersion = "1.4.2",
            TerminalLastConfigUpdate = new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc),
            TerminalStatus = "ACTIF",
            TerminalPushModeActive = false,
            TerminalExtractiveModeActive = false,
            TerminalDeclarativeModeActive = false,
            MerchantId = null,
            MerchantName = null,
            MerchantActorId = null,
            PdvId = null,
            PdvName = null,
            NtfyServerUrl = HostNtfyServerUrl,
            NtfyTopic = HostId.ToString(),
            PaymentMethodsData = "[]",
            PaymentModesData = "[]",
            CreditorThemeData = null,
            PrintMode = default,
            PrintReceiptTypes = null
        };

        /// <summary>
        /// One merchant on the box. A hosted row carries an EMPTY serial (the SoftPOS pattern) and NO
        /// ntfy registration — the box owns the only topic (ADR-002 / S3.5).
        /// </summary>
        public static TerminalConfigurationView HostedView(
            Guid terminalId,
            string externalId,
            string operatorCode,
            string operatorName,
            Guid operatorActorId,
            string pdvCode,
            string pdvName,
            string methodsJson,
            string modesJson,
            bool extractive,
            bool declarative,
            bool push) => new TerminalConfigurationView
            {
                TerminalInternalId = terminalId,
                TerminalExternalId = externalId,
                TerminalSerialNumber = string.Empty,
                TerminalMacAddress = null,
                TerminalModel = "PAX A920",
                TerminalFirmwareVersion = "1.4.2",
                TerminalLastConfigUpdate = new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc),
                TerminalStatus = "ACTIF",
                TerminalPushModeActive = push,
                TerminalExtractiveModeActive = extractive,
                TerminalDeclarativeModeActive = declarative,
                MerchantId = operatorCode,
                MerchantName = operatorName,
                MerchantActorId = operatorActorId,
                PdvId = pdvCode,
                PdvName = pdvName,
                NtfyServerUrl = null,
                NtfyTopic = null,
                PaymentMethodsData = methodsJson,
                PaymentModesData = modesJson,
                CreditorThemeData = null,
                PrintMode = ReceiptPrintMode.DirectFromTpe,
                PrintReceiptTypes = "CLIENT"
            };

        public static TerminalConfigurationView MerchantA() => HostedView(
            MerchantAId, "TPE-A-001", "OP-A", "Operateur A", OperatorAActorId, "PDV-A", "Agence A",
            CashOnlyMethodsJson, ExtractiveAndPushModesJson, extractive: true, declarative: false, push: true);

        public static TerminalConfigurationView MerchantB() => HostedView(
            MerchantBId, "TPE-B-001", "OP-B", "Operateur B", OperatorBActorId, "PDV-B", "Agence B",
            CardOnlyMethodsJson, DeclarativeOnlyModesJson, extractive: false, declarative: true, push: false);

        public static TerminalConfigurationView MerchantC() => HostedView(
            MerchantCId, "TPE-C-001", "OP-C", "Operateur C", OperatorCActorId, "PDV-C", "Agence C",
            CashOnlyMethodsJson, DeclarativeOnlyModesJson, extractive: false, declarative: true, push: false);

        /// <summary>An ordinary standalone terminal: its own merchant, its own topic, no parent.</summary>
        public static TerminalConfigurationView Standalone() => new TerminalConfigurationView
        {
            TerminalInternalId = StandaloneId,
            TerminalExternalId = "TPE-STD-001",
            TerminalSerialNumber = "SN-STD-001",
            TerminalStatus = "ACTIF",
            TerminalExtractiveModeActive = true,
            TerminalPushModeActive = true,
            MerchantId = "OP-A",
            MerchantName = "Operateur A",
            MerchantActorId = OperatorAActorId,
            PdvId = "PDV-A",
            PdvName = "Agence A",
            NtfyServerUrl = HostNtfyServerUrl,
            NtfyTopic = StandaloneId.ToString(),
            PaymentMethodsData = CashOnlyMethodsJson,
            PaymentModesData = ExtractiveAndPushModesJson,
            CreditorThemeData = null,
            PrintMode = ReceiptPrintMode.DirectFromTpe,
            PrintReceiptTypes = "CLIENT"
        };
    }

    /// <summary>
    /// A thread-safe stand-in for the physical view: a dictionary of rows plus a per-terminal read
    /// counter, so "the view ran once per row" is a measured number rather than an assumption.
    /// </summary>
    internal sealed class FakeTerminalConfigurationRepository : ITerminalConfigurationRepository
    {
        private readonly ConcurrentDictionary<Guid, TerminalConfigurationView> _rows = new();
        private readonly ConcurrentDictionary<Guid, int> _reads = new();

        public FakeTerminalConfigurationRepository Add(TerminalConfigurationView row)
        {
            _rows[row.TerminalInternalId] = row;
            return this;
        }

        public void Replace(TerminalConfigurationView row) => _rows[row.TerminalInternalId] = row;

        public void Remove(Guid terminalId) => _rows.TryRemove(terminalId, out _);

        public int ReadCount(Guid terminalId) => _reads.TryGetValue(terminalId, out var n) ? n : 0;

        public int TotalReads => _reads.Values.Sum();

        public Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId)
        {
            _reads.AddOrUpdate(terminalId, 1, (_, n) => n + 1);
            _rows.TryGetValue(terminalId, out var row);
            return Task.FromResult(row!);
        }
    }

    /// <summary>
    /// A thread-safe stand-in for the read-only projection over "Terminals": who is on which box.
    /// </summary>
    internal sealed class FakeTerminalActorHierarchyRepository : ITerminalActorHierarchyRepository
    {
        private readonly ConcurrentDictionary<Guid, Guid?> _parentOf = new();
        private readonly ConcurrentDictionary<Guid, TerminalActorHierarchy> _hierarchies = new();

        public FakeTerminalActorHierarchyRepository Register(Guid terminalId, Guid? parentTerminalId = null)
        {
            _parentOf[terminalId] = parentTerminalId;
            return this;
        }

        public FakeTerminalActorHierarchyRepository WithHierarchy(Guid terminalId, TerminalActorHierarchy hierarchy)
        {
            _hierarchies[terminalId] = hierarchy;
            return this;
        }

        public void Detach(Guid terminalId) => _parentOf[terminalId] = null;

        public void Forget(Guid terminalId)
        {
            _parentOf.TryRemove(terminalId, out _);
            _hierarchies.TryRemove(terminalId, out _);
        }

        public Task<TerminalActorHierarchy> GetHierarchyAsync(Guid terminalInternalId, CancellationToken cancellationToken = default)
            => Task.FromResult(_hierarchies.TryGetValue(terminalInternalId, out var h)
                ? h
                : new TerminalActorHierarchy(null, null, null));

        public Task<List<Guid>> GetAllTerminalIdsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_parentOf.Keys.OrderBy(k => k).ToList());

        public Task<List<Guid>> GetTerminalIdsByActorAsync(Guid actorId, CancellationToken cancellationToken = default)
        {
            var matches = _hierarchies
                .Where(kv => kv.Value.TerminalActorId == actorId
                             || kv.Value.PdvActorId == actorId
                             || kv.Value.OperatorActorId == actorId)
                .Select(kv => kv.Key)
                .OrderBy(id => id)
                .ToList();

            return Task.FromResult(matches);
        }

        public Task<List<Guid>> GetHostedTerminalIdsAsync(Guid hostId, CancellationToken cancellationToken = default)
            => Task.FromResult(_parentOf
                .Where(kv => kv.Value == hostId)
                .Select(kv => kv.Key)
                .OrderBy(id => id)
                .ToList());

        public Task<List<Guid>> GetHostTerminalIdsForAsync(
            IReadOnlyCollection<Guid> terminalIds,
            CancellationToken cancellationToken = default)
        {
            if (terminalIds == null || terminalIds.Count == 0)
            {
                return Task.FromResult(new List<Guid>());
            }

            var hosts = terminalIds
                .Distinct()
                .Select(id => _parentOf.TryGetValue(id, out var parent) ? parent : null)
                .Where(parent => parent.HasValue)
                .Select(parent => parent!.Value)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            return Task.FromResult(hosts);
        }
    }

    /// <summary>
    /// A thread-safe <see cref="IDistributedCache{TCacheItem}"/> that behaves like Redis for the four
    /// operations this feature uses (get / set / remove, miss returns null) and records every key it
    /// was asked to write or evict. The remaining members throw: if a future change starts calling
    /// GetOrAdd or SetMany on this path, the test must be updated deliberately rather than silently
    /// exercising an unasserted code path.
    /// </summary>
    internal sealed class RecordingDistributedCache : IDistributedCache<TerminalConfigurationView>
    {
        private readonly ConcurrentDictionary<string, TerminalConfigurationView> _store = new();
        private readonly ConcurrentQueue<(string Key, DistributedCacheEntryOptions? Options)> _sets = new();
        private readonly ConcurrentQueue<string> _removes = new();

        public IReadOnlyCollection<string> Keys => _store.Keys.OrderBy(k => k).ToList();

        public IReadOnlyList<(string Key, DistributedCacheEntryOptions? Options)> SetCalls => _sets.ToList();

        public IReadOnlyList<string> RemovedKeys => _removes.ToList();

        public bool Contains(string key) => _store.ContainsKey(key);

        public void Seed(string key, TerminalConfigurationView value) => _store[key] = value;

        public TerminalConfigurationView? Get(string key, bool? hideErrors = null, bool considerUow = false)
            => _store.TryGetValue(key, out var v) ? v : null;

        public Task<TerminalConfigurationView?> GetAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
            => Task.FromResult(_store.TryGetValue(key, out var v) ? v : null);

        public void Set(string key, TerminalConfigurationView value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false)
        {
            _store[key] = value;
            _sets.Enqueue((key, options));
        }

        public Task SetAsync(string key, TerminalConfigurationView value, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        {
            Set(key, value, options, hideErrors, considerUow);
            return Task.CompletedTask;
        }

        public void Remove(string key, bool? hideErrors = null, bool considerUow = false)
        {
            _store.TryRemove(key, out _);
            _removes.Enqueue(key);
        }

        public Task RemoveAsync(string key, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default)
        {
            Remove(key, hideErrors, considerUow);
            return Task.CompletedTask;
        }

        // ----- deliberately unsupported -------------------------------------------------------------

        private static Exception NotUsed([System.Runtime.CompilerServices.CallerMemberName] string member = "")
            => new NotSupportedException(
                $"{member} is not part of the terminal-configuration cache path; if it now is, assert it.");

        public IDistributedCache<TerminalConfigurationView, string> InternalCache => this;

        public KeyValuePair<string, TerminalConfigurationView?>[] GetMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false) => throw NotUsed();

        public Task<KeyValuePair<string, TerminalConfigurationView?>[]> GetManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw NotUsed();

        public TerminalConfigurationView? GetOrAdd(string key, Func<TerminalConfigurationView?> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false) => throw NotUsed();

        public Task<TerminalConfigurationView?> GetOrAddAsync(string key, Func<Task<TerminalConfigurationView?>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw NotUsed();

        public KeyValuePair<string, TerminalConfigurationView?>[] GetOrAddMany(IEnumerable<string> keys, Func<IEnumerable<string>, List<KeyValuePair<string, TerminalConfigurationView>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false) => throw NotUsed();

        public Task<KeyValuePair<string, TerminalConfigurationView?>[]> GetOrAddManyAsync(IEnumerable<string> keys, Func<IEnumerable<string>, Task<List<KeyValuePair<string, TerminalConfigurationView>>>> factory, Func<DistributedCacheEntryOptions>? optionsFactory = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw NotUsed();

        public void SetMany(IEnumerable<KeyValuePair<string, TerminalConfigurationView>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false) => throw NotUsed();

        public Task SetManyAsync(IEnumerable<KeyValuePair<string, TerminalConfigurationView>> items, DistributedCacheEntryOptions? options = null, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw NotUsed();

        public void Refresh(string key, bool? hideErrors = null) => throw NotUsed();

        public Task RefreshAsync(string key, bool? hideErrors = null, CancellationToken token = default) => throw NotUsed();

        public void RefreshMany(IEnumerable<string> keys, bool? hideErrors = null) => throw NotUsed();

        public Task RefreshManyAsync(IEnumerable<string> keys, bool? hideErrors = null, CancellationToken token = default) => throw NotUsed();

        public void RemoveMany(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false) => throw NotUsed();

        public Task RemoveManyAsync(IEnumerable<string> keys, bool? hideErrors = null, bool considerUow = false, CancellationToken token = default) => throw NotUsed();
    }

    /// <summary>
    /// An empty menu catalog. <c>GetForCurrentUserAsync</c> returning an empty list short-circuits menu
    /// composition before any hierarchy or visibility lookup (characterized as B36), which keeps the
    /// composition tests about composition. Every other member throws — this fake exists for exactly
    /// one call.
    /// </summary>
    internal sealed class EmptyMenuLinesAppService : IMenuLinesAppService
    {
        public Task<List<MenuLineDto>> GetForCurrentUserAsync() => Task.FromResult(new List<MenuLineDto>());

        private static Exception NotUsed([System.Runtime.CompilerServices.CallerMemberName] string member = "")
            => new NotSupportedException($"{member} is not used by the terminal-configuration path.");

        public Task<PagedResultDto<MenuLineDto>> GetListAsync(GetMenuLinesInput input) => throw NotUsed();
        public Task<MenuLineDto> GetAsync(int id) => throw NotUsed();
        public Task DeleteAsync(int id) => throw NotUsed();
        public Task<MenuLineDto> CreateAsync(MenuLineCreateDto input) => throw NotUsed();
        public Task<MenuLineDto> UpdateAsync(int id, MenuLineUpdateDto input) => throw NotUsed();
        public Task<IRemoteStreamContent> GetListAsExcelFileAsync(MenuLineExcelDownloadDto input) => throw NotUsed();
        public Task DeleteByIdsAsync(List<int> menulineIds) => throw NotUsed();
        public Task DeleteAllAsync(GetMenuLinesInput input) => throw NotUsed();
        public Task<DownloadTokenResultDto> GetDownloadTokenAsync() => throw NotUsed();
    }

    /// <summary>
    /// The real <see cref="CachedTerminalConfigurationService"/>, the real
    /// <see cref="TerminalConfigurationAppService"/> and the real
    /// <see cref="TerminalConfigCacheInvalidator"/> wired over the thread-safe fakes above. Only the
    /// collaborators that are never called on this path (actor repository, current user, menu-visibility
    /// resolver) are NSubstitute stand-ins.
    /// </summary>
    internal sealed class MultiMerchantHarness
    {
        public FakeTerminalConfigurationRepository Repository { get; } = new();
        public FakeTerminalActorHierarchyRepository Hierarchy { get; } = new();
        public RecordingDistributedCache Cache { get; } = new();
        public IActorMenuLineVisibilityResolver VisibilityResolver { get; } = Substitute.For<IActorMenuLineVisibilityResolver>();

        public CachedTerminalConfigurationService CachedService { get; }
        public TerminalConfigurationAppService Service { get; }
        public TerminalConfigCacheInvalidator Invalidator { get; }

        public MultiMerchantHarness()
        {
            CachedService = new CachedTerminalConfigurationService(
                Repository,
                Cache,
                Substitute.For<ILogger<CachedTerminalConfigurationService>>())
            {
                LazyServiceProvider = TpeFixtures.LazyServices()
            };

            Service = new TerminalConfigurationAppService(
                Repository,
                new EmptyMenuLinesAppService(),
                Substitute.For<IActorRepository>(),
                Substitute.For<ICurrentUser>(),
                CachedService,
                VisibilityResolver,
                Hierarchy)
            {
                LazyServiceProvider = TpeFixtures.LazyServices()
            };

            Invalidator = new TerminalConfigCacheInvalidator(
                CachedService,
                Hierarchy,
                VisibilityResolver,
                Substitute.For<ILogger<TerminalConfigCacheInvalidator>>());
        }

        /// <summary>The canonical box: host + merchants A, B and C, plus an unrelated standalone terminal.</summary>
        public static MultiMerchantHarness WithFullBox()
        {
            var harness = new MultiMerchantHarness();

            harness.Repository
                .Add(HostFixtures.HostView())
                .Add(HostFixtures.MerchantA())
                .Add(HostFixtures.MerchantB())
                .Add(HostFixtures.MerchantC())
                .Add(HostFixtures.Standalone());

            harness.Hierarchy
                .Register(HostFixtures.HostId)
                .Register(HostFixtures.MerchantAId, HostFixtures.HostId)
                .Register(HostFixtures.MerchantBId, HostFixtures.HostId)
                .Register(HostFixtures.MerchantCId, HostFixtures.HostId)
                .Register(HostFixtures.StandaloneId)
                .WithHierarchy(HostFixtures.HostId, new TerminalActorHierarchy(HostFixtures.HostId, null, null))
                .WithHierarchy(HostFixtures.MerchantAId, new TerminalActorHierarchy(HostFixtures.MerchantAId, HostFixtures.PdvAActorId, HostFixtures.OperatorAActorId))
                .WithHierarchy(HostFixtures.MerchantBId, new TerminalActorHierarchy(HostFixtures.MerchantBId, HostFixtures.PdvBActorId, HostFixtures.OperatorBActorId))
                .WithHierarchy(HostFixtures.MerchantCId, new TerminalActorHierarchy(HostFixtures.MerchantCId, HostFixtures.PdvCActorId, HostFixtures.OperatorCActorId))
                .WithHierarchy(HostFixtures.StandaloneId, new TerminalActorHierarchy(HostFixtures.StandaloneId, HostFixtures.PdvAActorId, HostFixtures.OperatorAActorId));

            return harness;
        }
    }
}
