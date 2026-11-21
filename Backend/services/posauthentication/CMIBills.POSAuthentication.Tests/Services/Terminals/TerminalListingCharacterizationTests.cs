// ---------------------------------------------------------------------------------------------
//  CHARACTERIZATION TESTS - S0.3 Terminal CRUD / listing, filtering and sorting
//  TerminalsAppService.GetListAsync + EfCoreTerminalRepositoryBase.ApplyFilter + SortingSanitizer
//
//  These tests describe the behaviour that EXISTS TODAY on branch feature/multimerchant-tpe.
//  They are expected to be GREEN. A failure means either a real regression, or a deliberate
//  behaviour change that must be reviewed together with the test - never "fix" the system to make
//  one of these pass.
//
//  ApplyFilter is exercised for real over an in-memory IQueryable. Note two consequences of doing
//  it in LINQ-to-Objects rather than against a database:
//    * the ISoftDelete global query filter is NOT part of ApplyFilter (it is an EF model filter),
//      so soft-delete exclusion is characterized separately in
//      TerminalPersistenceModelCharacterizationTests;
//    * `e.MacAddress!.Contains(...)` would NullReference in memory where SQL would simply not
//      match, so the FilterText fixture gives every row a non-null MacAddress/IpAddress.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Data;
using CMIBills.POSAuthentication.Security;
using CMIBills.POSAuthentication.Terminals;
using NSubstitute;
using NSubstitute.Core;
using Shouldly;
using Volo.Abp.Application.Dtos;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalListingCharacterizationTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly FilterProbe Filters = new();

        // ============================================================ B37 paging + forwarding

        /// <summary>
        /// B37 - GetTerminalsInput derives from PagedAndSortedResultRequestDto, whose MaxResultCount
        /// defaults to 10. A caller who does not override it gets 10 rows back however many match.
        /// </summary>
        [Fact]
        public void Characterization_GetTerminalsInput_DefaultsToTenRowsPerPageAndNoSorting()
        {
            var input = new GetTerminalsInput();

            input.MaxResultCount.ShouldBe(10);
            input.MaxResultCount.ShouldBe(LimitedResultRequestDto.DefaultMaxResultCount);
            input.SkipCount.ShouldBe(0);
            input.Sorting.ShouldBeNull();
            input.PdvId.ShouldBeNull();
        }

        /// <summary>
        /// B37 - the app service forwards the filter and the paging window to the repository verbatim,
        /// and returns the repository's own TotalCount (i.e. the count is NOT the page size).
        /// </summary>
        [Fact]
        public async Task Characterization_GetList_ForwardsThePdvFilterAndPagingWindowToTheRepository()
        {
            var pdvId = Guid.NewGuid();
            var page = new List<Terminal> { _h.GivenTerminal(externalTerminalId: "TRM-1", serialNumber: "SN-1", pdvId: pdvId) };

            _h.Repository.GetCountAsync(filterText: null).ReturnsForAnyArgs(13L);
            _h.Repository.GetListAsync(filterText: null).ReturnsForAnyArgs(page);

            var result = await _h.Sut.GetListAsync(new GetTerminalsInput { PdvId = pdvId });

            result.TotalCount.ShouldBe(13);
            result.Items.Count.ShouldBe(1);
            result.Items[0].ExternalTerminalId.ShouldBe("TRM-1");
            result.Items[0].PdvId.ShouldBe(pdvId);

            var call = _h.Repository.ReceivedCalls().Single(c =>
                c.GetMethodInfo().Name == nameof(ITerminalRepository.GetListAsync) &&
                c.GetMethodInfo().GetParameters().Any(p => p.Name == "pdvId"));

            Arg(call, "pdvId").ShouldBe(pdvId);
            Arg(call, "actorId").ShouldBeNull();
            Arg(call, "filterText").ShouldBeNull();
            Arg(call, "maxResultCount").ShouldBe(10);
            Arg(call, "skipCount").ShouldBe(0);
            Arg(call, "sorting").ShouldBeNull();
        }

        /// <summary>B37 - an explicit MaxResultCount is forwarded instead of the default 10.</summary>
        [Fact]
        public async Task Characterization_GetList_ExplicitMaxResultCountIsForwarded()
        {
            _h.Repository.GetCountAsync(filterText: null).ReturnsForAnyArgs(13L);
            _h.Repository.GetListAsync(filterText: null).ReturnsForAnyArgs(new List<Terminal>());

            await _h.Sut.GetListAsync(new GetTerminalsInput { MaxResultCount = 100, SkipCount = 20 });

            var call = _h.Repository.ReceivedCalls().Single(c =>
                c.GetMethodInfo().Name == nameof(ITerminalRepository.GetListAsync) &&
                c.GetMethodInfo().GetParameters().Any(p => p.Name == "pdvId"));

            Arg(call, "maxResultCount").ShouldBe(100);
            Arg(call, "skipCount").ShouldBe(20);
        }

        // ================================================================= B37 / B38 ApplyFilter

        /// <summary>B37 - the PdvId filter is EXACT Guid equality, applied only when the Guid? has a value.</summary>
        [Fact]
        public void Characterization_ApplyFilter_PdvId_IsExactGuidEquality()
        {
            var p1 = Guid.NewGuid();
            var p2 = Guid.NewGuid();

            var rows = Enumerable.Range(0, 13).Select(i => Row($"TRM-A{i}", $"SN-A{i}", pdvId: p1))
                .Concat(Enumerable.Range(0, 4).Select(i => Row($"TRM-B{i}", $"SN-B{i}", pdvId: p2)))
                .ToList();

            Filters.Filter(rows, pdvId: p1).Count().ShouldBe(13);
            Filters.Filter(rows, pdvId: p2).Count().ShouldBe(4);
            Filters.Filter(rows, pdvId: Guid.NewGuid()).ShouldBeEmpty();
            Filters.Filter(rows, pdvId: null).Count().ShouldBe(17); // no filter at all
        }

        /// <summary>
        /// B38 - SURPRISE: the string filters are CONTAINS, not equality - including SerialNumber.
        /// Asking for "SN-001" also returns "SN-0010".
        /// </summary>
        [Fact]
        public void Characterization_ApplyFilter_SerialNumber_IsContainsNotEquality()
        {
            var rows = new List<Terminal>
            {
                Row("TRM-1", "SN-001"),
                Row("TRM-2", "SN-0010"),
                Row("TRM-3", "SN-002")
            };

            var matched = Filters.Filter(rows, serialNumber: "SN-001").ToList();

            matched.Count.ShouldBe(2);
            matched.Select(t => t.SerialNumber).OrderBy(s => s).ShouldBe(new[] { "SN-001", "SN-0010" });
        }

        /// <summary>B38 - MacAddress, IpAddress, ConfigurationHash, Imprint and PublicKey are Contains too.</summary>
        [Fact]
        public void Characterization_ApplyFilter_TheOtherStringFilters_AreAlsoContains()
        {
            var rows = new List<Terminal>
            {
                Row("TRM-1", "SN-1", macAddress: "AA:BB:CC:DD:EE:01", ipAddress: "10.0.0.1",
                    configurationHash: "CFG-ALPHA", imprint: "IMP-ALPHA", publicKey: "PK-ALPHA"),
                Row("TRM-2", "SN-2", macAddress: "AA:BB:CC:DD:EE:02", ipAddress: "192.168.1.9",
                    configurationHash: "CFG-BETA", imprint: "IMP-BETA", publicKey: "PK-BETA")
            };

            Filters.Filter(rows, macAddress: "EE:01").Single().ExternalTerminalId.ShouldBe("TRM-1");
            Filters.Filter(rows, ipAddress: "192.168").Single().ExternalTerminalId.ShouldBe("TRM-2");
            Filters.Filter(rows, configurationHash: "ALPHA").Single().ExternalTerminalId.ShouldBe("TRM-1");
            Filters.Filter(rows, imprint: "BETA").Single().ExternalTerminalId.ShouldBe("TRM-2");
            Filters.Filter(rows, publicKey: "PK-").Count().ShouldBe(2);
        }

        /// <summary>
        /// B38 - FilterText ORs Contains across SerialNumber | MacAddress | IpAddress |
        /// ConfigurationHash | Imprint | PublicKey. ExternalTerminalId is NOT one of them on this
        /// endpoint (it is the only field GetTerminalsWithActorsAsync searches).
        /// </summary>
        [Fact]
        public void Characterization_ApplyFilter_FilterText_OrsSixColumns_AndExcludesExternalTerminalId()
        {
            var rows = new List<Terminal>
            {
                Row("TRM-NEEDLE", "SN-1", macAddress: "AA:BB:CC:DD:EE:01", ipAddress: "10.0.0.1",
                    configurationHash: "CFG-1", imprint: "IMP-1", publicKey: "PK-1"),
                Row("TRM-2", "SN-NEEDLE", macAddress: "AA:BB:CC:DD:EE:02", ipAddress: "10.0.0.2",
                    configurationHash: "CFG-2", imprint: "IMP-2", publicKey: "PK-2"),
                Row("TRM-3", "SN-3", macAddress: "AA:BB:CC:DD:EE:03", ipAddress: "10.0.0.3",
                    configurationHash: "CFG-3", imprint: "NEEDLE-IMP", publicKey: "PK-3")
            };

            var matched = Filters.Filter(rows, filterText: "NEEDLE").ToList();

            matched.Count.ShouldBe(2);
            matched.Select(t => t.ExternalTerminalId).OrderBy(s => s).ShouldBe(new[] { "TRM-2", "TRM-3" });
            matched.ShouldNotContain(t => t.ExternalTerminalId == "TRM-NEEDLE");
        }

        /// <summary>B37 - the numeric/date range filters are inclusive on both ends.</summary>
        [Fact]
        public void Characterization_ApplyFilter_RangeFiltersAreInclusive()
        {
            var rows = new List<Terminal>
            {
                Row("TRM-1", "SN-1", batteryLevel: 10),
                Row("TRM-2", "SN-2", batteryLevel: 50),
                Row("TRM-3", "SN-3", batteryLevel: 90)
            };

            Filters.Filter(rows, batteryLevelMin: 50).Count().ShouldBe(2);
            Filters.Filter(rows, batteryLevelMax: 50).Count().ShouldBe(2);
            Filters.Filter(rows, batteryLevelMin: 50, batteryLevelMax: 50).Single().BatteryLevel.ShouldBe(50);
        }

        // ==================================================================== B39 sort sanitizing

        /// <summary>B39 - the fallback sort used by the terminal repository is "CreationTime desc".</summary>
        [Fact]
        public void Characterization_TerminalConsts_DefaultSortingIsCreationTimeDesc()
        {
            TerminalConsts.GetDefaultSorting(withEntityName: false).ShouldBe("CreationTime desc");
            TerminalConsts.GetDefaultSorting(withEntityName: true).ShouldBe("Terminal.CreationTime desc");
        }

        /// <summary>
        /// B39 - an unsafe Dynamic-LINQ sort expression is REJECTED and silently replaced by the
        /// caller's fallback. The request succeeds with default ordering rather than throwing.
        /// </summary>
        [Theory]
        [InlineData("iif(Imprint.StartsWith(\"a\"),0,1)")]
        [InlineData("Imprint.Substring(0,1)")]
        [InlineData("SerialNumber asc, iif(1==1,0,1)")]
        [InlineData("SerialNumber ascending")]
        [InlineData("SerialNumber asc desc")]
        [InlineData("1")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Characterization_SortingSanitizer_UnsafeOrEmptySorting_FallsBackToTheDefault(string? sorting)
        {
            SortingSanitizer.IsSafe(sorting).ShouldBeFalse();
            SortingSanitizer.Sanitize(sorting, TerminalConsts.GetDefaultSorting(false)).ShouldBe("CreationTime desc");
        }

        /// <summary>B39 - a plain column sort is accepted verbatim, in every legitimate shape.</summary>
        [Theory]
        [InlineData("SerialNumber")]
        [InlineData("SerialNumber asc")]
        [InlineData("SerialNumber DESC")]
        [InlineData("Actor.Name asc")]
        [InlineData("SerialNumber asc, ExternalTerminalId desc")]
        public void Characterization_SortingSanitizer_PlainColumnSorting_IsAcceptedVerbatim(string sorting)
        {
            SortingSanitizer.IsSafe(sorting).ShouldBeTrue();
            SortingSanitizer.Sanitize(sorting, "CreationTime desc").ShouldBe(sorting);
        }

        /// <summary>
        /// B39 - end to end over Dynamic LINQ: the sanitized string is what actually orders the rows,
        /// so an injected expression degrades to newest-first instead of leaking an ordering oracle.
        /// </summary>
        [Fact]
        public void Characterization_Sorting_InjectedExpression_OrdersByCreationTimeDesc()
        {
            var rows = new List<Terminal>
            {
                Row("TRM-1", "SN-C", creationTime: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                Row("TRM-2", "SN-A", creationTime: new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)),
                Row("TRM-3", "SN-B", creationTime: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc))
            };

            var injected = SortingSanitizer.Sanitize("iif(Imprint.StartsWith(\"a\"),0,1)", TerminalConsts.GetDefaultSorting(false));
            rows.AsQueryable().OrderBy(injected).Select(t => t.ExternalTerminalId).ShouldBe(new[] { "TRM-2", "TRM-3", "TRM-1" });

            var explicitSort = SortingSanitizer.Sanitize("SerialNumber asc", TerminalConsts.GetDefaultSorting(false));
            rows.AsQueryable().OrderBy(explicitSort).Select(t => t.SerialNumber).ShouldBe(new[] { "SN-A", "SN-B", "SN-C" });
        }

        // --------------------------------------------------------------------------------- helpers

        private static object? Arg(ICall call, string parameterName)
            => TerminalCrudCharacterizationHarness.ArgumentByName(call, parameterName);

        private static Terminal Row(
            string externalTerminalId,
            string serialNumber,
            Guid? pdvId = null,
            string macAddress = "AA:AA:AA:AA:AA:AA",
            string ipAddress = "10.0.0.1",
            string configurationHash = "CFG",
            string imprint = "IMP",
            string publicKey = "PK",
            int batteryLevel = 50,
            DateTime? creationTime = null)
            => new(
                id: Guid.NewGuid(),
                actorId: Guid.NewGuid(),
                pdvId: pdvId ?? Guid.NewGuid(),
                terminalBrandId: Guid.NewGuid(),
                terminalModelId: Guid.NewGuid(),
                terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(),
                terminalCapacityId: Guid.NewGuid(),
                terminalStatusId: Guid.NewGuid(),
                serialNumber: serialNumber,
                installationDate: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                lastActivity: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                batteryLevel: batteryLevel,
                signalStrength: 0,
                temperature: 0,
                uptime: 0,
                lastRebootTime: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                configurationHash: configurationHash,
                imprint: imprint,
                publicKey: publicKey,
                parentActorId: Guid.NewGuid(),
                externalTerminalId: externalTerminalId,
                macAddress: macAddress,
                ipAddress: ipAddress,
                billGroupId: "BG")
            {
                CreationTime = creationTime ?? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

        /// <summary>
        /// Exposes the production <c>EfCoreTerminalRepositoryBase.ApplyFilter</c> so the real filter
        /// expression tree can be executed against an in-memory sequence.
        /// </summary>
        private sealed class FilterProbe : EfCoreTerminalRepositoryBase
        {
            public FilterProbe()
                : base(Substitute.For<IDbContextProvider<POSAuthenticationDbContext>>())
            {
            }

            public IEnumerable<Terminal> Filter(
                IEnumerable<Terminal> rows,
                string? filterText = null,
                Guid? actorId = null,
                Guid? pdvId = null,
                string? serialNumber = null,
                string? macAddress = null,
                string? ipAddress = null,
                string? configurationHash = null,
                string? imprint = null,
                string? publicKey = null,
                int? batteryLevelMin = null,
                int? batteryLevelMax = null)
                => ApplyFilter(
                    rows.AsQueryable(),
                    filterText: filterText,
                    actorId: actorId,
                    pdvId: pdvId,
                    serialNumber: serialNumber,
                    macAddress: macAddress,
                    ipAddress: ipAddress,
                    batteryLevelMin: batteryLevelMin,
                    batteryLevelMax: batteryLevelMax,
                    configurationHash: configurationHash,
                    imprint: imprint,
                    publicKey: publicKey).ToList();
        }
    }
}
