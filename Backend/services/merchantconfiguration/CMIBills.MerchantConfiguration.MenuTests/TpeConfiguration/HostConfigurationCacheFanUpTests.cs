// ---------------------------------------------------------------------------------------------------
// MULTI-MERCHANT — S5.2 (cache invalidation fans UP, and no merchant is ever served another's answer).
//
// ADR-009 names this the one genuinely new failure mode in the design: the box's configuration is
// assembled from the merchants' cached rows, so a change on a hosted row has to reach the box. Nothing
// caches the composed payload; each row keeps its existing TerminalConfigurationView:{id} entry and
// eviction fans up from a merchant to its host.
//
// The poisoning tests are the ones that matter. A cache keyed even slightly wrong — by PDV, by actor,
// by "the terminal currently being resolved" — passes every single-merchant test ever written and
// silently signs merchant A's transaction with merchant B's acquirer the first time two of them share
// a box. Every collaborator in MultiMerchantTpeFixtures is thread-safe by construction so the
// concurrent case measures the code under test and not the harness.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Entities.Views;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class HostConfigurationCacheFanUpTests
    {
        // =========================================================================================
        // S5.2 — a change on a hosted row evicts the host as well.
        // =========================================================================================

        [Fact]
        public async Task InvalidatingAMerchant_AlsoEvictsTheBoxItStandsOn()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            // Warm every entry the composed read touches.
            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.HostId)).ShouldBeTrue();
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.MerchantAId)).ShouldBeTrue();

            await harness.Invalidator.InvalidateTerminalAsync(HostFixtures.MerchantAId);

            // The merchant and its box are both gone...
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.MerchantAId)).ShouldBeFalse();
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.HostId)).ShouldBeFalse();

            // ...and its siblings are untouched. Fanning up must not turn into evicting the box's
            // whole contents, which would make every merchant change cost N cold reads.
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.MerchantBId)).ShouldBeTrue();
            harness.Cache.Contains(HostFixtures.CacheKey(HostFixtures.MerchantCId)).ShouldBeTrue();

            harness.Cache.RemovedKeys.ShouldBe(new[]
            {
                HostFixtures.CacheKey(HostFixtures.MerchantAId),
                HostFixtures.CacheKey(HostFixtures.HostId)
            });
        }

        [Fact]
        public async Task InvalidatingAStandaloneTerminal_EvictsExactlyOneKey_NoFanUp()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetTpeConfigurationAsync(HostFixtures.StandaloneId);

            await harness.Invalidator.InvalidateTerminalAsync(HostFixtures.StandaloneId);

            // The whole fleet today is standalone. Fan-up on it is one extra read and zero extra
            // evictions — this is the assertion that the epic costs the existing fleet nothing.
            harness.Cache.RemovedKeys.ShouldBe(new[] { HostFixtures.CacheKey(HostFixtures.StandaloneId) });
        }

        [Fact]
        public async Task InvalidatingTheBoxItself_DoesNotLoopBackIntoItself()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            await harness.Invalidator.InvalidateTerminalAsync(HostFixtures.HostId);

            // A host is never itself hosted, so there is nothing above it and nothing to walk twice.
            harness.Cache.RemovedKeys.ShouldBe(new[] { HostFixtures.CacheKey(HostFixtures.HostId) });
        }

        [Fact]
        public async Task InvalidatingByActor_FansOutToTheMerchantsAndThenUpToTheirBoxOnce()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            // A payment-config change on merchant A's PDV arrives as ActorConfigChanged. The fixture's
            // standalone terminal sits under that same PDV, so it is legitimately in the fan-out; the
            // BOX is the entry the fan-UP adds, and it is the point of this test.
            await harness.Invalidator.InvalidateByActorAsync(HostFixtures.PdvAActorId);

            harness.Cache.RemovedKeys.ShouldBe(new[]
            {
                HostFixtures.CacheKey(HostFixtures.MerchantAId),
                HostFixtures.CacheKey(HostFixtures.StandaloneId),
                HostFixtures.CacheKey(HostFixtures.HostId)
            });

            // The standalone terminal has no parent, so it contributed nothing to the fan-up: the box
            // was evicted once, on merchant A's behalf.
            harness.Cache.RemovedKeys.Count(k => k == HostFixtures.CacheKey(HostFixtures.HostId)).ShouldBe(1);

            await harness.VisibilityResolver.Received(1).InvalidateAsync(HostFixtures.PdvAActorId);
        }

        [Fact]
        public async Task InvalidatingAnOperatorThatOwnsTwoMerchantsOnOneBox_EvictsTheBoxOnce()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            // Re-home merchant B under operator A's chain: one operator, two merchants, one box.
            harness.Hierarchy.WithHierarchy(
                HostFixtures.MerchantBId,
                new Data.Terminals.TerminalActorHierarchy(
                    HostFixtures.MerchantBId, HostFixtures.PdvBActorId, HostFixtures.OperatorAActorId));

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            await harness.Invalidator.InvalidateByActorAsync(HostFixtures.OperatorAActorId);

            var removed = harness.Cache.RemovedKeys;

            removed.ShouldContain(HostFixtures.CacheKey(HostFixtures.MerchantAId));
            removed.ShouldContain(HostFixtures.CacheKey(HostFixtures.MerchantBId));

            // Once, not once per merchant: GetHostTerminalIdsForAsync returns distinct hosts.
            removed.Count(k => k == HostFixtures.CacheKey(HostFixtures.HostId)).ShouldBe(1);
        }

        [Fact]
        public async Task AfterInvalidatingAMerchant_TheBoxSeesThatMerchantsNewValues()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var before = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            before.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-A-001")
                .Data.TpeInfo.MerchantAffiliation.MerchantName.ShouldBe("Operateur A");

            // The merchant is renamed in the database.
            var renamed = HostFixtures.MerchantA();
            renamed.MerchantName = "Operateur A (renamed)";
            harness.Repository.Replace(renamed);

            // Without invalidation the box still serves the warm row — this is the staleness the
            // fan-up exists to end, asserted so the next line is not a tautology.
            var stale = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            stale.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-A-001")
                .Data.TpeInfo.MerchantAffiliation.MerchantName.ShouldBe("Operateur A");

            await harness.Invalidator.InvalidateTerminalAsync(HostFixtures.MerchantAId);

            var fresh = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            fresh.Hosted.Single(h => h.Data.TpeInfo.TerminalId == "TPE-A-001")
                .Data.TpeInfo.MerchantAffiliation.MerchantName.ShouldBe("Operateur A (renamed)");
        }

        [Fact]
        public async Task InvalidatingOneMerchant_DoesNotCorruptItsSiblings()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            await harness.Invalidator.InvalidateTerminalAsync(HostFixtures.MerchantAId);

            var a = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantAId);
            var b = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantBId);
            var c = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantCId);

            a.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-A");
            b.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-B");
            c.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-C");

            // B and C were served from the entries that were never evicted; A came back from the DB.
            harness.Repository.ReadCount(HostFixtures.MerchantAId).ShouldBe(2);
            harness.Repository.ReadCount(HostFixtures.MerchantBId).ShouldBe(1);
            harness.Repository.ReadCount(HostFixtures.MerchantCId).ShouldBe(1);
        }

        [Fact]
        public async Task NothingCachesTheComposedPayload_OnlyTheRowsItIsBuiltFrom()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            // Exactly four keys, all of them per-terminal view rows (ADR-009). A composed entry would
            // be a fifth key that no invalidation path knows about.
            harness.Cache.Keys.Count.ShouldBe(4);
            harness.Cache.Keys.ShouldAllBe(k => k.StartsWith($"{nameof(TerminalConfigurationView)}:"));
        }

        // =========================================================================================
        // S5.2 — the poisoning test, sequential then concurrent.
        // =========================================================================================

        [Fact]
        public async Task Poisoning_ResolveAThenBThenA_EachTimeReturnsItsOwnOperator()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var first = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantAId);
            var second = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantBId);
            var third = await harness.Service.GetTpeConfigurationAsync(HostFixtures.MerchantAId);

            first.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-A");
            second.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-B");
            third.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe("OP-A");

            // The third call is the one that catches a cache keyed on anything but the terminal: it is
            // a warm read of A taken immediately after B warmed its own entry.
            third.Data.TpeInfo.TerminalId.ShouldBe("TPE-A-001");
            third.Data.TpeInfo.MerchantAffiliation.PdvId.ShouldBe("PDV-A");
            third.Data.PaymentMethods.EnabledMethods.Select(m => m.MethodId).ShouldBe(new[] { "CASH" });
            third.Data.PaymentModes.EnabledModes.Select(m => m.ModeCode).ShouldBe(new[] { "EXTRACTIVE", "TPE_PUSH" });
        }

        [Fact]
        public async Task Poisoning_TheComposedReadKeepsEachMerchantsAnswerToItself()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);

            foreach (var entry in composed.Hosted)
            {
                var expectedOperator = entry.Data.TpeInfo.TerminalId switch
                {
                    "TPE-A-001" => "OP-A",
                    "TPE-B-001" => "OP-B",
                    "TPE-C-001" => "OP-C",
                    _ => throw new InvalidOperationException($"unexpected entry {entry.Data.TpeInfo.TerminalId}")
                };

                entry.Data.TpeInfo.MerchantAffiliation.MerchantId.ShouldBe(expectedOperator);
            }

            // Three entries, three distinct operators — not one operator repeated three times, which
            // is exactly what a shared or mis-keyed cache entry would produce.
            composed.Hosted.Select(h => h.Data.TpeInfo.MerchantAffiliation.MerchantId)
                .Distinct()
                .Count()
                .ShouldBe(3);
        }

        [Fact]
        public async Task Poisoning_FiftyConcurrentInterleavedIterations_ZeroCrossContamination()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var expected = new Dictionary<Guid, (string Operator, string Pdv, string Code, string Method)>
            {
                [HostFixtures.MerchantAId] = ("OP-A", "PDV-A", "TPE-A-001", "CASH"),
                [HostFixtures.MerchantBId] = ("OP-B", "PDV-B", "TPE-B-001", "CARD"),
                [HostFixtures.MerchantCId] = ("OP-C", "PDV-C", "TPE-C-001", "CASH")
            };

            var failures = new ConcurrentBag<string>();

            for (var iteration = 0; iteration < 50; iteration++)
            {
                var round = iteration;

                var tasks = expected.Keys.Select(terminalId => Task.Run(async () =>
                {
                    var dto = await harness.Service.GetTpeConfigurationAsync(terminalId);
                    var want = expected[terminalId];

                    var gotOperator = dto.Data.TpeInfo.MerchantAffiliation.MerchantId;
                    var gotPdv = dto.Data.TpeInfo.MerchantAffiliation.PdvId;
                    var gotCode = dto.Data.TpeInfo.TerminalId;
                    var gotMethod = dto.Data.PaymentMethods.EnabledMethods.Single().MethodId;

                    if (gotOperator != want.Operator || gotPdv != want.Pdv ||
                        gotCode != want.Code || gotMethod != want.Method)
                    {
                        failures.Add(
                            $"round {round}: terminal {terminalId} resolved to " +
                            $"({gotOperator}, {gotPdv}, {gotCode}, {gotMethod}) instead of " +
                            $"({want.Operator}, {want.Pdv}, {want.Code}, {want.Method})");
                    }
                })).ToArray();

                await Task.WhenAll(tasks);
            }

            failures.ShouldBeEmpty();
        }

        [Fact]
        public async Task Poisoning_FiftyConcurrentIterationsWithInterleavedEvictions_StillNeverCrossesMerchants()
        {
            var harness = MultiMerchantHarness.WithFullBox();

            var failures = new ConcurrentBag<string>();

            for (var iteration = 0; iteration < 50; iteration++)
            {
                var round = iteration;

                // The nastier version: reads race against the eviction that fans up to the shared box,
                // so every iteration mixes warm rows, cold rows and a just-evicted host.
                var work = new List<Task>
                {
                    Task.Run(() => Check(harness, HostFixtures.MerchantAId, "OP-A", "TPE-A-001", round, failures)),
                    Task.Run(() => Check(harness, HostFixtures.MerchantBId, "OP-B", "TPE-B-001", round, failures)),
                    Task.Run(() => Check(harness, HostFixtures.MerchantCId, "OP-C", "TPE-C-001", round, failures)),
                    Task.Run(async () => await harness.Invalidator.InvalidateTerminalAsync(
                        round % 2 == 0 ? HostFixtures.MerchantAId : HostFixtures.MerchantBId))
                };

                await Task.WhenAll(work);
            }

            failures.ShouldBeEmpty();

            // And the box itself still composes correctly once the noise stops.
            var composed = await harness.Service.GetHostConfigurationAsync(HostFixtures.HostId);
            composed.Hosted.Select(h => h.Data.TpeInfo.MerchantAffiliation.MerchantId)
                .ShouldBe(new[] { "OP-A", "OP-B", "OP-C" }, ignoreOrder: true);
        }

        private static async Task Check(
            MultiMerchantHarness harness,
            Guid terminalId,
            string expectedOperator,
            string expectedCode,
            int round,
            ConcurrentBag<string> failures)
        {
            var dto = await harness.Service.GetTpeConfigurationAsync(terminalId);

            var gotOperator = dto.Data.TpeInfo.MerchantAffiliation.MerchantId;
            var gotCode = dto.Data.TpeInfo.TerminalId;

            if (gotOperator != expectedOperator || gotCode != expectedCode)
            {
                failures.Add(
                    $"round {round}: terminal {terminalId} resolved to ({gotOperator}, {gotCode}) " +
                    $"instead of ({expectedOperator}, {expectedCode})");
            }
        }
    }
}
