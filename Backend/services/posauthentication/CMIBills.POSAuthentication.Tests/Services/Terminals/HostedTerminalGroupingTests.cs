// ---------------------------------------------------------------------------------------------
//  S3.3 - the back-office list returns one entry per BOX, not one per row in Terminals.
//
//  HostedTerminalGrouping is the rule the paged endpoint applies at step 6b of
//  TerminalsAppService.GetTerminalsWithActorsAsync. It is exercised directly, the way
//  SortingSanitizer is: the endpoint around it is a gRPC fan-out and a paging window, and neither
//  says anything about the decision being made here.
//
//  The load-bearing assertion is the LAST group: for a fleet in which every row is Standalone -
//  which is every row today - this is the identity function. That is what keeps the counts S0.3
//  recorded for existing PDVs exactly where they were.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class HostedTerminalGroupingTests
    {
        private static readonly Guid HostId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid OtherHostId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // ============================================================ one entry per physical box

        /// <summary>
        /// The case the story exists for: a box with two merchants is three rows in Terminals and must
        /// read as ONE terminal, with its merchants underneath it.
        /// </summary>
        [Fact]
        public void Grouping_AHostWithTwoMerchants_IsOneEntryCarryingBoth()
        {
            var host = Row(HostId, "DEV-SN-BOX", hostId: null);
            var merchantA = Row(Guid.NewGuid(), "TRM-A", hostId: HostId);
            var merchantB = Row(Guid.NewGuid(), "TRM-B", hostId: HostId);

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(
                new List<TerminalWithActorDto> { host, merchantA, merchantB });

            boxes.Count.ShouldBe(1);
            boxes.Single().Terminal.ExternalTerminalId.ShouldBe("DEV-SN-BOX");

            boxes.Single().HostedTerminals
                .Select(h => h.Terminal.ExternalTerminalId)
                .ShouldBe(new[] { "TRM-A", "TRM-B" });
        }

        /// <summary>Every input row comes back exactly once — nested or top level, never both.</summary>
        [Fact]
        public void Grouping_EveryRowAppearsExactlyOnce()
        {
            var rows = new List<TerminalWithActorDto>
            {
                Row(HostId, "DEV-SN-BOX", hostId: null),
                Row(Guid.NewGuid(), "TRM-A", hostId: HostId),
                Row(Guid.NewGuid(), "TRM-B", hostId: HostId),
                Row(Guid.NewGuid(), "TRM-STANDALONE", hostId: null)
            };

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(rows);

            var everythingReturned = boxes
                .SelectMany(b => new[] { b }.Concat(b.HostedTerminals))
                .Select(b => b.Terminal.ExternalTerminalId)
                .ToList();

            everythingReturned.Count.ShouldBe(4);
            everythingReturned.Distinct().Count().ShouldBe(4);
            everythingReturned.OrderBy(c => c).ShouldBe(
                new[] { "DEV-SN-BOX", "TRM-A", "TRM-B", "TRM-STANDALONE" });
        }

        /// <summary>A standalone terminal is its own box and never acquires children.</summary>
        [Fact]
        public void Grouping_StandaloneRows_StayAtTheTopLevelWithNoChildren()
        {
            var rows = new List<TerminalWithActorDto>
            {
                Row(Guid.NewGuid(), "TRM-1", hostId: null),
                Row(Guid.NewGuid(), "TRM-2", hostId: null)
            };

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(rows);

            boxes.Count.ShouldBe(2);
            boxes.ShouldAllBe(b => b.HostedTerminals.Count == 0);
        }

        /// <summary>Two boxes side by side keep their own merchants.</summary>
        [Fact]
        public void Grouping_TwoHosts_EachKeepsItsOwnMerchants()
        {
            var rows = new List<TerminalWithActorDto>
            {
                Row(HostId, "DEV-BOX-1", hostId: null),
                Row(OtherHostId, "DEV-BOX-2", hostId: null),
                Row(Guid.NewGuid(), "TRM-ON-1", hostId: HostId),
                Row(Guid.NewGuid(), "TRM-ON-2", hostId: OtherHostId)
            };

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(rows);

            boxes.Count.ShouldBe(2);
            boxes[0].HostedTerminals.Single().Terminal.ExternalTerminalId.ShouldBe("TRM-ON-1");
            boxes[1].HostedTerminals.Single().Terminal.ExternalTerminalId.ShouldBe("TRM-ON-2");
        }

        // =============================================== a hosted row whose host is not in the set

        /// <summary>
        /// Searching for one merchant returns that merchant, even though its host is not on the page.
        /// Dropping it would be the worse of the two failures: an empty page looks exactly like the
        /// terminal not existing.
        /// </summary>
        [Fact]
        public void Grouping_AHostedRowWhoseHostIsAbsent_IsPromotedRatherThanDropped()
        {
            var orphanedByTheFilter = Row(Guid.NewGuid(), "TRM-A", hostId: HostId);

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(
                new List<TerminalWithActorDto> { orphanedByTheFilter });

            boxes.Count.ShouldBe(1);
            boxes.Single().Terminal.ExternalTerminalId.ShouldBe("TRM-A");
            boxes.Single().Terminal.ParentTerminalId.ShouldBe(HostId);
            boxes.Single().HostedTerminals.ShouldBeEmpty();
        }

        /// <summary>A row that somehow named itself as its host is listed, not lost in a self-loop.</summary>
        [Fact]
        public void Grouping_ARowNamingItselfAsItsHost_StaysAtTheTopLevel()
        {
            var selfReferencing = Row(HostId, "TRM-SELF", hostId: HostId);

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(
                new List<TerminalWithActorDto> { selfReferencing });

            boxes.ShouldHaveSingleItem().Terminal.ExternalTerminalId.ShouldBe("TRM-SELF");
            boxes.Single().HostedTerminals.ShouldBeEmpty();
        }

        // ============================================================================ ordering

        /// <summary>The caller's sort order survives, at the top level and within each host.</summary>
        [Fact]
        public void Grouping_PreservesInputOrder()
        {
            var rows = new List<TerminalWithActorDto>
            {
                Row(Guid.NewGuid(), "TRM-FIRST", hostId: null),
                Row(HostId, "DEV-BOX", hostId: null),
                Row(Guid.NewGuid(), "TRM-CHILD-1", hostId: HostId),
                Row(Guid.NewGuid(), "TRM-LAST", hostId: null),
                Row(Guid.NewGuid(), "TRM-CHILD-2", hostId: HostId)
            };

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(rows);

            boxes.Select(b => b.Terminal.ExternalTerminalId)
                .ShouldBe(new[] { "TRM-FIRST", "DEV-BOX", "TRM-LAST" });

            boxes[1].HostedTerminals.Select(h => h.Terminal.ExternalTerminalId)
                .ShouldBe(new[] { "TRM-CHILD-1", "TRM-CHILD-2" });
        }

        // ================================================= the fleet as it is today: unchanged

        /// <summary>
        /// THE NO-REGRESSION ASSERTION for S3.3. Over a page in which every row is Standalone — which
        /// is every row in the fleet — grouping is the identity function: same rows, same order, same
        /// count, no nesting. This is why the per-PDV counts S0.3 recorded cannot have moved.
        /// </summary>
        [Fact]
        public void Grouping_OverATodayShapedFleet_IsTheIdentityFunction()
        {
            var rows = Enumerable.Range(0, 13)
                .Select(i => Row(Guid.NewGuid(), $"TRM-{i:00}", hostId: null))
                .ToList();

            var boxes = HostedTerminalGrouping.GroupHostedUnderTheirHost(rows);

            boxes.Count.ShouldBe(13);
            boxes.ShouldBe(rows);
            boxes.SelectMany(b => b.HostedTerminals).ShouldBeEmpty();
        }

        /// <summary>An empty page groups to an empty page rather than throwing.</summary>
        [Fact]
        public void Grouping_AnEmptyPage_ReturnsAnEmptyPage()
        {
            HostedTerminalGrouping.GroupHostedUnderTheirHost(new List<TerminalWithActorDto>())
                .ShouldBeEmpty();
        }

        // --------------------------------------------------------------------------------- helper

        private static TerminalWithActorDto Row(Guid id, string externalTerminalId, Guid? hostId)
            => new()
            {
                Terminal = new TerminalDto
                {
                    Id = id,
                    ExternalTerminalId = externalTerminalId,
                    ParentTerminalId = hostId,
                    Role = hostId.HasValue ? TerminalRole.Hosted : TerminalRole.Standalone
                },
                Actor = new ActorDto { Id = id.ToString(), Name = externalTerminalId, Code = externalTerminalId }
            };
    }
}
