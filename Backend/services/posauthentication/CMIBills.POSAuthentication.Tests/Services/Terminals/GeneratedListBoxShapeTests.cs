// ---------------------------------------------------------------------------------------------
//  MULTI-MERCHANT S3.3 - "Back-office list, count and search group hosted rows under their host
//  and do not double-count a box."
//
//  GetTerminalsWithActorsAsync already folded a box into one entry (HostedTerminalGrouping). The
//  ABP-Suite-generated pair - TerminalsAppServiceBase.GetListAsync / ITerminalRepository.GetCountAsync
//  - did not: a box carrying three merchants is four rows in the Terminals table and arrived as four
//  terminals and a TotalCount of 4.
//
//  These are NOT characterization tests. They are the acceptance criterion for the story, and they
//  assert against the production code on BOTH sides of the fix: the "before" number comes from
//  base.ApplyFilter (the generated filter, still reachable and unchanged) rather than from a literal
//  this file counted by hand.
//
//  The existing S0.3 listing characterization tests stay green untouched: they stub the repository,
//  so they pin the app service's forwarding contract, which this story does not change.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Data;
using CMIBills.POSAuthentication.Terminals;
using NSubstitute;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class GeneratedListBoxShapeTests
    {
        private static readonly Guid MerchantOne = Guid.Parse("11000000-0000-4000-8000-000000000001");
        private static readonly Guid MerchantTwo = Guid.Parse("11000000-0000-4000-8000-000000000002");
        private static readonly Guid MerchantThree = Guid.Parse("11000000-0000-4000-8000-000000000003");

        private readonly TerminalCrudCharacterizationHarness _h = new();
        private static readonly Probe Filters = new();

        // ============================================================== the count, at the repository

        /// <summary>
        /// THE defect. One physical box carrying three merchants is four rows; the generated filter
        /// returns all four, which is what both GetListAsync and GetCountAsync page and count over.
        /// After the fix the same fleet yields exactly one entry - the box - and the "before" number
        /// is read from the generated filter itself, not asserted from memory.
        /// </summary>
        [Fact]
        public async Task AThreeMerchantBox_IsFourRowsFlatAndOneEntryOnceShaped()
        {
            var fleet = GivenABoxWithThreeMerchants();

            var flat = Filters.Flat(fleet);
            var shaped = Filters.Shaped(fleet);

            // The generated filter still returns every row of the box - that is what was counted.
            flat.Select(t => t.Id).OrderBy(id => id).ShouldBe(fleet.Select(t => t.Id).OrderBy(id => id));

            // Shaped, the box is one entry.
            shaped.Count.ShouldBe(1);
            shaped.Single().Role.ShouldBe(TerminalRole.Host);

            // ...and the app service reports the shaped number, not the flat one.
            var page = await WhenTheGeneratedListIsRead(shaped);

            page.TotalCount.ShouldBe(shaped.Count);
            page.TotalCount.ShouldBeLessThan(flat.Count);
        }

        /// <summary>
        /// The property the whole zero-regression plan rests on: for a fleet in which every row is
        /// Standalone - which is every row today - the shaping is the identity function, so the S0.3
        /// recorded counts cannot move.
        /// </summary>
        [Fact]
        public void OnAnAllStandaloneFleet_ShapingIsTheIdentityFunction()
        {
            var fleet = Enumerable.Range(0, 7)
                .Select(i => _h.GivenTerminal(externalTerminalId: $"TRM-{i}", serialNumber: $"SN-{i}"))
                .ToList();

            fleet.ShouldAllBe(t => t.Role == TerminalRole.Standalone);

            Filters.Shaped(fleet).Select(t => t.Id)
                .ShouldBe(Filters.Flat(fleet).Select(t => t.Id));
        }

        /// <summary>
        /// Two boxes are two entries, and a standalone terminal alongside them is a third. The rule is
        /// "one entry per box", not "one entry".
        /// </summary>
        [Fact]
        public void EachBoxCountsOnce_AndAStandaloneTerminalCountsAsItsOwnBox()
        {
            var boxOne = _h.GivenHost(externalTerminalId: "DEV-SN-1", serialNumber: "SN-1");
            _h.GivenHostedTerminal(boxOne, MerchantOne, externalTerminalId: "TRM-1A");
            _h.GivenHostedTerminal(boxOne, MerchantTwo, externalTerminalId: "TRM-1B");

            var boxTwo = _h.GivenHost(externalTerminalId: "DEV-SN-2", serialNumber: "SN-2");
            _h.GivenHostedTerminal(boxTwo, MerchantOne, externalTerminalId: "TRM-2A");

            var standalone = _h.GivenTerminal(externalTerminalId: "TRM-SOLO", serialNumber: "SN-SOLO");

            var shaped = Filters.Shaped(_h.LiveRows);

            shaped.Select(t => t.Id).OrderBy(id => id)
                .ShouldBe(new[] { boxOne.Id, boxTwo.Id, standalone.Id }.OrderBy(id => id));
        }

        /// <summary>
        /// A hosted row whose host is filtered OUT is PROMOTED to the top level, not dropped - the
        /// same rule HostedTerminalGrouping applies for the same reason: searching for one merchant
        /// and getting an empty page looks exactly like that terminal not existing.
        /// </summary>
        [Fact]
        public void AMerchantSearchedForDirectly_IsPromotedRatherThanHidden()
        {
            var box = _h.GivenHost(externalTerminalId: "DEV-SN-P", serialNumber: "SN-P");
            var merchant = _h.GivenHostedTerminal(box, MerchantTwo, externalTerminalId: "TRM-WANTED");
            _h.GivenHostedTerminal(box, MerchantOne, externalTerminalId: "TRM-OTHER");

            // The PdvId filter matches the merchant only: a Host has no PdvId at all.
            var shaped = Filters.Shaped(_h.LiveRows, pdvId: MerchantTwo);

            shaped.Select(t => t.Id).ShouldBe(new[] { merchant.Id });
            shaped.Single().Role.ShouldBe(TerminalRole.Hosted);
        }

        /// <summary>
        /// A merchant whose box was soft-deleted is still listed. The host row is invisible to every
        /// query, so nothing represents that merchant but itself.
        /// </summary>
        [Fact]
        public void AMerchantWhoseBoxWasDeleted_IsStillListed()
        {
            var box = _h.GivenHost(externalTerminalId: "DEV-SN-D", serialNumber: "SN-D");
            var merchant = _h.GivenHostedTerminal(box, MerchantOne, externalTerminalId: "TRM-ORPHAN");
            box.IsDeleted = true;

            Filters.Shaped(_h.LiveRows).Select(t => t.Id).ShouldBe(new[] { merchant.Id });
        }

        // ================================================================== the grouping, at the DTO

        /// <summary>
        /// Folding the merchants out of the count must not make them invisible: the box entry carries
        /// them, oldest first - the same order GET /terminals/{hostId}/hosted returns them in.
        /// </summary>
        [Fact]
        public async Task TheBoxEntry_CarriesItsMerchants_OldestFirst()
        {
            var fleet = GivenABoxWithThreeMerchants();
            var shaped = Filters.Shaped(fleet);

            var page = await WhenTheGeneratedListIsRead(shaped);

            var box = page.Items.Single();
            box.Role.ShouldBe(TerminalRole.Host);
            box.HostedTerminals.Select(m => m.ExternalTerminalId)
                .ShouldBe(new[] { "TRM-M1", "TRM-M2", "TRM-M3" });
            box.HostedTerminals.ShouldAllBe(m => m.ParentTerminalId == box.Id);
            box.HostedTerminals.ShouldAllBe(m => m.Role == TerminalRole.Hosted);
        }

        /// <summary>
        /// Every input row is still reachable from the answer - once, either as an entry or nested
        /// under one. Grouping moves rows; it never loses them.
        /// </summary>
        [Fact]
        public async Task EveryRowIsStillReachable_ExactlyOnce()
        {
            GivenABoxWithThreeMerchants();
            _h.GivenTerminal(externalTerminalId: "TRM-SOLO", serialNumber: "SN-SOLO");

            var shaped = Filters.Shaped(_h.LiveRows);
            var page = await WhenTheGeneratedListIsRead(shaped);

            var reachable = page.Items
                .SelectMany(entry => new[] { entry.Id }.Concat(entry.HostedTerminals.Select(m => m.Id)))
                .ToList();

            reachable.Distinct().Count().ShouldBe(reachable.Count);
            reachable.OrderBy(id => id).ShouldBe(_h.LiveRows.Select(r => r.Id).OrderBy(id => id));
        }

        /// <summary>
        /// A Standalone entry carries no merchants, and - the part that matters for a fleet that has
        /// no hosts at all - a page without a single Host costs no second query.
        /// </summary>
        [Fact]
        public async Task AStandaloneOnlyPage_CarriesNoMerchantsAndCostsNoExtraQuery()
        {
            var rows = new List<Terminal>
            {
                _h.GivenTerminal(externalTerminalId: "TRM-X", serialNumber: "SN-X"),
                _h.GivenTerminal(externalTerminalId: "TRM-Y", serialNumber: "SN-Y")
            };

            var page = await WhenTheGeneratedListIsRead(rows);

            page.Items.ShouldAllBe(i => i.HostedTerminals.Count == 0);

            // No Host on the page => no second query. Not awaited: in Received() mode NSubstitute
            // records the call and returns default rather than running the stub.
            _h.Repository.DidNotReceive().GetQueryableAsync();
        }

        // ------------------------------------------------------------------------------- fixtures

        private List<Terminal> GivenABoxWithThreeMerchants()
        {
            var box = _h.GivenHost(externalTerminalId: "DEV-SN-BOX", serialNumber: "SN-BOX");

            _h.GivenHostedTerminal(box, MerchantOne, externalTerminalId: "TRM-M1",
                creationTime: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
            _h.GivenHostedTerminal(box, MerchantTwo, externalTerminalId: "TRM-M2",
                creationTime: new DateTime(2026, 2, 2, 0, 0, 0, DateTimeKind.Utc));
            _h.GivenHostedTerminal(box, MerchantThree, externalTerminalId: "TRM-M3",
                creationTime: new DateTime(2026, 2, 3, 0, 0, 0, DateTimeKind.Utc));

            return _h.LiveRows.ToList();
        }

        /// <summary>
        /// Drives the real <c>TerminalsAppService.GetListAsync</c> over a repository that has already
        /// applied the production shaping - which is what a database-backed repository would hand it.
        /// </summary>
        private Task<Volo.Abp.Application.Dtos.PagedResultDto<TerminalDto>> WhenTheGeneratedListIsRead(
            IReadOnlyCollection<Terminal> shapedRows)
        {
            _h.Repository.GetCountAsync(filterText: null).ReturnsForAnyArgs((long)shapedRows.Count);
            _h.Repository.GetListAsync(filterText: null).ReturnsForAnyArgs(shapedRows.ToList());

            return _h.Sut.GetListAsync(new GetTerminalsInput { MaxResultCount = 1000 });
        }

        /// <summary>
        /// Runs the production filter for real over an in-memory sequence, on both sides of the
        /// override: <see cref="Flat"/> reaches the ABP-Suite-generated filter through a probe that
        /// derives from the GENERATED base (so it does not pick the override up), <see cref="Shaped"/>
        /// reaches the same filter plus S3.3's one-row-per-box rule through the real repository class.
        ///
        /// <para>
        /// Two probe types rather than one calling <c>base.ApplyFilter</c>: inside a class deriving
        /// from <c>EfCoreTerminalRepository</c>, <c>base</c> IS the override.
        /// </para>
        /// </summary>
        private sealed class Probe
        {
            private readonly ShapedProbe _shaped = new();
            private readonly FlatProbe _flat = new();

            public List<Terminal> Shaped(IEnumerable<Terminal> rows, Guid? pdvId = null, string? filterText = null)
                => _shaped.Run(rows, pdvId, filterText);

            public List<Terminal> Flat(IEnumerable<Terminal> rows, Guid? pdvId = null, string? filterText = null)
                => _flat.Run(rows, pdvId, filterText);

            private sealed class ShapedProbe : EfCoreTerminalRepository
            {
                public ShapedProbe()
                    : base(Substitute.For<IDbContextProvider<POSAuthenticationDbContext>>())
                {
                }

                public List<Terminal> Run(IEnumerable<Terminal> rows, Guid? pdvId, string? filterText)
                    => ApplyFilter(rows.AsQueryable(), filterText: filterText, pdvId: pdvId).ToList();
            }

            private sealed class FlatProbe : EfCoreTerminalRepositoryBase
            {
                public FlatProbe()
                    : base(Substitute.For<IDbContextProvider<POSAuthenticationDbContext>>())
                {
                }

                public List<Terminal> Run(IEnumerable<Terminal> rows, Guid? pdvId, string? filterText)
                    => ApplyFilter(rows.AsQueryable(), filterText: filterText, pdvId: pdvId).ToList();
            }
        }
    }
}
