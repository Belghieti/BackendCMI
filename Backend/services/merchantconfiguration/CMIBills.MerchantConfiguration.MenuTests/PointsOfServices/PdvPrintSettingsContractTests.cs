// ---------------------------------------------------------------------------------------------------
// PART B contract. The PDV print settings must stay on the WRITE path.
//
// PrintMode / PrintReceiptTypes exist on the PointsOfService entity and already reach the terminal in
// its configuration - but they were on none of the write DTOs, so they were settable only by raw SQL.
// They were added to the WithActor create/update DTOs (the back-office authoring path) and set on the
// tracked entity in PointsOfServicesAppService.Extended.cs.
//
// These fields live in hand-written .Extended / WithActor DTOs, exactly the kind ABP Suite regenerates.
// This test fails the moment a regeneration drops them, which is how the defect would silently return -
// the field would vanish from the DTO and the back office would go back to SQL-only without an error.
// It also pins that the READ DTO carries them, so what was written can be read back.
// ---------------------------------------------------------------------------------------------------

using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.PointsOfServices
{
    public class PdvPrintSettingsContractTests
    {
        /// <summary>
        /// The WithActor CREATE DTO - the back office's PDV authoring path - must carry both fields,
        /// and PrintMode must be the strongly-typed enum, not an int, so an invalid value cannot be set.
        /// </summary>
        [Fact]
        public void WithActorCreateDto_CarriesThePrintSettings()
        {
            var t = typeof(PointsOfServiceWithActorCreateDto);

            t.GetProperty(nameof(PointsOfServiceWithActorCreateDto.PrintMode))!
                .PropertyType.ShouldBe(typeof(ReceiptPrintMode));
            t.GetProperty(nameof(PointsOfServiceWithActorCreateDto.PrintReceiptTypes))!
                .PropertyType.ShouldBe(typeof(string));
        }

        /// <summary>
        /// The WithActor UPDATE DTO must carry them too - the defect is on both writes, not only create.
        /// </summary>
        [Fact]
        public void WithActorUpdateDto_CarriesThePrintSettings()
        {
            var t = typeof(PointsOfServiceWithActorUpdateDto);

            t.GetProperty(nameof(PointsOfServiceWithActorUpdateDto.PrintMode))!
                .PropertyType.ShouldBe(typeof(ReceiptPrintMode));
            t.GetProperty(nameof(PointsOfServiceWithActorUpdateDto.PrintReceiptTypes))!
                .PropertyType.ShouldBe(typeof(string));
        }

        /// <summary>
        /// The READ DTO must carry them so a written value can be read back and shown - a write path
        /// with no matching read is only half a feature.
        /// </summary>
        [Fact]
        public void ReadDto_CarriesThePrintSettings()
        {
            var t = typeof(PointsOfServiceDto);

            t.GetProperty(nameof(PointsOfServiceDto.PrintMode))!
                .PropertyType.ShouldBe(typeof(ReceiptPrintMode));
            t.GetProperty(nameof(PointsOfServiceDto.PrintReceiptTypes))!
                .PropertyType.ShouldBe(typeof(string));
        }

        /// <summary>
        /// The enum contract itself: SystemCaisse is 0 (the default a blank PDV gets) and DirectFromTpe
        /// is 1. Pinned because the terminal and the Fatourati request map on these exact numbers.
        /// </summary>
        [Fact]
        public void TheEnumValues_AreTheOnesTheTerminalAndFatouratiExpect()
        {
            ((int)ReceiptPrintMode.SystemCaisse).ShouldBe(0);
            ((int)ReceiptPrintMode.DirectFromTpe).ShouldBe(1);
        }
    }
}
