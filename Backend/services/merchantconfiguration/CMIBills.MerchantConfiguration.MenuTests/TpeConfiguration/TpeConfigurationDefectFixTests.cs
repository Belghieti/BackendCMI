// ---------------------------------------------------------------------------------------------------
// REGRESSION TESTS for the pre-existing defects D13-D16 fixed in TerminalConfigurationAppService.
//
// Unlike the S0.4 files next door, these are NOT characterization tests: each one FAILS on the code as
// it stood before the fix. They pin the behaviour the fixes introduced, not the behaviour they replaced.
//
//   D13  the TPE receives the limits and fee the database actually holds, not 0.5 / 50000 / 0
//   D14  a terminal whose operator has no CreditorThemes row boots on the default theme
//   D15  a malformed blob costs its own section, never the request
//   D16  an unknown terminal is a 404 carrying no id, not a 403 echoing one
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using Shouldly;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TpeConfigurationDefectFixTests
    {
        private static async Task<TpeConfigurationDto> GetAsync(
            Action<CMIBills.MerchantConfiguration.Entities.Views.TerminalConfigurationView>? mutate = null)
        {
            var view = TpeFixtures.GoldenView();
            mutate?.Invoke(view);

            return await new TpeHarness()
                .WithRepositoryRow(view)
                .Service
                .GetTpeConfigurationAsync(TpeFixtures.TerminalId);
        }

        private static PaymentMethodDto FirstMethodOf(string paymentMethodsJson)
        {
            return GetAsync(v => v.PaymentMethodsData = paymentMethodsJson)
                .GetAwaiter().GetResult()
                .Data.PaymentMethods.EnabledMethods.Single();
        }

        /// <summary>One CASH method, in the view's exact flat shape, with a configurable limits_override.</summary>
        private static string MethodWithOverride(string limitsOverrideJsonValue) =>
            $$"""
            [{"method_id":"CASH","method_name":"Espèces","method_type":"Cash payment","is_active":true,
              "priority":1,"configuration":null,"min_amount":10.0,"max_amount":900.0,
              "transaction_fee":1.5,"supported_payment_flows":6,
              "limits_override":{{limitsOverrideJsonValue}}}]
            """;

        // =========================================================================================
        // D13 — the flat keys the view emits reach the terminal.
        // =========================================================================================

        [Fact]
        public async Task D13_EveryMethodCarriesItsOwnCatalogueLimitsAndFee_NotOneSharedDefault()
        {
            // Two methods with DIFFERENT limits and fees. Before the fix both collapsed onto the same
            // 0.5 / 50000 / 0, which is what made the loss fleet-wide and invisible.
            var dto = await GetAsync(v => v.PaymentMethodsData = TpeFixtures.TwoPaymentMethodsJson);

            var cash = dto.Data.PaymentMethods.EnabledMethods.Single(m => m.MethodId == "CASH");
            var card = dto.Data.PaymentMethods.EnabledMethods.Single(m => m.MethodId == "CARD");

            cash.Limits.MinAmount.ShouldBe(10.0m);
            cash.Limits.MaxAmount.ShouldBe(900.0m);
            cash.Commission.FixedFee.ShouldBe(1.5m);

            card.Limits.MinAmount.ShouldBe(1.0m);
            card.Limits.MaxAmount.ShouldBe(100.0m);
            card.Commission.FixedFee.ShouldBe(0.9m);

            // The two rows must stay distinguishable — a shared default would make them equal.
            cash.Limits.MaxAmount.ShouldNotBe(card.Limits.MaxAmount);
            cash.Commission.FixedFee.ShouldNotBe(card.Commission.FixedFee);
        }

        [Fact]
        public void D13_LimitsOverride_BeatsTheCatalogueValues()
        {
            // THE precedence decision: ActorPaymentMethods."LimitsOverride" is the per-actor override and
            // wins over PaymentMethods."MinAmount"/"MaxAmount", mirroring the precedence the view itself
            // already applies to the sibling column (transaction_fee = COALESCE(FeesOverride, ...)).
            var method = FirstMethodOf(MethodWithOverride(
                "\"{\\\"min_amount\\\": 25.0, \\\"max_amount\\\": 300.0, \\\"daily_limit\\\": 5000.0}\""));

            method.Limits.MinAmount.ShouldBe(25.0m);    // catalogue said 10.0
            method.Limits.MaxAmount.ShouldBe(300.0m);   // catalogue said 900.0
            method.Limits.DailyLimit.ShouldBe(5000.0m); // the catalogue has no daily limit at all
        }

        [Fact]
        public void D13_APartialLimitsOverride_LeavesTheOtherCatalogueValueStanding()
        {
            var method = FirstMethodOf(MethodWithOverride("\"{\\\"max_amount\\\": 200.0}\""));

            method.Limits.MaxAmount.ShouldBe(200.0m);   // overridden
            method.Limits.MinAmount.ShouldBe(10.0m);    // catalogue floor survives
        }

        /// <summary>
        /// D13. A contradictory pair is not served.
        ///
        /// <para>
        /// The floor and the ceiling walk their own resolution chains, so a per-field override can
        /// lower the ceiling below the catalogue floor. <c>{"max_amount": 5}</c> over a catalogue floor
        /// of 10 would otherwise be served, with a 200 and no warning, as
        /// <c>min 10 / max 5</c> — a terminal told to accept nothing. Before D13 this was unreachable
        /// because both values were constants; per-field precedence is what makes it reachable from
        /// ordinary back-office configuration.
        /// </para>
        /// </summary>
        [Fact]
        public void D13_AnOverrideThatPutsTheCeilingUnderTheFloor_FallsBackToTheCatalogueRange()
        {
            var method = FirstMethodOf(MethodWithOverride("\"{\\\"max_amount\\\": 5.0}\""));

            // The catalogue pair stands, rather than min 10 / max 5.
            method.Limits.MinAmount.ShouldBe(10.0m);
            method.Limits.MaxAmount.ShouldBe(900.0m);
        }

        /// <summary>
        /// A zero ceiling UNDER A NON-ZERO FLOOR is the same failure wearing a different hat: the pair
        /// contradicts itself, so the catalogue range stands.
        ///
        /// <para>
        /// Contrast <see cref="D13_ZeroIsARealLimit_NotAMissingOne"/>, where an all-zero pair is the
        /// operator's explicit configuration and is served as-is. Zero is only refused when the rest of
        /// the pair disagrees with it.
        /// </para>
        /// </summary>
        [Fact]
        public void D13_AZeroCeilingUnderANonZeroFloor_FallsBackToTheCatalogueRange()
        {
            var method = FirstMethodOf(MethodWithOverride("\"{\\\"max_amount\\\": 0}\""));

            method.Limits.MinAmount.ShouldBe(10.0m);
            method.Limits.MaxAmount.ShouldBe(900.0m);
        }

        /// <summary>
        /// And the guard is narrow: a method configured to transact ONE fixed amount is legitimate and
        /// must survive untouched. Only <c>max &lt; min</c> is refused.
        /// </summary>
        [Fact]
        public void D13_AFixedAmountMethod_WhereTheFloorEqualsTheCeiling_IsLeftAlone()
        {
            var method = FirstMethodOf(MethodWithOverride(
                "\"{\\\"min_amount\\\": 50.0, \\\"max_amount\\\": 50.0}\""));

            method.Limits.MinAmount.ShouldBe(50.0m);
            method.Limits.MaxAmount.ShouldBe(50.0m);
        }

        [Fact]
        public void D13_AnEmbeddedObjectLimitsOverrideIsReadToo()
        {
            // The column is text today, so the view wraps it as a JSON string; read an embedded object
            // as well, so re-typing the column as jsonb cannot silently drop every override.
            var method = FirstMethodOf(MethodWithOverride("{\"min_amount\": 3.5, \"max_amount\": 42.0}"));

            method.Limits.MinAmount.ShouldBe(3.5m);
            method.Limits.MaxAmount.ShouldBe(42.0m);
        }

        [Theory]
        [InlineData("null")]                       // no override configured — the normal case
        [InlineData("\"\"")]                       // empty string in the text column
        [InlineData("\"   \"")]                    // whitespace
        [InlineData("\"not json at all\"")]        // free text someone typed into the column
        [InlineData("\"[1,2,3]\"")]                // valid JSON, wrong shape
        [InlineData("\"{\\\"ceiling\\\": 99}\"")]  // an object with no recognised field
        [InlineData("42")]                         // a bare scalar
        public void D13_AnUnusableLimitsOverrideIsIgnored_TheCatalogueLimitsStand(string overrideValue)
        {
            // An override that cannot be read must neither 500 the terminal nor silently move a limit.
            var method = FirstMethodOf(MethodWithOverride(overrideValue));

            method.Limits.MinAmount.ShouldBe(10.0m);
            method.Limits.MaxAmount.ShouldBe(900.0m);
            method.Commission.FixedFee.ShouldBe(1.5m);
        }

        [Fact]
        public void D13_TheHardCodedFloorAppliesOnlyWhenTheRowSaysNothingAboutLimits()
        {
            // A blob carrying no limit information at all still lands on the historical constants, so a
            // producer that never emitted them keeps behaving as before.
            var method = FirstMethodOf("""[{"method_id":"CASH","priority":1,"is_active":true}]""");

            method.Limits.MinAmount.ShouldBe(0.5m);
            method.Limits.MaxAmount.ShouldBe(50000m);
            method.Commission.FixedFee.ShouldBe(0m);
        }

        [Fact]
        public async Task D13_ZeroIsARealLimit_NotAMissingOne()
        {
            // min_amount 0 is a configured value; treating it as "unset" would raise the floor to 0.5
            // and refuse payments the operator deliberately allowed.
            var dto = await GetAsync(v => v.PaymentMethodsData =
                """
                [{"method_id":"CASH","priority":1,"is_active":true,
                  "min_amount":0,"max_amount":0,"transaction_fee":0,"limits_override":null}]
                """);

            var method = dto.Data.PaymentMethods.EnabledMethods.Single();
            method.Limits.MinAmount.ShouldBe(0m);
            method.Limits.MaxAmount.ShouldBe(0m);
        }

        // =========================================================================================
        // D14 — a missing CreditorThemes row no longer 500s.
        // =========================================================================================

        [Fact]
        public async Task D14_TheViewsAllNullThemeObjectDoesNotThrow()
        {
            // jsonb_build_object always builds an object, so an unmatched LEFT JOIN arrives as an object
            // of nulls — the exact blob that used to throw on CreditorThemeDto.Id.
            var dto = await GetAsync(v => v.CreditorThemeData = TpeFixtures.AllNullCreditorThemeJson);

            dto.Status.ShouldBe("success");
            dto.Data.CreditorConfig.BrandColors.ShouldNotBeNull();
            dto.Data.CreditorConfig.DisplayPreferences.ShowLogoOnScreen.ShouldBeTrue();
        }

        [Fact]
        public async Task D14_ARealThemeIsStillPassedThroughUntouched()
        {
            // The degradation must not have flattened the populated path.
            var dto = await GetAsync();

            dto.Data.CreditorConfig.LogoUrl.ShouldBe("https://cdn.cmibills.ma/logo.png");
            dto.Data.CreditorConfig.BrandColors.PrimaryColor.ShouldBe("#004B8D");
            dto.Data.CreditorConfig.Typography.FontSizeTitle.ShouldBe(24);
            dto.Data.CreditorConfig.DisplayPreferences.ShowLogoOnTicket.ShouldBeFalse();
        }

        // =========================================================================================
        // D15 — one bad blob does not take the request down.
        // =========================================================================================

        [Fact]
        public async Task D15_AllThreeBlobsDegradeTheSameWay_WhateverIsWrongWithThem()
        {
            foreach (var bad in new[] { "null", " ", "{oops", "\t\n" })
            {
                var methods = await GetAsync(v => v.PaymentMethodsData = bad);
                methods.Data.PaymentMethods.EnabledMethods.ShouldBeEmpty($"methods blob {bad}");

                var modes = await GetAsync(v => v.PaymentModesData = bad);
                modes.Data.PaymentModes.EnabledModes.ShouldBeEmpty($"modes blob {bad}");

                var theme = await GetAsync(v => v.CreditorThemeData = bad);
                theme.Data.CreditorConfig.BrandColors.ShouldNotBeNull($"theme blob {bad}");
                theme.Data.CreditorConfig.CreditorId.ShouldBeNull($"theme blob {bad}");
            }
        }

        [Fact]
        public async Task D15_AllThreeBlobsBadAtOnce_StillServesTheTerminalItsIdentityAndPushConfig()
        {
            // The worst case: every aggregate is unreadable. The terminal must still learn who it is and
            // where to listen, which is what it needs to come up at all.
            var dto = await GetAsync(v =>
            {
                v.PaymentMethodsData = "{oops";
                v.PaymentModesData = "null";
                v.CreditorThemeData = " ";
            });

            dto.Status.ShouldBe("success");
            dto.Data.TpeInfo.SerialNumber.ShouldBe("SN-123");
            dto.Data.TpeInfo.MerchantAffiliation.PdvId.ShouldBe("PDV-01");
            dto.Data.PushConfiguration.NtfyConfig.Topic.ShouldBe(TpeFixtures.TerminalId.ToString());
            dto.Data.PaymentMethods.EnabledMethods.ShouldBeEmpty();
            dto.Data.PaymentModes.EnabledModes.ShouldBeEmpty();
        }

        // =========================================================================================
        // D16 — the not-found status and message.
        // =========================================================================================

        [Fact]
        public void D16_TheNotFoundCodeIsMappedTo404()
        {
            // The refusal carries a code; this is the mapping that turns it into 404 instead of ABP's
            // default 403 for any IBusinessException.
            var options = new AbpExceptionHttpStatusCodeOptions();
            MerchantConfigurationHttpStatusCodes.Apply(options);

            options.ErrorCodeToHttpStatusCodeMappings[MerchantConfigurationDomainErrorCodes.TerminalNotFound]
                .ShouldBe(HttpStatusCode.NotFound);

            // The two mappings that were already there must not have moved.
            options.ErrorCodeToHttpStatusCodeMappings[MerchantConfigurationDomainErrorCodes.AuthRequirementNotSatisfied]
                .ShouldBe(HttpStatusCode.Unauthorized);
            options.ErrorCodeToHttpStatusCodeMappings[MerchantConfigurationDomainErrorCodes.TerminalIsHost]
                .ShouldBe(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task D16_NoRequestedIdAppearsAnywhereInTheRefusal()
        {
            var unknown = Guid.Parse("5b1faaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
            var harness = new TpeHarness().WithRepositoryRow(null, unknown);

            var ex = await Should.ThrowAsync<UserFriendlyException>(
                () => harness.Service.GetTpeConfigurationAsync(unknown));

            ex.Message.ShouldNotContain(unknown.ToString());
            ex.Details.ShouldBeNull();
            ex.Data.Count.ShouldBe(0);
            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.TerminalNotFound);
        }
    }
}
