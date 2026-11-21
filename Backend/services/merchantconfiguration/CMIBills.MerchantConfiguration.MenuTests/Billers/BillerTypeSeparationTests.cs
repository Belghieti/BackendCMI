// The declarative catalogue is a SHOP, not a list of creditors.
//
// Extractive creditors and declarative merchants are stored in the same Billers table, and until now
// nothing distinguished them. A declarative "biller" is not a creditor at all - it is a merchant, and
// its "bills" are the articles it sells. The declarative read could therefore hand a terminal a water
// company next to a corner store, because it had no way to tell which was which.
//
// THE SAFETY PROPERTY THESE TESTS EXIST FOR. An UNCLASSIFIED row (BillerType null - which is every
// row that predates the column) must still be returned. Only a row EXPLICITLY marked EXTRACTIVE is
// dropped. Filtering on "is DECLARATIVE" instead would have blanked the declarative menu on every
// environment the moment this deployed, because nothing is classified yet.
using CMIBills.MerchantConfiguration.Billers;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Billers
{
    public class BillerTypeSeparationTests
    {
        /// <summary>
        /// THE RULE the declarative read applies, exercised directly. The read itself is covered by
        /// the catalogue-scope tests; what is pinned here is the classification decision, because
        /// getting it backwards is what would empty a live menu.
        /// </summary>
        [Theory]
        // explicitly the other kind -> dropped
        [InlineData("EXTRACTIVE", true)]
        [InlineData("extractive", true)]      // case must not decide it
        [InlineData("  EXTRACTIVE  ", true)]  // nor whitespace from a back-office paste
        // everything else -> kept
        [InlineData("DECLARATIVE", false)]
        [InlineData(null, false)]             // unclassified: every row predating the column
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("SOMETHING_ELSE", false)] // an unknown value is not a licence to hide a row
        public void OnlyARowExplicitlyMarkedExtractive_IsDroppedFromTheDeclarativeCatalogue(
            string? billerType, bool shouldBeDropped)
        {
            BillerTypes.IsExplicitly(billerType, BillerTypes.Extractive)
                .ShouldBe(shouldBeDropped);
        }

        /// <summary>
        /// The two kinds must not be confusable by the same helper - a declarative row must never
        /// answer true for "is extractive", whatever the casing.
        /// </summary>
        [Fact]
        public void TheTwoKinds_AreNotConfusable()
        {
            BillerTypes.IsExplicitly(BillerTypes.Declarative, BillerTypes.Extractive).ShouldBeFalse();
            BillerTypes.IsExplicitly(BillerTypes.Extractive, BillerTypes.Declarative).ShouldBeFalse();

            BillerTypes.IsExplicitly(BillerTypes.Declarative, BillerTypes.Declarative).ShouldBeTrue();
            BillerTypes.IsExplicitly(BillerTypes.Extractive, BillerTypes.Extractive).ShouldBeTrue();
        }

        /// <summary>
        /// Unclassified is NULL, not a magic string. Pinned because "UNKNOWN" or "" would look
        /// equivalent and would then be a value somebody could accidentally filter on.
        /// </summary>
        [Fact]
        public void Unclassified_IsNull()
        {
            BillerTypes.Unclassified.ShouldBeNull();
            BillerTypes.IsExplicitly(BillerTypes.Unclassified, BillerTypes.Extractive).ShouldBeFalse();
            BillerTypes.IsExplicitly(BillerTypes.Unclassified, BillerTypes.Declarative).ShouldBeFalse();
        }

        /// <summary>
        /// The wire values are a contract with the back office and with SQL. Pinned so a refactor to
        /// an enum, or a rename, cannot silently reclassify live rows.
        /// </summary>
        [Fact]
        public void TheStoredValues_AreTheOnesTheBackOfficeAndSqlWrite()
        {
            BillerTypes.Extractive.ShouldBe("EXTRACTIVE");
            BillerTypes.Declarative.ShouldBe("DECLARATIVE");
        }
    }
}
