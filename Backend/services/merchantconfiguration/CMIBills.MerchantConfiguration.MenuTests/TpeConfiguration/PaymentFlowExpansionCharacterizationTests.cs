// ---------------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.4 / ConfigurationHelpers.ConvertFlowTypeToStringList (B24).
//
// These tests describe behaviour that ALREADY EXISTS on this branch and are expected to be GREEN.
// A failure means either (a) a REAL REGRESSION, or (b) a DELIBERATE change that must be reviewed and
// deliberately re-baselined here.
//
// The expansion order is FIXED — Push, Declarative, Extractive — regardless of the bit order in the
// stored int, and unknown high bits are silently ignored. `supported_payment_flows` also survives
// alongside the expansion as the raw int (SupportedPaymentFlowsRaw).
// ---------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.Helpers;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class PaymentFlowExpansionCharacterizationTests
    {
        [Theory]
        [InlineData(null, "")]
        [InlineData(0, "")]
        [InlineData(1, "Push")]
        [InlineData(2, "Declarative")]
        [InlineData(3, "Push,Declarative")]
        [InlineData(4, "Extractive")]
        [InlineData(5, "Push,Extractive")]
        [InlineData(6, "Declarative,Extractive")]
        [InlineData(7, "Push,Declarative,Extractive")]
        public void Characterization_ConvertFlowTypeToStringList_ExpandsFlagsInPushDeclarativeExtractiveOrder(
            int? raw, string expectedCsv)
        {
            var expected = expectedCsv.Length == 0
                ? new List<string>()
                : expectedCsv.Split(',').ToList();

            ConfigurationHelpers.ConvertFlowTypeToStringList(raw).ShouldBe(expected);
        }

        [Theory]
        [InlineData(8, "")]                    // unknown bit alone
        [InlineData(15, "Push,Declarative,Extractive")]  // known bits + one unknown high bit
        [InlineData(1024, "")]
        public void Characterization_ConvertFlowTypeToStringList_IgnoresUnknownHighBitsWithoutThrowing(
            int raw, string expectedCsv)
        {
            var expected = expectedCsv.Length == 0
                ? new List<string>()
                : expectedCsv.Split(',').ToList();

            ConfigurationHelpers.ConvertFlowTypeToStringList(raw).ShouldBe(expected);
        }

        [Fact]
        public void Characterization_PaymentFlowTypeEnum_HasTheThreeFlagValuesTheExpansionRelieson()
        {
            ((int)PaymentFlowType.None).ShouldBe(0);
            ((int)PaymentFlowType.Push).ShouldBe(1);
            ((int)PaymentFlowType.Declarative).ShouldBe(2);
            ((int)PaymentFlowType.Extractive).ShouldBe(4);
        }

        [Fact]
        public async Task Characterization_SupportedPaymentFlowsRaw_IsKeptAlongsideTheExpandedList()
        {
            var view = TpeFixtures.GoldenView();
            view.PaymentMethodsData =
                """
                [{"method_id":"CASH","method_name":"Espèces","is_active":true,"priority":1,"supported_payment_flows":7}]
                """;

            var harness = new TpeHarness().WithRepositoryRow(view);
            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            var method = dto.Data.PaymentMethods.EnabledMethods.Single();
            method.SupportedPaymentFlowsRaw.ShouldBe(7);
            method.SupportedPayments.ShouldBe(new[] { "Push", "Declarative", "Extractive" });
        }

        [Fact]
        public async Task Characterization_MissingSupportedPaymentFlowsKey_YieldsNullRawAndAnEmptyExpansion()
        {
            var view = TpeFixtures.GoldenView();
            view.PaymentMethodsData =
                """
                [{"method_id":"CASH","method_name":"Espèces","is_active":true,"priority":1}]
                """;

            var harness = new TpeHarness().WithRepositoryRow(view);
            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            var method = dto.Data.PaymentMethods.EnabledMethods.Single();
            method.SupportedPaymentFlowsRaw.ShouldBeNull();
            method.SupportedPayments.ShouldBeEmpty();
        }
    }
}
