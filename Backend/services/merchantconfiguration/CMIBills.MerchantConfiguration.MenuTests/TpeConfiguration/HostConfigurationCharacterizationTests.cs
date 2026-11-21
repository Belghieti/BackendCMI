// ---------------------------------------------------------------------------------------------------
// MULTI-MERCHANT — S5.1 (composed host configuration) and S5.3 (the legacy route is untouched).
//
// S5.1: GET /api/merchantconfiguration/terminals/{hostId}/configuration returns the device block plus
//       one entry per merchant on the box, each entry being today's TpeConfigurationDto unmodified,
//       produced by running the UNCHANGED view once per row and composing in C# (ADR-009).
//
// S5.3: GET /api/merchantconfiguration/{terminalId}/tpe-configuration is byte-identical — same route,
//       same DTO, same cache key. The Epic 0 golden master proves the payload; the tests here prove
//       the two routes are the same answer for the same terminal and share one cache entry.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration.Controllers;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class HostConfigurationCharacterizationTests
    {
        // =========================================================================================
        // S5.1 — the HTTP surface of the new route.
        // =========================================================================================

        [Fact]
        public void HostConfiguration_IsASingleGetOnTerminalsHostIdConfiguration_ReturningHostConfigurationDto()
        {
            var actions = typeof(TerminalConfigurationController)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpGetAttribute>()
                    .Any(a => a.Template == "terminals/{hostId}/configuration"))
                .ToList();

            actions.Count.ShouldBe(1);

            var action = actions[0];
            action.Name.ShouldBe(nameof(TerminalConfigurationController.GetHostConfiguration));
            action.ReturnType.ShouldBe(typeof(Task<HostConfigurationDto>));

            var parameters = action.GetParameters();
            parameters.Length.ShouldBe(1);
            parameters[0].Name.ShouldBe("hostId");
            parameters[0].ParameterType.ShouldBe(typeof(Guid));
        }

        [Fact]
        public void HostConfiguration_IsPosSessionAuthenticatedAndScopedSelfOnlyToTheRouteHost()
        {
            var action = typeof(TerminalConfigurationController)
                .GetMethod(nameof(TerminalConfigurationController.GetHostConfiguration))
                .ShouldNotBeNull();

            var posAuthorize = action.GetCustomAttribute<POSAuthorizeAttribute>().ShouldNotBeNull();
            posAuthorize.AuthenticationSchemes.ShouldBe("POSAuth");
            posAuthorize.ShouldBeAssignableTo<AuthorizeAttribute>();

            var requireActor = action.GetCustomAttribute<RequireActorAccessAttribute>().ShouldNotBeNull();

            // The route parameter is hostId, so the scope gate has to be told to read hostId — the
            // default is terminalId and would silently scope against nothing at all.
            requireActor.ActorIdArgument.ShouldBe("hostId");

            // SelfOnly: the box reads ITS composed configuration. WithinChain would let a terminal
            // session read a configuration keyed on its PDV or operator, which is not a thing.
            requireActor.TerminalRule.ShouldBe(TerminalCallerRule.SelfOnly);
            requireActor.EntityKind.ShouldBe(ActorEntityKind.None);
        }

        [Fact]
        public void HostConfiguration_IsANewRoute_TheLegacyOneIsUnchanged()
        {
            // S5.3. Same action, same template, same DTO, same single Guid parameter as Epic 0 recorded.
            var legacy = typeof(TerminalConfigurationController)
                .GetMethod(nameof(TerminalConfigurationController.GetConfiguration))
                .ShouldNotBeNull();

            legacy.GetCustomAttribute<HttpGetAttribute>()!.Template.ShouldBe("{terminalId}/tpe-configuration");
            legacy.ReturnType.ShouldBe(typeof(Task<TpeConfigurationDto>));
            legacy.GetParameters().Single().Name.ShouldBe("terminalId");

            var legacyScope = legacy.GetCustomAttribute<RequireActorAccessAttribute>().ShouldNotBeNull();
            legacyScope.ActorIdArgument.ShouldBe("terminalId");
            legacyScope.TerminalRule.ShouldBe(TerminalCallerRule.SelfOnly);

            // Two distinct actions on the same controller — the new one did not replace the old one.
            typeof(TerminalConfigurationController)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Count(m => m.GetCustomAttributes<HttpGetAttribute>().Any())
                .ShouldBe(2);
        }

        // =========================================================================================
        // S5.1 — the composed payload's shape.
        // =========================================================================================

        [Fact]
        public void HostConfigurationDto_IsExactlyAHostBlockAndAnArrayOfUnmodifiedTpeConfigurationDtos()
        {
            var properties = typeof(HostConfigurationDto).GetProperties();
            properties.Select(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
                .ShouldBe(new[] { "host", "hosted" }, ignoreOrder: true);

            // The array element is TpeConfigurationDto ITSELF, not a subclass and not a copy: the
            // deployed fleet already parses that type and S5.1 reuses it verbatim.
            typeof(HostConfigurationDto).GetProperty(nameof(HostConfigurationDto.Hosted))!
                .PropertyType.ShouldBe(typeof(List<TpeConfigurationDto>));

            typeof(HostDeviceDto).GetProperties()
                .Select(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
                .ShouldBe(new[] { "terminal_id", "serial_number", "ntfy" }, ignoreOrder: true);

            // Exactly the server and the topic — one box, one subscription (ADR-002).
            typeof(HostNtfyDto).GetProperties()
                .Select(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
                .ShouldBe(new[] { "server_url", "topic" }, ignoreOrder: true);
        }

        // =========================================================================================
        // S5.1 — the composition itself.
        // =========================================================================================

        [Fact]
        public async Task HostConfiguration_ReturnsTheDeviceBlockAndOneEntryPerMerchant()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            composed.Host.TerminalId.ShouldBe(HostFixtures.HostExternalId);
            composed.Host.SerialNumber.ShouldBe(HostFixtures.HostSerial);
            composed.Host.Ntfy.ServerUrl.ShouldBe(HostFixtures.HostNtfyServerUrl);

            composed.Hosted.Count.ShouldBe(3);
            composed.Hosted.Select(h => h.Data.TpeInfo.TerminalId)
                .ShouldBe(new[] { "TPE-A-001", "TPE-B-001", "TPE-C-001" }, ignoreOrder: true);
        }

        [Fact]
        public async Task HostConfiguration_TheDeviceBlockCarriesExactlyOneNtfyTopicAndItIsNotNull()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            // S5.1's named acceptance criterion. The box owns the one subscription; without it nothing
            // on this box can be pushed to.
            composed.Host.Ntfy.ShouldNotBeNull();
            composed.Host.Ntfy.Topic.ShouldNotBeNull();
            composed.Host.Ntfy.Topic.ShouldNotBeNullOrWhiteSpace();
            composed.Host.Ntfy.Topic.ShouldBe(HostFixtures.HostId.ToString());

            // ...and it is the ONLY one. No merchant entry carries a competing topic, because S3.5
            // registers none for a hosted row.
            composed.Hosted.Select(h => h.Data.PushConfiguration.NtfyConfig.Topic)
                .ShouldAllBe(topic => topic == null);
        }

        [Fact]
        public async Task HostConfiguration_EachEntryCarriesItsOwnMerchantModesMethodsAndModeToggles()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            var a = composed.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-A-001");
            var b = composed.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-B-001");
            var c = composed.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-C-001");

            // The merchant — the value the whole epic exists to keep straight.
            a.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-A");
            b.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-B");
            c.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-C");

            a.Data.TpeInfo.MerchantAffiliation.PdvId.ShouldBe("PDV-A");
            b.Data.TpeInfo.MerchantAffiliation.PdvId.ShouldBe("PDV-B");
            c.Data.TpeInfo.MerchantAffiliation.PdvId.ShouldBe("PDV-C");

            // Modes, per merchant, through the unchanged nearest-wins resolution in the view.
            a.Data.PaymentModes.EnabledModes.Select(m => m.ModeCode).ShouldBe(new[] { "EXTRACTIVE", "TPE_PUSH" });
            b.Data.PaymentModes.EnabledModes.Select(m => m.ModeCode).ShouldBe(new[] { "DECLARATIVE" });

            // Methods, per merchant.
            a.Data.PaymentMethods.EnabledMethods.Select(m => m.MethodId).ShouldBe(new[] { "CASH" });
            b.Data.PaymentMethods.EnabledMethods.Select(m => m.MethodId).ShouldBe(new[] { "CARD" });

            // Mode toggles, per merchant.
            a.Data.TpeInfo.ExtractiveModeActive.ShouldBeTrue();
            a.Data.TpeInfo.DeclarativeModeActive.ShouldBeFalse();
            a.Data.PushConfiguration.PushModeActive.ShouldBeTrue();

            b.Data.TpeInfo.ExtractiveModeActive.ShouldBeFalse();
            b.Data.TpeInfo.DeclarativeModeActive.ShouldBeTrue();
            b.Data.PushConfiguration.PushModeActive.ShouldBeFalse();
        }

        [Fact]
        public async Task HostConfiguration_RunsTheExistingViewOncePerRow_AndCachesEachRowUnderItsOwnKey()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            // ADR-009: the same by-id read as the legacy route, once for the box and once per merchant.
            harness.Repository.ReadCount(HostFixtures.HostId).ShouldBe(1);
            harness.Repository.ReadCount(HostFixtures.MerchantAId).ShouldBe(1);
            harness.Repository.ReadCount(HostFixtures.MerchantBId).ShouldBe(1);
            harness.Repository.ReadCount(HostFixtures.MerchantCId).ShouldBe(1);
            harness.Repository.TotalReads.ShouldBe(4);

            // Four cache entries, each under the EXISTING per-terminal key. No composed entry exists —
            // if one appeared here it would be a fifth key nobody invalidates.
            harness.Cache.SetCalls.Select(s => s.Key).ShouldBe(new[]
            {
                HostFixtures.CacheKey(HostFixtures.HostId),
                HostFixtures.CacheKey(HostFixtures.MerchantAId),
                HostFixtures.CacheKey(HostFixtures.MerchantBId),
                HostFixtures.CacheKey(HostFixtures.MerchantCId)
            }, ignoreOrder: true);

            // The box is read first: its absence is the one thing that makes the whole call pointless.
            harness.Cache.SetCalls[0].Key.ShouldBe(HostFixtures.CacheKey(HostFixtures.HostId));

            harness.Cache.SetCalls.ShouldAllBe(s =>
                s.Options!.AbsoluteExpirationRelativeToNow == TimeSpan.FromMinutes(30));
        }

        [Fact]
        public async Task HostConfiguration_SecondReadIsServedEntirelyFromTheSamePerRowCache()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            var totalAfterCold = harness.Repository.TotalReads;

            var warm = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            harness.Repository.TotalReads.ShouldBe(totalAfterCold);
            warm.Hosted.Count.ShouldBe(3);
            warm.Host.Ntfy.Topic.ShouldBe(HostFixtures.HostId.ToString());
        }

        [Fact]
        public async Task HostConfiguration_ABoxWithNoMerchantsYetReturnsAnEmptyArray_NotNull()
        {
            var harness = new MultiMerchantHarness();
            harness.Repository.Add(HostFixtures.HostView());
            harness.Hierarchy.Register(HostFixtures.HostId);

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            composed.Hosted.ShouldNotBeNull();
            composed.Hosted.ShouldBeEmpty();
            composed.Host.TerminalId.ShouldBe(HostFixtures.HostExternalId);
            composed.Host.Ntfy.Topic.ShouldBe(HostFixtures.HostId.ToString());
        }

        [Fact]
        public async Task HostConfiguration_AnUnknownHostFailsWithTheSameSentenceAsTheLegacyRoute()
        {
            var harness = MultiMerchantHarness.WithFullBox();
            var unknown = Guid.Parse("5c1f9999-9999-9999-9999-999999999999");

            var composedFailure = await Should.ThrowAsync<UserFriendlyException>(
                () => harness.Service.GetHostConfigurationAsync(unknown));

            var legacyFailure = await Should.ThrowAsync<UserFriendlyException>(
                () => harness.Service.GetTpeConfigurationAsync(unknown));

            // The two routes must not become distinguishable probes for whether a terminal exists.
            composedFailure.Message.ShouldBe(legacyFailure.Message);
            composedFailure.Code.ShouldBe(legacyFailure.Code);

            // RE-BASELINED by D16: was "Terminal with ID {unknown} not found" (a coded-less refusal
            // reported as HTTP 403, echoing the caller's id). Now one coded 404 with no id in it.
            composedFailure.Message.ShouldBe("Terminal not found.");
            composedFailure.Message.ShouldNotContain(unknown.ToString());
            composedFailure.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.TerminalNotFound);
        }

        [Fact]
        public async Task HostConfiguration_PointedAtAMerchantTerminal_SaysSoInsteadOfAnsweringZeroMerchants()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            // A standalone terminal HAS a merchant; it just is not hosting anyone. Composing anyway
            // would hand it "hosted": [] — a well-formed answer that means the opposite of the truth.
            var failure = await Should.ThrowAsync<UserFriendlyException>(
                () => harness.Service.GetHostConfigurationAsync(HostFixtures.StandaloneId));

            failure.Message.ShouldContain("is not a multi-merchant host");
            failure.Message.ShouldContain("tpe-configuration");

            // Same for one of the merchants ON the box: it resolves a merchant, so it is not a box.
            await Should.ThrowAsync<UserFriendlyException>(
                () => harness.Service.GetHostConfigurationAsync(HostFixtures.MerchantAId));
        }

        [Fact]
        public async Task HostConfiguration_TheGuardIsOneDirectional_ABrokenMerchantChainStillLooksLikeABox()
        {
            // CONCERN, recorded rather than fixed. The guard tests MerchantActorId because that costs
            // nothing — the view row is already in hand. A non-null value proves the target is not a
            // box; a null value proves nothing, because a Standalone terminal whose operator link is
            // broken also has none. Such a terminal is composed as an empty box instead of being
            // refused. Distinguishing the two would mean a second query for PdvId + ParentTerminalId on
            // every composed read, to improve the diagnosis of a row that is already broken.
            var harness = new MultiMerchantHarness();

            var brokenChain = HostFixtures.MerchantA();
            brokenChain.MerchantId = null;
            brokenChain.MerchantName = null;
            brokenChain.MerchantActorId = null;   // the operator link is broken; the PDV code survives
            harness.Repository.Add(brokenChain);
            harness.Hierarchy.Register(HostFixtures.MerchantAId);

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.MerchantAId);

            composed.Hosted.ShouldBeEmpty();
            composed.Host.TerminalId.ShouldBe("TPE-A-001");
        }

        [Fact]
        public async Task HostConfiguration_AMerchantWhoseViewRowVanishedIsOmitted_TheRestOfTheBoxStillTrades()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            // The row disappeared between the membership read and the view read.
            harness.Repository.Remove(HostFixtures.MerchantBId);

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            composed.Hosted.Select(h => h.Data.TpeInfo.TerminalId)
                .ShouldBe(new[] { "TPE-A-001", "TPE-C-001" }, ignoreOrder: true);
            composed.Host.Ntfy.Topic.ShouldBe(HostFixtures.HostId.ToString());
        }

        [Fact]
        public async Task HostConfiguration_OnlyListsTheMerchantsOfTHISBox()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            // A second box with its own merchant.
            var otherHostId = Guid.Parse("5c1f0000-0000-0000-0000-000000000002");
            var otherMerchantId = Guid.Parse("5c1f000d-000d-000d-000d-00000000000d");

            var otherHost = HostFixtures.HostView();
            otherHost.TerminalInternalId = otherHostId;
            otherHost.TerminalExternalId = "DEV-BOX-9002";
            otherHost.TerminalSerialNumber = "BOX-9002";
            otherHost.NtfyTopic = otherHostId.ToString();

            harness.Repository.Add(otherHost);
            harness.Repository.Add(HostFixtures.HostedView(
                otherMerchantId, "TPE-D-001", "OP-D", "Operateur D",
                Guid.Parse("5c1fddd0-0000-0000-0000-0000000000d1"), "PDV-D", "Agence D",
                HostFixtures.CashOnlyMethodsJson, HostFixtures.DeclarativeOnlyModesJson,
                extractive: false, declarative: true, push: false));

            harness.Hierarchy.Register(otherHostId).Register(otherMerchantId, otherHostId);

            var box1 = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            var box2 = await harness.Service.GetHostConfigurationAsync(otherHostId);

            box1.Hosted.Select(h => h.Data.TpeInfo.MerchantAffiliation.MerchantId)
                .ShouldBe(new[] { "OP-A", "OP-B", "OP-C" }, ignoreOrder: true);
            box2.Hosted.Select(h => h.Data.TpeInfo.MerchantAffiliation.MerchantId)
                .ShouldBe(new[] { "OP-D" });
        }

        [Fact]
        public async Task HostConfiguration_TheHostedArrayOrderIsStableAcrossReads()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var first = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            var second = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            second.Hosted.Select(h => h.Data.TpeInfo.TerminalId)
                .ShouldBe(first.Hosted.Select(h => h.Data.TpeInfo.TerminalId));
        }

        // =========================================================================================
        // S5.3 — the composed entry and the legacy payload are the same answer.
        // =========================================================================================

        [Fact]
        public async Task ComposedEntryAndLegacyPayload_AreByteIdenticalForTheSameMerchant()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            var entry = composed.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-A-001");

            var legacy = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantAId);

            // Only the metadata block differs, and only because it is a per-response timestamp and a
            // per-response request id. Everything the device acts on must be the same bytes.
            Normalise(entry).ShouldBe(Normalise(legacy));
        }

        [Fact]
        public async Task ComposedRead_UsesTheSameCacheEntryAsTheLegacyRead_NotASecondOne()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            // Legacy read first: warms exactly one key, the merchant's own.
            await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantAId);
            harness.Repository.ReadCount(HostFixtures.MerchantAId).ShouldBe(1);
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.MerchantAId)).ShouldBeTrue();

            // The composed read reuses it — no second DB read for that merchant, no second key.
            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            harness.Repository.ReadCount(HostFixtures.MerchantAId).ShouldBe(1);
            harness.Cache.Keys.ShouldBe(new[]
            {
                HostFixtures.CacheKey(HostFixtures.HostId),
                HostFixtures.CacheKey(HostFixtures.MerchantAId),
                HostFixtures.CacheKey(HostFixtures.MerchantBId),
                HostFixtures.CacheKey(HostFixtures.MerchantCId)
            }.OrderBy(k => k).ToList());
        }

        [Fact]
        public async Task LegacyRoute_ForAStandaloneTerminal_IsUnaffectedByAnyOfThis()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var standalone = await harness.Service.GetTpeConfigurationAsync(HostFixtures.StandaloneId);

            standalone.Status.ShouldBe("success");
            standalone.Data.TpeInfo.TerminalId.ShouldBe("TPE-STD-001");
            standalone.Data.TpeInfo.SerialNumber.ShouldBe("SN-STD-001");
            standalone.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-A");
            standalone.Data.PushConfiguration.NtfyConfig.Topic.ShouldBe(HostFixtures.StandaloneId.ToString());

            // One read, one key, exactly as before multi-merchant.
            harness.Repository.TotalReads.ShouldBe(1);
            harness.Cache.Keys.ShouldBe(new[] { HostFixtures.CacheKey(HostFixtures.StandaloneId) });
        }

        /// <summary>
        /// Serialises a payload with every clock-derived field blanked, so an equality assertion is
        /// about the configuration and not about when it was asked for.
        ///
        /// <para>
        /// There are seven of them, and they are a PRE-EXISTING property of this payload, not something
        /// this epic introduced: <c>metadata.response_timestamp</c> and <c>metadata.request_id</c> are
        /// per-response by design, and the five under <c>security_config</c>, <c>compliance</c> and
        /// <c>maintenance</c> are hard-coded <c>DateTime.UtcNow ± n</c> constants in
        /// <c>GetDefaultSecurityConfig</c> / <c>GetDefaultCompliance</c> / <c>GetDefaultMaintenance</c>.
        /// Two consecutive reads of the SAME terminal on the legacy route already differ in all seven.
        /// Blanking them is what makes "byte-identical" a statement about the contract; leaving them in
        /// would make it a statement about the clock and the test would fail on the legacy route alone.
        /// </para>
        /// </summary>
        private static string Normalise(TpeConfigurationDto dto)
        {
            var node = JsonNode.Parse(JsonSerializer.Serialize(dto))!;

            Blank(node["metadata"], "response_timestamp", "request_id");
            Blank(node["data"]?["security_config"]?["authentication"], "last_key_rotation", "next_key_rotation");
            Blank(node["data"]?["compliance"], "last_compliance_check");
            Blank(node["data"]?["maintenance"], "last_update_check", "next_update_check");

            return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        private static void Blank(JsonNode? parent, params string[] fields)
        {
            if (parent == null)
            {
                return;
            }

            foreach (var field in fields)
            {
                parent[field] = "<clock-derived>";
            }
        }
    }
}
