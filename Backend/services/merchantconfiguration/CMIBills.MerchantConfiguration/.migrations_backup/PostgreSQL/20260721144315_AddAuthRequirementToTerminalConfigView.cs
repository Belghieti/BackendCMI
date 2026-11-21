using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddAuthRequirementToTerminalConfigView : Migration
    {
        // NOTE: vw_terminal_configuration2 is a keyless DB view (TerminalConfigurationView) that is
        // excluded from the EF model (SetIsTableExcludedFromMigrations(true)) and was historically
        // provisioned out-of-band. This migration brings it under migration management and extends
        // its per-mode payment_modes_data aggregate with the resolved auth_requirement, sourced from
        // the Payment service's ActorPaymentModes.AuthRequirement column (same physical PostgreSQL
        // database, public schema). It requires the Payment migration
        // AddActorPaymentModeAuthRequirement (adds ActorPaymentModes."AuthRequirement") to have run
        // first. Only the contents of the payment_modes_data jsonb object change, so the view's output
        // column list is unchanged and CREATE OR REPLACE VIEW is valid.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
"""
CREATE OR REPLACE VIEW vw_terminal_configuration2 AS
 WITH terminal_modes_winning_actor AS (
         SELECT t_1."Id" AS terminal_id,
            COALESCE(
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentModes" apm
                      WHERE apm."ActorId" = t_1."ActorId" AND apm."ActorType" = 3 AND apm."IsEnabled" = true)) THEN t_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentModes" apm
                      WHERE apm."ActorId" = pos_1."ActorId" AND apm."ActorType" = 2 AND apm."IsEnabled" = true)) THEN pos_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentModes" apm
                      WHERE apm."ActorId" = op_1."ActorId" AND apm."ActorType" = 1 AND apm."IsEnabled" = true)) THEN op_1."ActorId"
                    ELSE NULL::uuid
                END) AS winning_actor_id
           FROM "Terminals" t_1
             LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId" = pos_1."ActorId"
             LEFT JOIN "Operators" op_1 ON pos_1."ParentActorId" = op_1."ActorId"
        ), terminal_modes AS (
         SELECT tw.terminal_id,
            pm."Id" AS payment_mode_id,
            pm."Code" AS payment_mode_code,
            pm."Name" AS payment_mode_name,
            pm."Description" AS payment_mode_description,
            apm."AuthRequirement" AS payment_mode_auth_requirement
           FROM terminal_modes_winning_actor tw
             JOIN "ActorPaymentModes" apm ON apm."ActorId" = tw.winning_actor_id AND apm."IsEnabled" = true
             JOIN "PaymentModes" pm ON pm."Id" = apm."PaymentModeId"
          WHERE tw.winning_actor_id IS NOT NULL
        ), terminal_modes_agg AS (
         SELECT terminal_modes.terminal_id,
            jsonb_agg(jsonb_build_object('mode_id', terminal_modes.payment_mode_id, 'mode_code', terminal_modes.payment_mode_code, 'mode_name', terminal_modes.payment_mode_name, 'mode_description', terminal_modes.payment_mode_description, 'auth_requirement', terminal_modes.payment_mode_auth_requirement) ORDER BY terminal_modes.payment_mode_code) AS payment_modes_json
           FROM terminal_modes
          GROUP BY terminal_modes.terminal_id
        ), terminal_methods_winning_actor AS (
         SELECT t_1."Id" AS terminal_id,
            COALESCE(
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentMethods" apm
                      WHERE apm."ActorId" = t_1."ActorId" AND apm."IsEnabled" = true)) THEN t_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentMethods" apm
                      WHERE apm."ActorId" = pos_1."ActorId" AND apm."IsEnabled" = true)) THEN pos_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentMethods" apm
                      WHERE apm."ActorId" = op_1."ActorId" AND apm."IsEnabled" = true)) THEN op_1."ActorId"
                    ELSE NULL::uuid
                END) AS winning_actor_id
           FROM "Terminals" t_1
             LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId" = pos_1."ActorId"
             LEFT JOIN "Operators" op_1 ON pos_1."ParentActorId" = op_1."ActorId"
        ), terminal_methods AS (
         SELECT DISTINCT ON (tw.terminal_id, pm."Code") tw.terminal_id,
            apm."Configuration" AS configuration,
            COALESCE(apm."FeesOverride", pm."TransactionFee") AS effective_fee,
            apm."LimitsOverride" AS limits_override,
            apm."SupportedPaymentFlows" AS supported_payment_flows,
            pm."Code",
            pm."Name",
            pm."Description",
            pm."Priority",
            pm."MinAmount",
            pm."MaxAmount"
           FROM terminal_methods_winning_actor tw
             JOIN "ActorPaymentMethods" apm ON apm."ActorId" = tw.winning_actor_id AND apm."IsEnabled" = true
             JOIN "PaymentMethods" pm ON pm."Id" = apm."PaymentMethodId"
          WHERE tw.winning_actor_id IS NOT NULL
        ), terminal_methods_agg AS (
         SELECT terminal_methods.terminal_id,
            jsonb_agg(jsonb_build_object('method_id', terminal_methods."Code", 'method_name', terminal_methods."Name", 'method_type', terminal_methods."Description", 'is_active', true, 'priority', terminal_methods."Priority", 'configuration',
                CASE
                    WHEN terminal_methods.configuration ~~ '{%}'::text OR terminal_methods.configuration ~~ '[%]'::text THEN terminal_methods.configuration::jsonb
                    ELSE NULL::jsonb
                END, 'min_amount', terminal_methods."MinAmount", 'max_amount', terminal_methods."MaxAmount", 'transaction_fee', terminal_methods.effective_fee, 'supported_payment_flows', terminal_methods.supported_payment_flows, 'limits_override', terminal_methods.limits_override) ORDER BY terminal_methods."Priority") AS payment_methods_json
           FROM terminal_methods
          GROUP BY terminal_methods.terminal_id
        )
 SELECT t."Id" AS terminal_internal_id,
    t."ExternalTerminalId" AS terminal_external_id,
    t."SerialNumber" AS terminal_serial_number,
    t."MacAddress" AS terminal_mac_address,
    tm."ModelName" AS terminal_model,
    tos."Version" AS terminal_firmware_version,
    t."LastModificationTime" AS terminal_last_config_update,
    ts."Label" AS terminal_status,
    (EXISTS ( SELECT 1
           FROM terminal_modes tm2
          WHERE tm2.terminal_id = t."Id" AND tm2.payment_mode_code = 'TPE_PUSH'::text)) AS terminal_push_mode_active,
    (EXISTS ( SELECT 1
           FROM terminal_modes tm2
          WHERE tm2.terminal_id = t."Id" AND tm2.payment_mode_code = 'EXTRACTIVE'::text)) AS terminal_extractive_mode_active,
    (EXISTS ( SELECT 1
           FROM terminal_modes tm2
          WHERE tm2.terminal_id = t."Id" AND tm2.payment_mode_code = 'DECLARATIVE'::text)) AS terminal_declarative_mode_active,
    merchant_actor."Code" AS merchant_id,
    merchant_actor."Name" AS merchant_name,
    op."ActorId" AS merchant_actor_id,
    pdv_actor."Code" AS pdv_id,
    pdv_actor."Name" AS pdv_name,
    pos."PrintMode" AS print_mode,
    pos."PrintReceiptTypes" AS print_receipt_types,
    uns."NtfyUri" AS ntfy_server_url,
    uns."UserId" AS ntfy_topic,
    COALESCE(tpm.payment_methods_json, '[]'::jsonb) AS payment_methods_data,
    COALESCE(tmodes.payment_modes_json, '[]'::jsonb) AS payment_modes_data,
    jsonb_build_object('id', ct."Id", 'logo_url', ct."LogoUrl", 'is_active', ct."IsActive", 'logo_size', ct."LogoSize", 'info_color', ct."InfoColor", 'text_color', ct."TextColor", 'theme_mode', ct."ThemeMode", 'card_radius', ct."CardRadius", 'creditor_id', ct."CreditorId", 'error_color', ct."ErrorColor", 'accent_color', ct."AccentColor", 'border_color', ct."BorderColor", 'border_width', ct."BorderWidth", 'button_radius', ct."ButtonRadius", 'font_size_body', ct."FontSizeBody", 'logo_position', ct."LogoPosition", 'primary_color', ct."PrimaryColor", 'success_color', ct."SuccessColor", 'surface_color', ct."SurfaceColor", 'warning_color', ct."WarningColor", 'compact_layout', ct."CompactLayout", 'font_size_title', ct."FontSizeTitle", 'focus_ring_color', ct."FocusRingColor", 'font_weight_bold', ct."FontWeightBold", 'line_height_body', ct."LineHeightBody", 'secondary_color', ct."SecondaryColor", 'background_color', ct."BackgroundColor", 'font_size_caption', ct."FontSizeCaption", 'line_height_title', ct."LineHeightTitle", 'shadow_elevation', ct."ShadowElevation", 'enable_animations', ct."EnableAnimations", 'font_size_subtitle', ct."FontSizeSubtitle", 'font_weight_medium', ct."FontWeightMedium", 'show_creditor_name', ct."ShowCreditorName", 'show_logo_on_screen', ct."ShowLogoOnScreen", 'show_logo_on_ticket', ct."ShowLogoOnTicket", 'animation_duration', ct."AnimationDuration", 'font_family_primary', ct."FontFamilyPrimary", 'font_weight_regular', ct."FontWeightRegular", 'payment_button_style', ct."PaymentButtonStyle", 'text_secondary_color', ct."TextSecondaryColor", 'font_family_secondary', ct."FontFamilySecondary", 'show_amount_highlight', ct."ShowAmountHighlight") AS creditor_theme_data
   FROM "Terminals" t
     LEFT JOIN "TerminalModels" tm ON t."TerminalModelId" = tm."Id"
     LEFT JOIN "TerminalOperatingSystems" tos ON t."TerminalOsId" = tos."Id"
     LEFT JOIN "TerminalStatuses" ts ON t."TerminalStatusId" = ts."Id"
     LEFT JOIN "PointsOfServices" pos ON t."PdvId" = pos."ActorId"
     LEFT JOIN "Actors" pdv_actor ON pos."ActorId" = pdv_actor."Id"
     LEFT JOIN "Operators" op ON pos."ParentActorId" = op."ActorId"
     LEFT JOIN "Actors" merchant_actor ON op."ActorId" = merchant_actor."Id"
     LEFT JOIN "CreditorThemes" ct ON ct."CreditorId"::text = op."ActorId"::text
     LEFT JOIN "UserNotificationSettings" uns ON t."ActorId"::character varying::text = uns."UserId"::text
     LEFT JOIN terminal_methods_agg tpm ON t."Id" = tpm.terminal_id
     LEFT JOIN terminal_modes_agg tmodes ON t."Id" = tmodes.terminal_id;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore the previous definition without auth_requirement in payment_modes_data.
            migrationBuilder.Sql(
"""
CREATE OR REPLACE VIEW vw_terminal_configuration2 AS
 WITH terminal_modes_winning_actor AS (
         SELECT t_1."Id" AS terminal_id,
            COALESCE(
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentModes" apm
                      WHERE apm."ActorId" = t_1."ActorId" AND apm."ActorType" = 3 AND apm."IsEnabled" = true)) THEN t_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentModes" apm
                      WHERE apm."ActorId" = pos_1."ActorId" AND apm."ActorType" = 2 AND apm."IsEnabled" = true)) THEN pos_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentModes" apm
                      WHERE apm."ActorId" = op_1."ActorId" AND apm."ActorType" = 1 AND apm."IsEnabled" = true)) THEN op_1."ActorId"
                    ELSE NULL::uuid
                END) AS winning_actor_id
           FROM "Terminals" t_1
             LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId" = pos_1."ActorId"
             LEFT JOIN "Operators" op_1 ON pos_1."ParentActorId" = op_1."ActorId"
        ), terminal_modes AS (
         SELECT tw.terminal_id,
            pm."Id" AS payment_mode_id,
            pm."Code" AS payment_mode_code,
            pm."Name" AS payment_mode_name,
            pm."Description" AS payment_mode_description
           FROM terminal_modes_winning_actor tw
             JOIN "ActorPaymentModes" apm ON apm."ActorId" = tw.winning_actor_id AND apm."IsEnabled" = true
             JOIN "PaymentModes" pm ON pm."Id" = apm."PaymentModeId"
          WHERE tw.winning_actor_id IS NOT NULL
        ), terminal_modes_agg AS (
         SELECT terminal_modes.terminal_id,
            jsonb_agg(jsonb_build_object('mode_id', terminal_modes.payment_mode_id, 'mode_code', terminal_modes.payment_mode_code, 'mode_name', terminal_modes.payment_mode_name, 'mode_description', terminal_modes.payment_mode_description) ORDER BY terminal_modes.payment_mode_code) AS payment_modes_json
           FROM terminal_modes
          GROUP BY terminal_modes.terminal_id
        ), terminal_methods_winning_actor AS (
         SELECT t_1."Id" AS terminal_id,
            COALESCE(
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentMethods" apm
                      WHERE apm."ActorId" = t_1."ActorId" AND apm."IsEnabled" = true)) THEN t_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentMethods" apm
                      WHERE apm."ActorId" = pos_1."ActorId" AND apm."IsEnabled" = true)) THEN pos_1."ActorId"
                    ELSE NULL::uuid
                END,
                CASE
                    WHEN (EXISTS ( SELECT 1
                       FROM "ActorPaymentMethods" apm
                      WHERE apm."ActorId" = op_1."ActorId" AND apm."IsEnabled" = true)) THEN op_1."ActorId"
                    ELSE NULL::uuid
                END) AS winning_actor_id
           FROM "Terminals" t_1
             LEFT JOIN "PointsOfServices" pos_1 ON t_1."PdvId" = pos_1."ActorId"
             LEFT JOIN "Operators" op_1 ON pos_1."ParentActorId" = op_1."ActorId"
        ), terminal_methods AS (
         SELECT DISTINCT ON (tw.terminal_id, pm."Code") tw.terminal_id,
            apm."Configuration" AS configuration,
            COALESCE(apm."FeesOverride", pm."TransactionFee") AS effective_fee,
            apm."LimitsOverride" AS limits_override,
            apm."SupportedPaymentFlows" AS supported_payment_flows,
            pm."Code",
            pm."Name",
            pm."Description",
            pm."Priority",
            pm."MinAmount",
            pm."MaxAmount"
           FROM terminal_methods_winning_actor tw
             JOIN "ActorPaymentMethods" apm ON apm."ActorId" = tw.winning_actor_id AND apm."IsEnabled" = true
             JOIN "PaymentMethods" pm ON pm."Id" = apm."PaymentMethodId"
          WHERE tw.winning_actor_id IS NOT NULL
        ), terminal_methods_agg AS (
         SELECT terminal_methods.terminal_id,
            jsonb_agg(jsonb_build_object('method_id', terminal_methods."Code", 'method_name', terminal_methods."Name", 'method_type', terminal_methods."Description", 'is_active', true, 'priority', terminal_methods."Priority", 'configuration',
                CASE
                    WHEN terminal_methods.configuration ~~ '{%}'::text OR terminal_methods.configuration ~~ '[%]'::text THEN terminal_methods.configuration::jsonb
                    ELSE NULL::jsonb
                END, 'min_amount', terminal_methods."MinAmount", 'max_amount', terminal_methods."MaxAmount", 'transaction_fee', terminal_methods.effective_fee, 'supported_payment_flows', terminal_methods.supported_payment_flows, 'limits_override', terminal_methods.limits_override) ORDER BY terminal_methods."Priority") AS payment_methods_json
           FROM terminal_methods
          GROUP BY terminal_methods.terminal_id
        )
 SELECT t."Id" AS terminal_internal_id,
    t."ExternalTerminalId" AS terminal_external_id,
    t."SerialNumber" AS terminal_serial_number,
    t."MacAddress" AS terminal_mac_address,
    tm."ModelName" AS terminal_model,
    tos."Version" AS terminal_firmware_version,
    t."LastModificationTime" AS terminal_last_config_update,
    ts."Label" AS terminal_status,
    (EXISTS ( SELECT 1
           FROM terminal_modes tm2
          WHERE tm2.terminal_id = t."Id" AND tm2.payment_mode_code = 'TPE_PUSH'::text)) AS terminal_push_mode_active,
    (EXISTS ( SELECT 1
           FROM terminal_modes tm2
          WHERE tm2.terminal_id = t."Id" AND tm2.payment_mode_code = 'EXTRACTIVE'::text)) AS terminal_extractive_mode_active,
    (EXISTS ( SELECT 1
           FROM terminal_modes tm2
          WHERE tm2.terminal_id = t."Id" AND tm2.payment_mode_code = 'DECLARATIVE'::text)) AS terminal_declarative_mode_active,
    merchant_actor."Code" AS merchant_id,
    merchant_actor."Name" AS merchant_name,
    op."ActorId" AS merchant_actor_id,
    pdv_actor."Code" AS pdv_id,
    pdv_actor."Name" AS pdv_name,
    pos."PrintMode" AS print_mode,
    pos."PrintReceiptTypes" AS print_receipt_types,
    uns."NtfyUri" AS ntfy_server_url,
    uns."UserId" AS ntfy_topic,
    COALESCE(tpm.payment_methods_json, '[]'::jsonb) AS payment_methods_data,
    COALESCE(tmodes.payment_modes_json, '[]'::jsonb) AS payment_modes_data,
    jsonb_build_object('id', ct."Id", 'logo_url', ct."LogoUrl", 'is_active', ct."IsActive", 'logo_size', ct."LogoSize", 'info_color', ct."InfoColor", 'text_color', ct."TextColor", 'theme_mode', ct."ThemeMode", 'card_radius', ct."CardRadius", 'creditor_id', ct."CreditorId", 'error_color', ct."ErrorColor", 'accent_color', ct."AccentColor", 'border_color', ct."BorderColor", 'border_width', ct."BorderWidth", 'button_radius', ct."ButtonRadius", 'font_size_body', ct."FontSizeBody", 'logo_position', ct."LogoPosition", 'primary_color', ct."PrimaryColor", 'success_color', ct."SuccessColor", 'surface_color', ct."SurfaceColor", 'warning_color', ct."WarningColor", 'compact_layout', ct."CompactLayout", 'font_size_title', ct."FontSizeTitle", 'focus_ring_color', ct."FocusRingColor", 'font_weight_bold', ct."FontWeightBold", 'line_height_body', ct."LineHeightBody", 'secondary_color', ct."SecondaryColor", 'background_color', ct."BackgroundColor", 'font_size_caption', ct."FontSizeCaption", 'line_height_title', ct."LineHeightTitle", 'shadow_elevation', ct."ShadowElevation", 'enable_animations', ct."EnableAnimations", 'font_size_subtitle', ct."FontSizeSubtitle", 'font_weight_medium', ct."FontWeightMedium", 'show_creditor_name', ct."ShowCreditorName", 'show_logo_on_screen', ct."ShowLogoOnScreen", 'show_logo_on_ticket', ct."ShowLogoOnTicket", 'animation_duration', ct."AnimationDuration", 'font_family_primary', ct."FontFamilyPrimary", 'font_weight_regular', ct."FontWeightRegular", 'payment_button_style', ct."PaymentButtonStyle", 'text_secondary_color', ct."TextSecondaryColor", 'font_family_secondary', ct."FontFamilySecondary", 'show_amount_highlight', ct."ShowAmountHighlight") AS creditor_theme_data
   FROM "Terminals" t
     LEFT JOIN "TerminalModels" tm ON t."TerminalModelId" = tm."Id"
     LEFT JOIN "TerminalOperatingSystems" tos ON t."TerminalOsId" = tos."Id"
     LEFT JOIN "TerminalStatuses" ts ON t."TerminalStatusId" = ts."Id"
     LEFT JOIN "PointsOfServices" pos ON t."PdvId" = pos."ActorId"
     LEFT JOIN "Actors" pdv_actor ON pos."ActorId" = pdv_actor."Id"
     LEFT JOIN "Operators" op ON pos."ParentActorId" = op."ActorId"
     LEFT JOIN "Actors" merchant_actor ON op."ActorId" = merchant_actor."Id"
     LEFT JOIN "CreditorThemes" ct ON ct."CreditorId"::text = op."ActorId"::text
     LEFT JOIN "UserNotificationSettings" uns ON t."ActorId"::character varying::text = uns."UserId"::text
     LEFT JOIN terminal_methods_agg tpm ON t."Id" = tpm.terminal_id
     LEFT JOIN terminal_modes_agg tmodes ON t."Id" = tmodes.terminal_id;
""");
        }
    }
}
