// ---------------------------------------------------------------------------------------------------
// S3.3 (second half) — host rows in vw_terminal_configuration2.
//
// The view LEFT JOINs the merchant chain, so a Host — a box with a NULL PdvId, which is how it says it
// bills for nobody — does not vanish from the view. It appears with a null merchant. That is correct
// for a BY-ID read (it is the device block) and wrong for any LIST read, which is what
// TerminalConfigurationViewFilters is for.
//
// These tests pin both halves of that: the filter drops exactly the host rows and nothing else, and the
// only read that exists today is still the unfiltered by-id one.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Entities.Views;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TerminalConfigurationViewHostFilterTests
    {
        private static readonly Guid MerchantActorA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantActorB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        /// <summary>
        /// A host row is exactly what the LEFT JOIN produces for a box: a real terminal, no merchant.
        /// The filter drops it and keeps every row that does resolve to a merchant.
        /// </summary>
        [Fact]
        public void Filter_DropsHostRows_AndKeepsStandaloneAndHostedRows()
        {
            var rows = new List<TerminalConfigurationView>
            {
                Row("TRM-STANDALONE", MerchantActorA),
                Row("DEV-SN-BOX", merchantActorId: null),   // the Host
                Row("TRM-HOSTED-A", MerchantActorA),
                Row("TRM-HOSTED-B", MerchantActorB)
            };

            var kept = rows.AsQueryable().ExcludingHostRows().ToList();

            kept.Select(r => r.TerminalExternalId)
                .ShouldBe(new[] { "TRM-STANDALONE", "TRM-HOSTED-A", "TRM-HOSTED-B" });
            kept.ShouldAllBe(r => r.MerchantActorId != null);
        }

        /// <summary>
        /// A hosted row is NOT filtered out. It has a merchant of its own — it is the row that takes
        /// the money — and dropping it would hide every multi-merchant transaction from any list built
        /// on this view.
        /// </summary>
        [Fact]
        public void Filter_KeepsHostedRows_TheyAreTheOnesThatTakeTheMoney()
        {
            var hosted = Row("TRM-HOSTED-A", MerchantActorA);

            new[] { hosted }.AsQueryable().ExcludingHostRows().ShouldHaveSingleItem()
                .TerminalExternalId.ShouldBe("TRM-HOSTED-A");
        }

        /// <summary>A page of today's fleet — every row a merchant's — passes through untouched.</summary>
        [Fact]
        public void Filter_OverATodayShapedFleet_KeepsEverything()
        {
            var rows = Enumerable.Range(0, 7)
                .Select(i => Row($"TRM-{i:00}", MerchantActorA))
                .ToList();

            rows.AsQueryable().ExcludingHostRows().Count().ShouldBe(7);
        }

        /// <summary>
        /// The filter reads MerchantActorId, not PdvId. Stated as its own assertion because the two
        /// are both nullable on a host and picking the wrong one would still pass every test above —
        /// until a row with a broken merchant chain arrived.
        /// </summary>
        [Fact]
        public void Filter_TestsTheMerchantActorId()
        {
            TerminalConfigurationViewFilters.MerchantRowsOnly.ToString()
                .ShouldContain(nameof(TerminalConfigurationView.MerchantActorId));

            var brokenChain = Row("TRM-BROKEN", merchantActorId: null);
            brokenChain.PdvId = "a-pdv-that-resolved";

            new[] { brokenChain }.AsQueryable().ExcludingHostRows().ShouldBeEmpty();
        }

        /// <summary>
        /// GUARD. The by-id read must stay unfiltered — it is how a host's device block is fetched —
        /// and it is currently the ONLY read of the view. If a list-type read is added to this
        /// repository, this test fails and points at the filter it has to apply.
        /// </summary>
        [Fact]
        public void Repository_ExposesExactlyOneRead_AndItIsTheUnfilteredByIdOne()
        {
            var reads = typeof(EfCoreTerminalConfigurationRepository)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(m => m.Name)
                .ToList();

            reads.ShouldBe(new[] { nameof(EfCoreTerminalConfigurationRepository.GetByTerminalIdAsync) });

            typeof(ITerminalConfigurationRepository)
                .GetMethods()
                .Select(m => m.Name)
                .ShouldBe(new[] { nameof(ITerminalConfigurationRepository.GetByTerminalIdAsync) });
        }

        // --------------------------------------------------------------------------------- helper

        private static TerminalConfigurationView Row(string terminalExternalId, Guid? merchantActorId)
            => new()
            {
                TerminalInternalId = Guid.NewGuid(),
                TerminalExternalId = terminalExternalId,
                MerchantActorId = merchantActorId,
                MerchantId = merchantActorId?.ToString(),
                MerchantName = merchantActorId == null ? null : "A merchant",
                PdvId = merchantActorId?.ToString(),
                PdvName = merchantActorId == null ? null : "A PDV"
            };
    }
}
