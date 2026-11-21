// ---------------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.4 / the TpeConfigurationDto payload produced by
// TerminalConfigurationAppService.GetTpeConfigurationAsync.
//
// These tests describe behaviour that ALREADY EXISTS on this branch and are expected to be GREEN.
// A failure means either (a) a REAL REGRESSION, or (b) a DELIBERATE change that must be reviewed and
// deliberately re-baselined here. Do NOT "fix" production to turn one of these green.
//
// Several assertions below pin behaviour that is arguably WRONG. Each is marked "CONCERN"; they are
// recorded as-is because that is what a golden master is for.
//
// Covers B11-B14, B17-B23, B25-B28, B30-B35, B40, B41, B42.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Enums;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TpeConfigurationPayloadCharacterizationTests
    {
        private static async Task<TpeConfigurationDto> GetAsync(
            Action<CMIBills.MerchantConfiguration.Entities.Views.TerminalConfigurationView>? mutate = null)
        {
            var view = TpeFixtures.GoldenView();
            mutate?.Invoke(view);

            var harness = new TpeHarness().WithRepositoryRow(view);
            return await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
        }

        // =========================================================================================
        // B11 — unknown terminal id.
        // =========================================================================================

        // RE-BASELINED by D16. Was Characterization_UnknownTerminalId_ThrowsUserFriendlyExceptionEchoingTheId,
        // which pinned the CONCERN it recorded: a coded-less UserFriendlyException, reported by ABP as
        // HTTP 403, whose message echoed the caller's own id back. Both halves are now fixed; the 403
        // and the echoed id are asserted GONE.
        [Fact]
        public async Task UnknownTerminalId_IsA404WithNoIdInTheMessage()
        {
            var harness = new TpeHarness().WithRepositoryRow(null);

            var ex = await Should.ThrowAsync<UserFriendlyException>(
                () => harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId));

            // The requested id is no longer reflected back to the caller.
            ex.Message.ShouldNotContain(TpeFixtures.TerminalId.ToString());
            ex.Message.ShouldBe("Terminal not found.");

            // Carries the code the module maps to 404, so ABP's default 403-for-any-IBusinessException
            // no longer applies (the mapping itself is asserted in TpeConfigurationDefectFixTests).
            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.TerminalNotFound);
            ex.ShouldBeAssignableTo<IBusinessException>();

            harness.Store.ShouldBeEmpty();
            harness.SetCalls().ShouldBeEmpty();
        }

        // =========================================================================================
        // B12 — response envelope.
        // =========================================================================================

        [Fact]
        public async Task Characterization_Envelope_StatusMessageAndMetadata()
        {
            var before = DateTime.UtcNow.AddSeconds(-1);
            var dto = await GetAsync();
            var after = DateTime.UtcNow.AddSeconds(1);

            dto.Status.ShouldBe("success");
            dto.Message.ShouldBe("Configuration TPE récupérée avec succès");

            dto.Metadata.ApiVersion.ShouldBe("1.1.0");
            dto.Metadata.ResponseTimestamp.Kind.ShouldBe(DateTimeKind.Utc);
            dto.Metadata.ResponseTimestamp.ShouldBeInRange(before, after);

            Regex.IsMatch(dto.Metadata.RequestId, @"^REQ_\d{8}_\d{6}_[0-9a-f]{8}$")
                .ShouldBeTrue($"RequestId was '{dto.Metadata.RequestId}'");
        }

        [Fact]
        public async Task Characterization_RequestId_IsRegeneratedOnEveryCall()
        {
            var harness = new TpeHarness().WithRepositoryRow(TpeFixtures.GoldenView());

            var first = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
            var second = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            first.Metadata.RequestId.ShouldNotBe(second.Metadata.RequestId);
        }

        // =========================================================================================
        // B13 — TpeInfo is a straight pass-through, except Status which is lowercased.
        // =========================================================================================

        [Fact]
        public async Task Characterization_TpeInfo_IsPassThroughExceptStatusWhichIsLowercased()
        {
            var dto = await GetAsync();
            var info = dto.Data.TpeInfo;

            // NOTE: TerminalId is the EXTERNAL id from the view, not the route Guid.
            info.TerminalId.ShouldBe("TPE-0001");
            info.SerialNumber.ShouldBe("SN-123");
            info.MacAddress.ShouldBe("AA:BB:CC:DD:EE:FF");
            info.Model.ShouldBe("PAX A920");
            info.FirmwareVersion.ShouldBe("1.4.2");
            info.LastConfigUpdate.ShouldBe(TpeFixtures.LastConfigUpdate);
            info.Status.ShouldBe("actif");
            info.ExtractiveModeActive.ShouldBeTrue();
            info.DeclarativeModeActive.ShouldBeFalse();
        }

        [Fact]
        public async Task Characterization_TpeInfoStatus_NullViewStatusStaysNull()
        {
            var dto = await GetAsync(v => v.TerminalStatus = null);

            dto.Data.TpeInfo.Status.ShouldBeNull();
        }

        // =========================================================================================
        // B14 — MerchantAffiliation: 4 mapped fields, AffiliationDate always null,
        //       MerchantActorId never exposed.
        // =========================================================================================

        [Fact]
        public async Task Characterization_MerchantAffiliation_FourFieldsOnly_AffiliationDateAlwaysNull()
        {
            var dto = await GetAsync();
            var affiliation = dto.Data.TpeInfo.MerchantAffiliation;

            affiliation.MerchantId.ShouldBe("OP-001");
            affiliation.MerchantName.ShouldBe("Operateur Un");
            affiliation.PdvId.ShouldBe("PDV-01");
            affiliation.PdvName.ShouldBe("Agence Centre");

            // Never assigned anywhere in the codebase.
            affiliation.AffiliationDate.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_MerchantActorId_IsReadByEfButDroppedByTheMapper()
        {
            typeof(MerchantAffiliationDto)
                .GetProperties()
                .Select(p => p.Name)
                .OrderBy(n => n)
                // SoftPosMerchantCode added 2026-09-14: the acquirer-issued code a PDV accepts
                // SoftPOS under, null when it does not. Server to device only - it is composed into
                // this payload and never read back off a request.
                .ShouldBe(new[] { "AffiliationDate", "MerchantId", "MerchantName", "PdvId", "PdvName", "SoftPosMerchantCode" });

            var dto = await GetAsync();

            JsonSerializer.Serialize(dto.Data).ShouldNotContain("merchant_actor_id");

            // The view row carried MerchantActorId, but it appears nowhere under tpe_info.
            JsonSerializer.Serialize(dto.Data.TpeInfo)
                .ShouldNotContain(TpeFixtures.OperatorActorId.ToString(), Case.Insensitive);

            // NOTE: the same operator guid DOES reach the wire elsewhere — as creditor_config.creditor_id,
            // which the view sources from CreditorThemes."CreditorId" (== the operator ActorId).
            dto.Data.CreditorConfig.CreditorId.ShouldBe(TpeFixtures.OperatorActorId.ToString());
        }

        // =========================================================================================
        // B16 (C# half) — a broken merchant chain degrades to nulls / zeroes, not to an error
        //                 ... except that the all-null creditor_theme_data then trips B30.
        // =========================================================================================

        [Fact]
        public async Task Characterization_BrokenMerchantChain_DegradesToNulls_WhenCreditorThemeIsAbsentFromTheBlob()
        {
            var view = TpeFixtures.BrokenChainView();
            // Isolate the merchant-chain degradation from B30's creditor-theme explosion.
            view.CreditorThemeData = TpeFixtures.MinimalCreditorThemeJson;

            var harness = new TpeHarness().WithRepositoryRow(view);
            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            var affiliation = dto.Data.TpeInfo.MerchantAffiliation;
            affiliation.MerchantId.ShouldBeNull();
            affiliation.MerchantName.ShouldBeNull();
            affiliation.PdvId.ShouldBeNull();
            affiliation.PdvName.ShouldBeNull();

            dto.Data.PushConfiguration.NtfyConfig.ServerUrl.ShouldBeNull();
            dto.Data.PushConfiguration.NtfyConfig.Topic.ShouldBeNull();

            // print_mode is a non-nullable CLR enum with HasConversion<int>(), so a NULL column lands on 0.
            dto.Data.PrintingConfig.PrintMode.ShouldBe(ReceiptPrintMode.SystemCaisse);
            ((int)dto.Data.PrintingConfig.PrintMode).ShouldBe(0);
            dto.Data.PrintingConfig.PrintReceiptTypes.ShouldBeNull();

            dto.Data.PaymentMethods.EnabledMethods.ShouldBeEmpty();
            dto.Data.PaymentModes.EnabledModes.ShouldBeEmpty();
        }

        // =========================================================================================
        // B17 — PushConfiguration.PushModeActive and the two mode flags are pass-throughs of the view.
        // =========================================================================================

        [Theory]
        [InlineData(true, true, false)]
        [InlineData(false, false, true)]
        [InlineData(true, false, true)]
        [InlineData(false, true, false)]
        public async Task Characterization_ModeFlags_ArePassedThroughFromTheViewVerbatim(
            bool push, bool extractive, bool declarative)
        {
            var dto = await GetAsync(v =>
            {
                v.TerminalPushModeActive = push;
                v.TerminalExtractiveModeActive = extractive;
                v.TerminalDeclarativeModeActive = declarative;
            });

            dto.Data.PushConfiguration.PushModeActive.ShouldBe(push);
            dto.Data.TpeInfo.ExtractiveModeActive.ShouldBe(extractive);
            dto.Data.TpeInfo.DeclarativeModeActive.ShouldBe(declarative);
        }

        // =========================================================================================
        // B18 / B19 — NtfyConfig.
        // =========================================================================================

        [Fact]
        public async Task Characterization_NtfyConfig_ServerUrlIsTheFullUri_TopicIsTheTerminalActorId()
        {
            var dto = await GetAsync();
            var ntfy = dto.Data.PushConfiguration.NtfyConfig;

            ntfy.Topic.ShouldBe(TpeFixtures.TerminalId.ToString());
            ntfy.ServerUrl.ShouldBe($"https://ntfy.cmibills.ma/{TpeFixtures.TerminalId}");

            // The ServerUrl already ends with the topic segment (row creation does
            // NtfyUri = $"{ntfyBaseUrl}/{actorId}"; UserId = actorId.ToString()).
            ntfy.ServerUrl!.EndsWith("/" + ntfy.Topic, StringComparison.Ordinal).ShouldBeTrue();

            // Never assigned by the mapper.
            ntfy.AccessToken.ShouldBeNull();
            ntfy.Priority.ShouldBe(0);
        }

        [Fact]
        public async Task Characterization_NtfyConfig_MissingSettingsRowYieldsNulls_ButPushModeStaysActive()
        {
            var dto = await GetAsync(v =>
            {
                v.NtfyServerUrl = null;
                v.NtfyTopic = null;
                v.TerminalPushModeActive = true;
            });

            // CONCERN (recorded, not fixed): a push-enabled terminal can be handed a null ntfy topic.
            dto.Data.PushConfiguration.PushModeActive.ShouldBeTrue();
            dto.Data.PushConfiguration.NtfyConfig.ServerUrl.ShouldBeNull();
            dto.Data.PushConfiguration.NtfyConfig.Topic.ShouldBeNull();
        }

        // =========================================================================================
        // B20 — PushSettings and PushRules are never assigned.
        // =========================================================================================

        [Fact]
        public async Task Characterization_PushSettingsAndPushRules_AreAlwaysNull()
        {
            var dto = await GetAsync();

            dto.Data.PushConfiguration.PushSettings.ShouldBeNull();
            dto.Data.PushConfiguration.PushRules.ShouldBeNull();
        }

        // =========================================================================================
        // B21 — PaymentMethods.EnabledMethods per-element projection.
        // =========================================================================================

        [Fact]
        public async Task Characterization_EnabledMethods_PerElementProjection()
        {
            var dto = await GetAsync();

            dto.Data.PaymentMethods.EnabledMethods.Count.ShouldBe(1);
            var method = dto.Data.PaymentMethods.EnabledMethods[0];

            method.MethodId.ShouldBe("CASH");                 // view: PaymentMethods."Code"
            method.MethodName.ShouldBe("Espèces");            // view: PaymentMethods."Name"
            method.MethodType.ShouldBe("Cash payment");       // view: PaymentMethods."Description" (NOT a type enum)
            method.IsActive.ShouldBeTrue();
            method.Priority.ShouldBe(1);
            method.SupportedPaymentFlowsRaw.ShouldBe(6);
            method.SupportedPayments.ShouldBe(new[] { "Declarative", "Extractive" });

            var configuration = method.Configuration.ShouldBeOfType<JsonElement>();
            configuration.GetRawText().ShouldBe("{\"a\":1}");
        }

        // =========================================================================================
        // B22 / B23 — RE-BASELINED by D13.
        //
        // These two pinned the SILENT FLEET-WIDE DATA LOSS they recorded: PaymentMethodDto.Limits binds
        // the JSON key "limits" and .Commission binds "commission", but the view emits min_amount /
        // max_amount / transaction_fee / limits_override. Neither key bound, every "?? default" fired,
        // and every terminal in the fleet enforced 0.5 / 50000 / fee 0 instead of its configured values.
        // The view's flat keys are now bound (TerminalPaymentMethodRow), so both tests assert the REAL
        // numbers the same golden row has always carried.
        // =========================================================================================

        [Fact]
        public async Task Limits_ComeFromTheFlatKeysTheViewActuallyEmits()
        {
            var dto = await GetAsync();
            var limits = dto.Data.PaymentMethods.EnabledMethods[0].Limits;

            // The view row says min_amount 10.0 / max_amount 900.0 / limits_override null — and that is
            // now what the terminal is told, not 0.5 / 50000.
            limits.MinAmount.ShouldBe(10.0m);
            limits.MaxAmount.ShouldBe(900.0m);
            limits.DailyLimit.ShouldBeNull();     // the view emits no daily/monthly limit at all
            limits.MonthlyLimit.ShouldBeNull();

            // The outbound DTO alone still cannot read the view's shape — which is exactly why the
            // service reads it through TerminalPaymentMethodRow instead.
            var raw = JsonSerializer.Deserialize<List<PaymentMethodDto>>(TpeFixtures.PaymentMethodsJson)!;
            raw[0].Limits.ShouldBeNull();
        }

        [Fact]
        public async Task Commission_CarriesTheViewsEffectiveTransactionFee()
        {
            var dto = await GetAsync();
            var commission = dto.Data.PaymentMethods.EnabledMethods[0].Commission;

            // The view row says transaction_fee 1.5 — COALESCE(FeesOverride, TransactionFee), already
            // resolved in SQL. It is a money amount, so it lands on fixed_fee.
            commission.FixedFee.ShouldBe(1.5m);

            // Still 0: no table in this system stores a commission RATE, so there is nothing to bind.
            commission.Percentage.ShouldBe(0m);

            var raw = JsonSerializer.Deserialize<List<PaymentMethodDto>>(TpeFixtures.PaymentMethodsJson)!;
            raw[0].Commission.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_Limits_AreHonouredOnlyIfTheBlobUsesTheLimitsKey()
        {
            // Proves the defaults are a KEY-NAME mismatch, not a hard-coded constant: feed the key the
            // DTO actually binds and the values do come through.
            var dto = await GetAsync(v => v.PaymentMethodsData =
                """
                [{"method_id":"CASH","priority":1,"is_active":true,
                  "limits":{"min_amount":7.25,"max_amount":123.5,"daily_limit":1000,"monthly_limit":20000},
                  "commission":{"percentage":2.5,"fixed_fee":1.25}}]
                """);

            var method = dto.Data.PaymentMethods.EnabledMethods[0];
            method.Limits.MinAmount.ShouldBe(7.25m);
            method.Limits.MaxAmount.ShouldBe(123.5m);
            method.Limits.DailyLimit.ShouldBe(1000m);
            method.Limits.MonthlyLimit.ShouldBe(20000m);
            method.Commission.Percentage.ShouldBe(2.5m);
            method.Commission.FixedFee.ShouldBe(1.25m);
        }

        // =========================================================================================
        // B25 — DefaultMethod and MethodSelectionRules.
        // =========================================================================================

        [Fact]
        public async Task Characterization_DefaultMethod_IsTheFirstMethodInViewOrder()
        {
            var dto = await GetAsync(v => v.PaymentMethodsData = TpeFixtures.TwoPaymentMethodsJson);

            dto.Data.PaymentMethods.EnabledMethods.Select(m => m.MethodId).ShouldBe(new[] { "CASH", "CARD" });
            dto.Data.PaymentMethods.DefaultMethod.ShouldBe("CASH");
            dto.Data.PaymentMethods.DefaultMethod
                .ShouldBe(dto.Data.PaymentMethods.EnabledMethods[0].MethodId);
        }

        [Fact]
        public async Task Characterization_MethodSelectionRules_AreHardCodedConstants()
        {
            var dto = await GetAsync();
            var rules = dto.Data.PaymentMethods.MethodSelectionRules;

            rules.AutoSelectSingleMethod.ShouldBeTrue();
            rules.ShowMethodsIfMultiple.ShouldBeTrue();
            rules.AllowMethodSwitching.ShouldBeTrue();
        }

        // =========================================================================================
        // B26 — empty / missing payment_methods_data yields an EMPTY list, not null.
        // =========================================================================================

        [Theory]
        [InlineData("[]")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Characterization_EmptyPaymentMethodsData_YieldsEmptyListAndNullDefaultMethod(string? blob)
        {
            var dto = await GetAsync(v => v.PaymentMethodsData = blob);

            dto.Data.PaymentMethods.EnabledMethods.ShouldNotBeNull();
            dto.Data.PaymentMethods.EnabledMethods.ShouldBeEmpty();
            dto.Data.PaymentMethods.DefaultMethod.ShouldBeNull();
        }

        // =========================================================================================
        // B27 (C# half) — the mapper does NOT filter on is_active; it copies the flag verbatim.
        //                 Every element being IsActive == true is guaranteed by the VIEW's
        //                 `pm."IsActive" = true` join (pinned in the golden-master tests), not here.
        // =========================================================================================

        [Fact]
        public async Task Characterization_MethodIsActiveFlag_IsCopiedVerbatim_TheMapperDoesNotFilter()
        {
            var dto = await GetAsync(v => v.PaymentMethodsData =
                """
                [{"method_id":"CASH","method_name":"Espèces","is_active":true,"priority":1},
                 {"method_id":"DEAD","method_name":"Inactif","is_active":false,"priority":2}]
                """);

            dto.Data.PaymentMethods.EnabledMethods
                .Select(m => (m.MethodId, m.IsActive))
                .ShouldBe(new[] { ("CASH", true), ("DEAD", false) });
        }

        // =========================================================================================
        // B28 — PaymentModes.EnabledModes is the deserialised list verbatim, in the view's order.
        // =========================================================================================

        [Fact]
        public async Task Characterization_EnabledModes_AreTheDeserialisedListVerbatim_OrderedByModeCode()
        {
            var dto = await GetAsync(v => v.PaymentModesData =
                """
                [{"mode_id":2,"mode_code":"DECLARATIVE","mode_name":"Déclaratif","mode_description":"Saisie manuelle","auth_requirement":3},
                 {"mode_id":1,"mode_code":"EXTRACTIVE","mode_name":"Extractif","mode_description":"Lecture facture","auth_requirement":null}]
                """);

            var modes = dto.Data.PaymentModes.EnabledModes;
            modes.Count.ShouldBe(2);

            modes[0].ModeId.ShouldBe(2);
            modes[0].ModeCode.ShouldBe("DECLARATIVE");
            modes[0].ModeName.ShouldBe("Déclaratif");
            modes[0].ModeDescription.ShouldBe("Saisie manuelle");
            modes[0].AuthRequirement.ShouldBe(3);

            modes[1].ModeId.ShouldBe(1);
            modes[1].ModeCode.ShouldBe("EXTRACTIVE");
            modes[1].AuthRequirement.ShouldBeNull();

            // jsonb_agg(... ORDER BY payment_mode_code) => alphabetical by code.
            modes.Select(m => m.ModeCode).ShouldBe(modes.Select(m => m.ModeCode).OrderBy(c => c, StringComparer.Ordinal));
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Characterization_EmptyPaymentModesData_YieldsEmptyList(string? blob)
        {
            var dto = await GetAsync(v => v.PaymentModesData = blob);

            dto.Data.PaymentModes.EnabledModes.ShouldNotBeNull();
            dto.Data.PaymentModes.EnabledModes.ShouldBeEmpty();
        }

        // =========================================================================================
        // B30 — RE-BASELINED by D14.
        //
        // This pinned a BLOCKER: a terminal whose operator has no CreditorThemes row could not boot.
        // The view's jsonb_build_object always returns an OBJECT, never SQL NULL, so an unmatched LEFT
        // JOIN yields {"id": null, ..., "is_active": null}; CreditorThemeDto.Id was a non-nullable Guid
        // and IsActive a non-nullable bool, System.Text.Json threw, and the endpoint 500'd. Both are
        // nullable now, so the same object degrades to the default theme.
        // =========================================================================================

        [Fact]
        public async Task OperatorWithoutCreditorTheme_ServesTheDefaultTheme_InsteadOf500ing()
        {
            var harness = new TpeHarness()
                .WithRepositoryRow(TpeFixtures.BrokenChainView());

            var dto = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);

            dto.Status.ShouldBe("success");

            var creditor = dto.Data.CreditorConfig;
            creditor.CreditorId.ShouldBeNull();      // there is genuinely no theme — reported as absent
            creditor.LogoUrl.ShouldBeNull();

            // The four sub-objects are PRESENT and empty, not null: a TPE reading
            // brand_colors.primary_color gets a null colour, not a null object to dereference.
            creditor.BrandColors.ShouldNotBeNull();
            creditor.BrandColors.PrimaryColor.ShouldBeNull();
            creditor.Typography.ShouldNotBeNull();
            creditor.UiElements.ShouldNotBeNull();
            creditor.DisplayPreferences.ShouldNotBeNull();

            // Nothing else about the terminal is affected — it boots and can trade.
            dto.Data.TpeInfo.TerminalId.ShouldBe("TPE-0001");
        }

        // =========================================================================================
        // B31 — CreditorName / CreditorShortName are STRUCTURALLY always null.
        // =========================================================================================

        [Fact]
        public async Task Characterization_CreditorConfig_NameAndShortNameAreAlwaysNull()
        {
            var dto = await GetAsync();
            var creditor = dto.Data.CreditorConfig;

            creditor.CreditorId.ShouldBe(TpeFixtures.OperatorActorId.ToString());
            creditor.LogoUrl.ShouldBe("https://cdn.cmibills.ma/logo.png");

            // CONCERN (recorded, not fixed): CreditorThemes HAS these columns, but the view's
            // jsonb_build_object never emits creditor_name / creditor_short_name.
            creditor.CreditorName.ShouldBeNull();
            creditor.CreditorShortName.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_CreditorConfig_BrandColoursAndTypographyArePassedThrough()
        {
            var dto = await GetAsync();
            var creditor = dto.Data.CreditorConfig;

            creditor.BrandColors.PrimaryColor.ShouldBe("#004B8D");
            creditor.BrandColors.SecondaryColor.ShouldBe("#00A0DF");
            creditor.BrandColors.AccentColor.ShouldBe("#F5A623");
            creditor.BrandColors.BackgroundColor.ShouldBe("#FFFFFF");
            creditor.BrandColors.SurfaceColor.ShouldBe("#F7F7F7");
            creditor.BrandColors.TextColor.ShouldBe("#111111");
            creditor.BrandColors.TextSecondaryColor.ShouldBe("#666666");
            creditor.BrandColors.BorderColor.ShouldBe("#DDDDDD");
            creditor.BrandColors.SuccessColor.ShouldBe("#2E7D32");
            creditor.BrandColors.WarningColor.ShouldBe("#ED6C02");
            creditor.BrandColors.ErrorColor.ShouldBe("#D32F2F");
            creditor.BrandColors.InfoColor.ShouldBe("#0288D1");

            creditor.Typography.FontFamilyPrimary.ShouldBe("Roboto");
            creditor.Typography.FontFamilySecondary.ShouldBe("Open Sans");
            creditor.Typography.FontSizeTitle.ShouldBe(24);
            creditor.Typography.FontSizeSubtitle.ShouldBe(18);
            creditor.Typography.FontSizeBody.ShouldBe(14);
            creditor.Typography.FontSizeCaption.ShouldBe(12);
            creditor.Typography.FontWeightBold.ShouldBe(700);
            creditor.Typography.FontWeightMedium.ShouldBe(500);
            creditor.Typography.FontWeightRegular.ShouldBe(400);
            creditor.Typography.LineHeightTitle.ShouldBe(1.25d);
            creditor.Typography.LineHeightBody.ShouldBe(1.5d);

            creditor.UiElements.ButtonRadius.ShouldBe(8);
            creditor.UiElements.CardRadius.ShouldBe(12);
            creditor.UiElements.BorderWidth.ShouldBe(1);
            creditor.UiElements.ShadowElevation.ShouldBe("medium");
            creditor.UiElements.AnimationDuration.ShouldBe(250);
            creditor.UiElements.FocusRingColor.ShouldBe("#00A0DF");

            creditor.DisplayPreferences.ShowLogoOnScreen.ShouldBeTrue();
            creditor.DisplayPreferences.ShowLogoOnTicket.ShouldBeFalse();
            creditor.DisplayPreferences.LogoPosition.ShouldBe("center");
            creditor.DisplayPreferences.LogoSize.ShouldBe("large");
            creditor.DisplayPreferences.ThemeMode.ShouldBe("light");
            creditor.DisplayPreferences.CompactLayout.ShouldBeTrue();
            creditor.DisplayPreferences.ShowCreditorName.ShouldBeFalse();
            creditor.DisplayPreferences.ShowAmountHighlight.ShouldBeTrue();
            creditor.DisplayPreferences.EnableAnimations.ShouldBeFalse();
            creditor.DisplayPreferences.PaymentButtonStyle.ShouldBe("rounded");
        }

        // =========================================================================================
        // B32 — null-coalescing defaults for a partially-populated theme.
        // =========================================================================================

        [Fact]
        public async Task Characterization_CreditorConfig_NullCoalescingDefaultsForAPartiallyPopulatedTheme()
        {
            var dto = await GetAsync(v => v.CreditorThemeData = TpeFixtures.MinimalCreditorThemeJson);
            var creditor = dto.Data.CreditorConfig;

            creditor.Typography.FontSizeTitle.ShouldBe(0);
            creditor.Typography.FontSizeSubtitle.ShouldBe(0);
            creditor.Typography.FontSizeBody.ShouldBe(0);
            creditor.Typography.FontSizeCaption.ShouldBe(0);
            creditor.Typography.FontWeightBold.ShouldBe(0);
            creditor.Typography.FontWeightMedium.ShouldBe(0);
            creditor.Typography.FontWeightRegular.ShouldBe(0);
            creditor.Typography.LineHeightTitle.ShouldBe(0d);
            creditor.Typography.LineHeightBody.ShouldBe(0d);

            // Strings and font families are passed through unchanged (they may be null).
            creditor.Typography.FontFamilyPrimary.ShouldBeNull();
            creditor.Typography.FontFamilySecondary.ShouldBeNull();
            creditor.BrandColors.PrimaryColor.ShouldBeNull();

            creditor.UiElements.ButtonRadius.ShouldBe(0);
            creditor.UiElements.CardRadius.ShouldBe(0);
            creditor.UiElements.BorderWidth.ShouldBe(0);
            creditor.UiElements.AnimationDuration.ShouldBe(0);
            // Empty string, NOT null.
            creditor.UiElements.ShadowElevation.ShouldBe("");
            creditor.UiElements.FocusRingColor.ShouldBe("");

            creditor.DisplayPreferences.ShowLogoOnScreen.ShouldBeTrue();
            creditor.DisplayPreferences.ShowLogoOnTicket.ShouldBeTrue();
            creditor.DisplayPreferences.ShowCreditorName.ShouldBeTrue();
            creditor.DisplayPreferences.ShowAmountHighlight.ShouldBeTrue();
            creditor.DisplayPreferences.EnableAnimations.ShouldBeTrue();
            creditor.DisplayPreferences.CompactLayout.ShouldBeFalse();
            creditor.DisplayPreferences.LogoPosition.ShouldBe("");
            creditor.DisplayPreferences.LogoSize.ShouldBe("");
            creditor.DisplayPreferences.ThemeMode.ShouldBe("");
            creditor.DisplayPreferences.PaymentButtonStyle.ShouldBe("");
        }

        // =========================================================================================
        // B33 — RE-BASELINED by D14. This pinned the old `new CreditorConfigDto()` branch, whose
        //       sub-objects were NULL. That branch is gone: every "no usable theme" input — no blob,
        //       an unparseable blob, or the view's all-null object — now produces ONE shape, the
        //       default theme, so the payload never carries a null sub-object for a TPE to dereference.
        // =========================================================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("{oops")]
        public async Task AnyUnusableCreditorThemeBlob_ProducesTheSameDefaultTheme(string? blob)
        {
            var dto = await GetAsync(v => v.CreditorThemeData = blob);
            var creditor = dto.Data.CreditorConfig;

            creditor.CreditorId.ShouldBeNull();
            creditor.CreditorName.ShouldBeNull();
            creditor.CreditorShortName.ShouldBeNull();
            creditor.LogoUrl.ShouldBeNull();

            // Present and empty, not null.
            creditor.BrandColors.ShouldNotBeNull();
            creditor.BrandColors.PrimaryColor.ShouldBeNull();
            creditor.Typography.ShouldNotBeNull();
            creditor.UiElements.ShouldNotBeNull();
            creditor.UiElements.ShadowElevation.ShouldBe("");
            creditor.DisplayPreferences.ShouldNotBeNull();
            creditor.DisplayPreferences.ShowLogoOnScreen.ShouldBeTrue();
        }

        [Fact]
        public async Task TheDefaultThemeIsIdenticalWhicheverWayTheThemeIsMissing()
        {
            // The four inputs above and the view's real all-null object must not disagree: a terminal
            // with no theme row gets the same payload however the absence reached the mapper.
            var fromMissingBlob = await GetAsync(v => v.CreditorThemeData = null);
            var fromMalformedBlob = await GetAsync(v => v.CreditorThemeData = "{oops");
            var fromAllNullObject = await GetAsync(v => v.CreditorThemeData = TpeFixtures.AllNullCreditorThemeJson);

            var a = JsonSerializer.Serialize(fromMissingBlob.Data.CreditorConfig);
            var b = JsonSerializer.Serialize(fromMalformedBlob.Data.CreditorConfig);
            var c = JsonSerializer.Serialize(fromAllNullObject.Data.CreditorConfig);

            b.ShouldBe(a);
            c.ShouldBe(a);
        }

        // =========================================================================================
        // B34 — PrintingConfig: five hard-coded constants + two view-driven fields.
        // =========================================================================================

        [Fact]
        public async Task Characterization_PrintingConfig_FiveConstantsPlusTwoViewDrivenFields()
        {
            var dto = await GetAsync();
            var printing = dto.Data.PrintingConfig;

            printing.TicketTemplate.ShouldBe("default");
            printing.LogoEnabled.ShouldBeTrue();
            printing.MerchantInfoDisplay.ShouldBeTrue();
            printing.QrCodeOnTicket.ShouldBeTrue();
            printing.DuplicateSupport.ShouldBeTrue();

            printing.PrintMode.ShouldBe(ReceiptPrintMode.DirectFromTpe);
            ((int)printing.PrintMode).ShouldBe(1);
            printing.PrintReceiptTypes.ShouldBe("CLIENT,MERCHANT");
        }

        // =========================================================================================
        // B35 — SecurityConfig / NetworkConfig / Compliance / Maintenance are static stubs.
        // =========================================================================================

        [Fact]
        public async Task Characterization_SecurityNetworkComplianceMaintenance_AreStaticStubs()
        {
            var before = DateTime.UtcNow.AddSeconds(-2);
            var dto = await GetAsync();
            var after = DateTime.UtcNow.AddSeconds(2);

            var security = dto.Data.SecurityConfig;
            security.Authentication.Method.ShouldBe("cryptographic_challenge");
            security.Authentication.KeyRotationEnabled.ShouldBeTrue();
            security.Authentication.LastKeyRotation!.Value
                .ShouldBeInRange(before.AddDays(-10), after.AddDays(-10));
            security.Authentication.NextKeyRotation!.Value
                .ShouldBeInRange(before.AddDays(80), after.AddDays(80));

            security.Encryption.Algorithm.ShouldBe("AES-256");
            security.Encryption.KeyLength.ShouldBe(256);
            security.Encryption.TlsVersion.ShouldBe("1.3");

            security.SessionManagement.SessionTimeout.ShouldBe(3600);
            security.SessionManagement.MaxConcurrentSessions.ShouldBe(1);
            security.SessionManagement.AutoLogout.ShouldBeTrue();

            var network = dto.Data.NetworkConfig;
            network.PrimaryEndpoint.ShouldBe("https://api.cmibills.ma/v1");
            network.BackupEndpoint.ShouldBe("https://api-backup.cmibills.ma/v1");
            network.HeartbeatInterval.ShouldBe(300);
            network.ConnectionTimeout.ShouldBe(30);
            network.RetryAttempts.ShouldBe(3);

            var compliance = dto.Data.Compliance;
            compliance.PciDssCompliant.ShouldBeTrue();
            compliance.EmvCompliant.ShouldBeTrue();
            compliance.LocalRegulations.ShouldBe(new[] { "Bank Al-Maghrib", "CMI" });
            compliance.LastComplianceCheck!.Value.ShouldBeInRange(before.AddDays(-5), after.AddDays(-5));

            var maintenance = dto.Data.Maintenance;
            maintenance.AutoUpdateEnabled.ShouldBeTrue();
            maintenance.UpdateChannel.ShouldBe("stable");
            maintenance.LastUpdateCheck!.Value.ShouldBeInRange(before.AddHours(-12), after.AddHours(-12));
            maintenance.NextUpdateCheck!.Value.ShouldBeInRange(before.AddHours(12), after.AddHours(12));
            maintenance.MaintenanceWindow.StartTime.ShouldBe("02:00");
            maintenance.MaintenanceWindow.EndTime.ShouldBe("04:00");
            maintenance.MaintenanceWindow.Timezone.ShouldBe("Africa/Casablanca");
        }

        // =========================================================================================
        // B40 — cache miss and cache hit produce an IDENTICAL Data payload but a DIFFERENT Metadata.
        // =========================================================================================

        [Fact]
        public async Task Characterization_CacheMissAndCacheHit_ProduceAnIdenticalDataPayload()
        {
            var row = TpeFixtures.GoldenView();
            var harness = new TpeHarness().WithRepositoryRow(row);

            var cold = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
            harness.RepositoryCallCount().ShouldBe(1);

            var warm = await harness.Service.GetTpeConfigurationAsync(TpeFixtures.TerminalId);
            harness.RepositoryCallCount().ShouldBe(1); // served from cache

            cold.Status.ShouldBe(warm.Status);
            cold.Message.ShouldBe(warm.Message);
            StableDataJson(cold).ShouldBe(StableDataJson(warm));

            // ... but the metadata block is regenerated on every call.
            cold.Metadata.RequestId.ShouldNotBe(warm.Metadata.RequestId);
        }

        /// <summary>
        /// The seven UtcNow-derived fields move on every call and must never be asserted for equality
        /// across two reads: Metadata.ResponseTimestamp, Metadata.RequestId,
        /// SecurityConfig.Authentication.Last/NextKeyRotation, Compliance.LastComplianceCheck and
        /// Maintenance.Last/NextUpdateCheck. Metadata lives outside Data; the other five are nulled here.
        /// </summary>
        private static string StableDataJson(TpeConfigurationDto dto)
        {
            var data = dto.Data;
            data.SecurityConfig.Authentication.LastKeyRotation = null;
            data.SecurityConfig.Authentication.NextKeyRotation = null;
            data.Compliance.LastComplianceCheck = null;
            data.Maintenance.LastUpdateCheck = null;
            data.Maintenance.NextUpdateCheck = null;
            return JsonSerializer.Serialize(data);
        }

        // =========================================================================================
        // B41 — RE-BASELINED by D15. The two aggregate blobs used to fail ASYMMETRICALLY when they
        //       deserialised to null: payment_methods_data == "null" took the whole request down with
        //       an ArgumentNullException out of Enumerable.Select, while payment_modes_data == "null"
        //       quietly shipped `enabled_modes: null` to the TPE. Both now degrade to an EMPTY LIST,
        //       matching what "" and null have always produced for the same fields.
        // =========================================================================================

        [Fact]
        public async Task PaymentMethodsDataLiteralNull_DegradesToAnEmptyList()
        {
            var dto = await GetAsync(v => v.PaymentMethodsData = "null");

            dto.Status.ShouldBe("success");
            dto.Data.PaymentMethods.EnabledMethods.ShouldNotBeNull();
            dto.Data.PaymentMethods.EnabledMethods.ShouldBeEmpty();
            dto.Data.PaymentMethods.DefaultMethod.ShouldBeNull();
        }

        [Fact]
        public async Task PaymentModesDataLiteralNull_DegradesToAnEmptyList()
        {
            var dto = await GetAsync(v => v.PaymentModesData = "null");

            dto.Status.ShouldBe("success");
            dto.Data.PaymentModes.ShouldNotBeNull();
            dto.Data.PaymentModes.EnabledModes.ShouldNotBeNull();
            dto.Data.PaymentModes.EnabledModes.ShouldBeEmpty();
        }

        // =========================================================================================
        // B42 — RE-BASELINED by D15. Malformed or whitespace JSON in any of the three blobs used to
        //       throw JsonException UNCAUGHT -> 500, while ConditionalAuthEnforcer, parsing the SAME
        //       payment_modes_data from the SAME view, caught it and degraded. The config read is no
        //       longer less resilient than the auth gate that depends on it: one bad blob costs its own
        //       section and nothing else. ("" and null were already guarded; whitespace was not.)
        // =========================================================================================

        [Theory]
        [InlineData("methods", " ")]
        [InlineData("methods", "{oops")]
        [InlineData("modes", " ")]
        [InlineData("modes", "{oops")]
        [InlineData("creditor", " ")]
        [InlineData("creditor", "{oops")]
        public async Task MalformedOrWhitespaceBlob_CostsOnlyItsOwnSection(string blobName, string blob)
        {
            var dto = await GetAsync(v =>
            {
                switch (blobName)
                {
                    case "methods": v.PaymentMethodsData = blob; break;
                    case "modes": v.PaymentModesData = blob; break;
                    default: v.CreditorThemeData = blob; break;
                }
            });

            dto.Status.ShouldBe("success");

            // The damaged section is empty...
            switch (blobName)
            {
                case "methods":
                    dto.Data.PaymentMethods.EnabledMethods.ShouldBeEmpty();
                    break;
                case "modes":
                    dto.Data.PaymentModes.EnabledModes.ShouldBeEmpty();
                    break;
                default:
                    dto.Data.CreditorConfig.CreditorId.ShouldBeNull();
                    dto.Data.CreditorConfig.BrandColors.ShouldNotBeNull();
                    break;
            }

            // ...and the two intact sections still carry the golden row's real values.
            if (blobName != "methods")
            {
                dto.Data.PaymentMethods.EnabledMethods.Single().MethodId.ShouldBe("CASH");
                dto.Data.PaymentMethods.EnabledMethods.Single().Limits.MaxAmount.ShouldBe(900.0m);
            }

            if (blobName != "modes")
            {
                dto.Data.PaymentModes.EnabledModes.Select(m => m.ModeCode)
                    .ShouldBe(new[] { "EXTRACTIVE", "TPE_PUSH" });
            }

            if (blobName != "creditor")
            {
                dto.Data.CreditorConfig.LogoUrl.ShouldBe("https://cdn.cmibills.ma/logo.png");
            }
        }

        private static CMIBills.MerchantConfiguration.Entities.Views.TerminalConfigurationView Mutated(
            Action<CMIBills.MerchantConfiguration.Entities.Views.TerminalConfigurationView> mutate)
        {
            var view = TpeFixtures.GoldenView();
            mutate(view);
            return view;
        }
    }
}
