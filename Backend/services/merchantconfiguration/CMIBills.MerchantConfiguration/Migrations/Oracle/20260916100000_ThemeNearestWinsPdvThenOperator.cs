using CMIBills.MerchantConfiguration.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <summary>
    /// ORACLE twin of the dev migration of the same id. A terminal's theme resolves NEAREST-WINS: the
    /// PDV's own theme if it has one, otherwise its operator's. The view joined the theme on the
    /// operator only.
    ///
    /// <para>
    /// <b>Only the theme join changes.</b> The <c>JSON_OBJECT(... ct."col" ...)</c> that builds
    /// <c>creditor_theme_data</c> is untouched. The direct
    /// <c>LEFT JOIN "CreditorThemes" ct ON ct."CreditorId" = LOWER(REGEXP_REPLACE(RAWTOHEX(op."ActorId")…))</c>
    /// becomes an <c>OUTER APPLY</c> (Oracle 12c+) that selects the single nearest row - the PDV actor's
    /// guid first, the operator actor's second, <c>FETCH FIRST 1 ROW ONLY</c> - still aliased <c>ct</c>,
    /// so every <c>ct."col"</c> reference stands. Postgres uses <c>LEFT JOIN LATERAL</c>; the semantics
    /// are identical.
    /// </para>
    ///
    /// <para>
    /// The same RAW-&gt;dashed-lowercase-guid conversion that already matched the operator theme is
    /// reused verbatim for the PDV actor, so no endianness reasoning is introduced - the proven
    /// conversion is simply applied to a second column. Zero change until a PDV theme row exists;
    /// nothing is backfilled. Proven on the real Oracle (.131) in a rolled-back transaction: operator
    /// theme resolves, a PDV theme then wins, removing it falls back to the operator.
    /// </para>
    /// </summary>
    [DbContext(typeof(MerchantConfigurationDbContext))]
    [Migration("20260916100000_ThemeNearestWinsPdvThenOperator")]
    public partial class ThemeNearestWinsPdvThenOperator : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE OR REPLACE VIEW \"vw_terminal_configuration2\" AS " + @"WITH terminal_modes_winning_actor AS (

    SELECT

        t.""Id"" AS terminal_id,

        COALESCE(

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentModes"" apm

                    WHERE apm.""ActorId"" = t.""ActorId""

                      AND apm.""ActorType"" = 3

                      AND apm.""IsEnabled"" = 1

                ) THEN t.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentModes"" apm

                    WHERE apm.""ActorId"" = pos.""ActorId""

                      AND apm.""ActorType"" = 2

                      AND apm.""IsEnabled"" = 1

                ) THEN pos.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentModes"" apm

                    WHERE apm.""ActorId"" = op.""ActorId""

                      AND apm.""ActorType"" = 1

                      AND apm.""IsEnabled"" = 1

                ) THEN op.""ActorId"" END

        ) AS winning_actor_id

    FROM ""Terminals"" t

    LEFT JOIN ""PointsOfServices"" pos ON t.""PdvId"" = pos.""ActorId""

    LEFT JOIN ""Operators"" op ON pos.""ParentActorId"" = op.""ActorId""

),

terminal_modes AS (

    SELECT

        tw.terminal_id,

        pm.""Id"" AS payment_mode_id,

        pm.""Code"" AS payment_mode_code,

        pm.""Name"" AS payment_mode_name,

        pm.""Description"" AS payment_mode_description,
        apm.""AuthRequirement"" AS payment_mode_auth_requirement

    FROM terminal_modes_winning_actor tw

    JOIN ""ActorPaymentModes"" apm

        ON apm.""ActorId"" = tw.winning_actor_id

        AND apm.""IsEnabled"" = 1

    JOIN ""PaymentModes"" pm

        ON pm.""Id"" = apm.""PaymentModeId""

    WHERE tw.winning_actor_id IS NOT NULL

),

terminal_modes_agg AS (

    SELECT

        terminal_id,

        JSON_ARRAYAGG(

            JSON_OBJECT(

                'mode_id' VALUE payment_mode_id,

                'mode_code' VALUE payment_mode_code,

                'mode_name' VALUE payment_mode_name,

                'mode_description' VALUE payment_mode_description,
                'auth_requirement' VALUE payment_mode_auth_requirement

            ) ORDER BY payment_mode_code

        ) AS payment_modes_json

    FROM terminal_modes

    GROUP BY terminal_id

),

terminal_methods_winning_actor AS (

    SELECT

        t.""Id"" AS terminal_id,

        COALESCE(

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentMethods"" apm

                    JOIN ""PaymentMethods"" pmx ON pmx.""Id"" = apm.""PaymentMethodId""

                    WHERE apm.""ActorId"" = t.""ActorId""

                      AND apm.""IsEnabled"" = 1

                      AND pmx.""IsActive"" = 1

                ) THEN t.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentMethods"" apm

                    JOIN ""PaymentMethods"" pmx ON pmx.""Id"" = apm.""PaymentMethodId""

                    WHERE apm.""ActorId"" = pos.""ActorId""

                      AND apm.""IsEnabled"" = 1

                      AND pmx.""IsActive"" = 1

                ) THEN pos.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentMethods"" apm

                    JOIN ""PaymentMethods"" pmx ON pmx.""Id"" = apm.""PaymentMethodId""

                    WHERE apm.""ActorId"" = op.""ActorId""

                      AND apm.""IsEnabled"" = 1

                      AND pmx.""IsActive"" = 1

                ) THEN op.""ActorId"" END

        ) AS winning_actor_id

    FROM ""Terminals"" t

    LEFT JOIN ""PointsOfServices"" pos ON t.""PdvId"" = pos.""ActorId""

    LEFT JOIN ""Operators"" op ON pos.""ParentActorId"" = op.""ActorId""

),

terminal_methods AS (

    SELECT terminal_id, configuration, effective_fee, limits_override, supported_payment_flows,
           ""Code"", ""Name"", ""Description"", ""Priority"", ""MinAmount"", ""MaxAmount"", is_active
    FROM (
        SELECT

            tw.terminal_id,

            apm.""Configuration"" AS configuration,

            NVL(apm.""FeesOverride"", pm.""TransactionFee"") AS effective_fee,

            apm.""LimitsOverride"" AS limits_override,

            apm.""SupportedPaymentFlows"" AS supported_payment_flows,

            pm.""Code"",

            pm.""Name"",

            pm.""Description"",

            pm.""Priority"",

            pm.""MinAmount"",

            pm.""MaxAmount"",

            CASE WHEN apm.""IsEnabled"" = 1 THEN 'true' ELSE 'false' END AS is_active,

            ROW_NUMBER() OVER (PARTITION BY tw.terminal_id, pm.""Code"" ORDER BY pm.""Priority"", pm.""Id"") AS rn

        FROM terminal_methods_winning_actor tw

        JOIN ""ActorPaymentMethods"" apm

            ON apm.""ActorId"" = tw.winning_actor_id

            AND apm.""IsEnabled"" = 1

        JOIN ""PaymentMethods"" pm

            ON pm.""Id"" = apm.""PaymentMethodId""

            AND pm.""IsActive"" = 1

        WHERE tw.winning_actor_id IS NOT NULL
    )
    WHERE rn = 1
),

terminal_methods_agg AS (

    SELECT

        terminal_id,

        JSON_ARRAYAGG(

            JSON_OBJECT(

                'method_id' VALUE ""Code"",

                'method_name' VALUE ""Name"",

                'method_type' VALUE ""Description"",

                'is_active' VALUE CASE WHEN is_active = 'true' THEN 'true' ELSE 'false' END FORMAT JSON,

                'priority' VALUE ""Priority"",

                'configuration' VALUE

                    CASE

                        WHEN REGEXP_LIKE(configuration, '^\{.*\}$')

                          OR REGEXP_LIKE(configuration, '^\[.*\]$')

                        THEN configuration

                        ELSE NULL

                    END FORMAT JSON,

                'min_amount' VALUE ""MinAmount"",

                'max_amount' VALUE ""MaxAmount"",

                'transaction_fee' VALUE effective_fee,

                'supported_payment_flows' VALUE supported_payment_flows,

                'limits_override' VALUE limits_override

            ) ORDER BY ""Priority""

        ) AS payment_methods_json

    FROM terminal_methods

    GROUP BY terminal_id

)

SELECT

    t.""Id"" AS ""terminal_internal_id"",

    t.""ExternalTerminalId"" AS ""terminal_external_id"",

    t.""SerialNumber"" AS ""terminal_serial_number"",

    t.""MacAddress"" AS ""terminal_mac_address"",

    tm.""ModelName"" AS ""terminal_model"",

    tos.""Version"" AS ""terminal_firmware_version"",

    t.""LastModificationTime"" AS ""terminal_last_config_update"",

    ts.""Label"" AS ""terminal_status"",

    CASE WHEN EXISTS (

            SELECT 1

            FROM terminal_modes tm2

            WHERE tm2.terminal_id = t.""Id""

              AND tm2.payment_mode_code = 'TPE_PUSH'

        ) THEN 1 ELSE 0 END AS ""terminal_push_mode_active"",

    CASE WHEN EXISTS (

            SELECT 1

            FROM terminal_modes tm2

            WHERE tm2.terminal_id = t.""Id""

              AND tm2.payment_mode_code = 'EXTRACTIVE'

        ) THEN 1 ELSE 0 END AS ""terminal_extractive_mode_active"",

    CASE WHEN EXISTS (

            SELECT 1

            FROM terminal_modes tm2

            WHERE tm2.terminal_id = t.""Id""

              AND tm2.payment_mode_code = 'DECLARATIVE'

        ) THEN 1 ELSE 0 END AS ""terminal_declarative_mode_active"",

    merchant_actor.""Code"" AS ""merchant_id"",

    merchant_actor.""Name"" AS ""merchant_name"",

    op.""ActorId"" AS ""merchant_actor_id"",

    pdv_actor.""Code"" AS ""pdv_id"",

    pdv_actor.""Name"" AS ""pdv_name"",

    pos.""PrintMode"" AS ""print_mode"",

    pos.""PrintReceiptTypes"" AS ""print_receipt_types"",

    uns.""NtfyUri"" AS ""ntfy_server_url"",

    uns.""UserId"" AS ""ntfy_topic"",

    COALESCE(tpm.payment_methods_json, JSON_ARRAY()) AS ""payment_methods_data"",

    COALESCE(tmodes.payment_modes_json, JSON_ARRAY()) AS ""payment_modes_data"",

    CASE WHEN ct.""Id"" IS NOT NULL THEN

        JSON_OBJECT(

            'id' VALUE ct.""Id"",

            'logo_url' VALUE ct.""LogoUrl"",

            'is_active' VALUE CASE WHEN ct.""IsActive"" = 1 THEN 'true' ELSE 'false' END FORMAT JSON,

            'logo_size' VALUE ct.""LogoSize"",

            'info_color' VALUE ct.""InfoColor"",

            'text_color' VALUE ct.""TextColor"",

            'theme_mode' VALUE ct.""ThemeMode"",

            'card_radius' VALUE ct.""CardRadius"",

            'creditor_id' VALUE ct.""CreditorId"",

            'error_color' VALUE ct.""ErrorColor"",

            'accent_color' VALUE ct.""AccentColor"",

            'border_color' VALUE ct.""BorderColor"",

            'border_width' VALUE ct.""BorderWidth"",

            'button_radius' VALUE ct.""ButtonRadius"",

            'font_size_body' VALUE ct.""FontSizeBody"",

            'logo_position' VALUE ct.""LogoPosition"",

            'primary_color' VALUE ct.""PrimaryColor"",

            'success_color' VALUE ct.""SuccessColor"",

            'surface_color' VALUE ct.""SurfaceColor"",

            'warning_color' VALUE ct.""WarningColor"",

            'compact_layout' VALUE ct.""CompactLayout"",

            'font_size_title' VALUE ct.""FontSizeTitle"",

            'focus_ring_color' VALUE ct.""FocusRingColor"",

            'font_weight_bold' VALUE ct.""FontWeightBold"",

            'line_height_body' VALUE ct.""LineHeightBody"",

            'secondary_color' VALUE ct.""SecondaryColor"",

            'background_color' VALUE ct.""BackgroundColor"",

            'font_size_caption' VALUE ct.""FontSizeCaption"",

            'line_height_title' VALUE ct.""LineHeightTitle"",

            'shadow_elevation' VALUE ct.""ShadowElevation"",

            'enable_animations' VALUE ct.""EnableAnimations"",

            'font_size_subtitle' VALUE ct.""FontSizeSubtitle"",

            'font_weight_medium' VALUE ct.""FontWeightMedium"",

            'show_creditor_name' VALUE ct.""ShowCreditorName"",

            'show_logo_on_screen' VALUE ct.""ShowLogoOnScreen"",

            'show_logo_on_ticket' VALUE ct.""ShowLogoOnTicket"",

            'animation_duration' VALUE ct.""AnimationDuration"",

            'font_family_primary' VALUE ct.""FontFamilyPrimary"",

            'font_weight_regular' VALUE ct.""FontWeightRegular"",

            'payment_button_style' VALUE ct.""PaymentButtonStyle"",

            'text_secondary_color' VALUE ct.""TextSecondaryColor"",

            'font_family_secondary' VALUE ct.""FontFamilySecondary"",

            'show_amount_highlight' VALUE ct.""ShowAmountHighlight""

        )

    ELSE NULL END AS ""creditor_theme_data"",

    pos.""SoftPosMerchantCode"" AS ""softpos_merchant_code""

FROM ""Terminals"" t

LEFT JOIN ""TerminalModels"" tm ON t.""TerminalModelId"" = tm.""Id""

LEFT JOIN ""TerminalOperatingSystems"" tos ON t.""TerminalOsId"" = tos.""Id""

LEFT JOIN ""TerminalStatuses"" ts ON t.""TerminalStatusId"" = ts.""Id""

LEFT JOIN ""PointsOfServices"" pos ON t.""PdvId"" = pos.""ActorId""

LEFT JOIN ""Actors"" pdv_actor ON pos.""ActorId"" = pdv_actor.""Id""

LEFT JOIN ""Operators"" op ON pos.""ParentActorId"" = op.""ActorId""

LEFT JOIN ""Actors"" merchant_actor ON op.""ActorId"" = merchant_actor.""Id""

OUTER APPLY (
       SELECT c.*
       FROM ""CreditorThemes"" c
       WHERE c.""CreditorId"" IN (LOWER(REGEXP_REPLACE(RAWTOHEX(pos.""ActorId""), '([0-9A-F]{8})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{12})', '----')), LOWER(REGEXP_REPLACE(RAWTOHEX(op.""ActorId""), '([0-9A-F]{8})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{12})', '----')))
       ORDER BY CASE WHEN c.""CreditorId"" = LOWER(REGEXP_REPLACE(RAWTOHEX(pos.""ActorId""), '([0-9A-F]{8})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{12})', '----')) THEN 0 ELSE 1 END
       FETCH FIRST 1 ROW ONLY
     ) ct
LEFT JOIN ""UserNotificationSettings"" uns ON t.""ActorId"" = uns.""UserId""

LEFT JOIN terminal_methods_agg tpm ON t.""Id"" = tpm.terminal_id

LEFT JOIN terminal_modes_agg tmodes ON t.""Id"" = tmodes.terminal_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE OR REPLACE VIEW \"vw_terminal_configuration2\" AS " + @"WITH terminal_modes_winning_actor AS (

    SELECT

        t.""Id"" AS terminal_id,

        COALESCE(

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentModes"" apm

                    WHERE apm.""ActorId"" = t.""ActorId""

                      AND apm.""ActorType"" = 3

                      AND apm.""IsEnabled"" = 1

                ) THEN t.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentModes"" apm

                    WHERE apm.""ActorId"" = pos.""ActorId""

                      AND apm.""ActorType"" = 2

                      AND apm.""IsEnabled"" = 1

                ) THEN pos.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentModes"" apm

                    WHERE apm.""ActorId"" = op.""ActorId""

                      AND apm.""ActorType"" = 1

                      AND apm.""IsEnabled"" = 1

                ) THEN op.""ActorId"" END

        ) AS winning_actor_id

    FROM ""Terminals"" t

    LEFT JOIN ""PointsOfServices"" pos ON t.""PdvId"" = pos.""ActorId""

    LEFT JOIN ""Operators"" op ON pos.""ParentActorId"" = op.""ActorId""

),

terminal_modes AS (

    SELECT

        tw.terminal_id,

        pm.""Id"" AS payment_mode_id,

        pm.""Code"" AS payment_mode_code,

        pm.""Name"" AS payment_mode_name,

        pm.""Description"" AS payment_mode_description,
        apm.""AuthRequirement"" AS payment_mode_auth_requirement

    FROM terminal_modes_winning_actor tw

    JOIN ""ActorPaymentModes"" apm

        ON apm.""ActorId"" = tw.winning_actor_id

        AND apm.""IsEnabled"" = 1

    JOIN ""PaymentModes"" pm

        ON pm.""Id"" = apm.""PaymentModeId""

    WHERE tw.winning_actor_id IS NOT NULL

),

terminal_modes_agg AS (

    SELECT

        terminal_id,

        JSON_ARRAYAGG(

            JSON_OBJECT(

                'mode_id' VALUE payment_mode_id,

                'mode_code' VALUE payment_mode_code,

                'mode_name' VALUE payment_mode_name,

                'mode_description' VALUE payment_mode_description,
                'auth_requirement' VALUE payment_mode_auth_requirement

            ) ORDER BY payment_mode_code

        ) AS payment_modes_json

    FROM terminal_modes

    GROUP BY terminal_id

),

terminal_methods_winning_actor AS (

    SELECT

        t.""Id"" AS terminal_id,

        COALESCE(

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentMethods"" apm

                    JOIN ""PaymentMethods"" pmx ON pmx.""Id"" = apm.""PaymentMethodId""

                    WHERE apm.""ActorId"" = t.""ActorId""

                      AND apm.""IsEnabled"" = 1

                      AND pmx.""IsActive"" = 1

                ) THEN t.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentMethods"" apm

                    JOIN ""PaymentMethods"" pmx ON pmx.""Id"" = apm.""PaymentMethodId""

                    WHERE apm.""ActorId"" = pos.""ActorId""

                      AND apm.""IsEnabled"" = 1

                      AND pmx.""IsActive"" = 1

                ) THEN pos.""ActorId"" END,

            CASE WHEN EXISTS (

                    SELECT 1

                    FROM ""ActorPaymentMethods"" apm

                    JOIN ""PaymentMethods"" pmx ON pmx.""Id"" = apm.""PaymentMethodId""

                    WHERE apm.""ActorId"" = op.""ActorId""

                      AND apm.""IsEnabled"" = 1

                      AND pmx.""IsActive"" = 1

                ) THEN op.""ActorId"" END

        ) AS winning_actor_id

    FROM ""Terminals"" t

    LEFT JOIN ""PointsOfServices"" pos ON t.""PdvId"" = pos.""ActorId""

    LEFT JOIN ""Operators"" op ON pos.""ParentActorId"" = op.""ActorId""

),

terminal_methods AS (

    SELECT terminal_id, configuration, effective_fee, limits_override, supported_payment_flows,
           ""Code"", ""Name"", ""Description"", ""Priority"", ""MinAmount"", ""MaxAmount"", is_active
    FROM (
        SELECT

            tw.terminal_id,

            apm.""Configuration"" AS configuration,

            NVL(apm.""FeesOverride"", pm.""TransactionFee"") AS effective_fee,

            apm.""LimitsOverride"" AS limits_override,

            apm.""SupportedPaymentFlows"" AS supported_payment_flows,

            pm.""Code"",

            pm.""Name"",

            pm.""Description"",

            pm.""Priority"",

            pm.""MinAmount"",

            pm.""MaxAmount"",

            CASE WHEN apm.""IsEnabled"" = 1 THEN 'true' ELSE 'false' END AS is_active,

            ROW_NUMBER() OVER (PARTITION BY tw.terminal_id, pm.""Code"" ORDER BY pm.""Priority"", pm.""Id"") AS rn

        FROM terminal_methods_winning_actor tw

        JOIN ""ActorPaymentMethods"" apm

            ON apm.""ActorId"" = tw.winning_actor_id

            AND apm.""IsEnabled"" = 1

        JOIN ""PaymentMethods"" pm

            ON pm.""Id"" = apm.""PaymentMethodId""

            AND pm.""IsActive"" = 1

        WHERE tw.winning_actor_id IS NOT NULL
    )
    WHERE rn = 1
),

terminal_methods_agg AS (

    SELECT

        terminal_id,

        JSON_ARRAYAGG(

            JSON_OBJECT(

                'method_id' VALUE ""Code"",

                'method_name' VALUE ""Name"",

                'method_type' VALUE ""Description"",

                'is_active' VALUE CASE WHEN is_active = 'true' THEN 'true' ELSE 'false' END FORMAT JSON,

                'priority' VALUE ""Priority"",

                'configuration' VALUE

                    CASE

                        WHEN REGEXP_LIKE(configuration, '^\{.*\}$')

                          OR REGEXP_LIKE(configuration, '^\[.*\]$')

                        THEN configuration

                        ELSE NULL

                    END FORMAT JSON,

                'min_amount' VALUE ""MinAmount"",

                'max_amount' VALUE ""MaxAmount"",

                'transaction_fee' VALUE effective_fee,

                'supported_payment_flows' VALUE supported_payment_flows,

                'limits_override' VALUE limits_override

            ) ORDER BY ""Priority""

        ) AS payment_methods_json

    FROM terminal_methods

    GROUP BY terminal_id

)

SELECT

    t.""Id"" AS ""terminal_internal_id"",

    t.""ExternalTerminalId"" AS ""terminal_external_id"",

    t.""SerialNumber"" AS ""terminal_serial_number"",

    t.""MacAddress"" AS ""terminal_mac_address"",

    tm.""ModelName"" AS ""terminal_model"",

    tos.""Version"" AS ""terminal_firmware_version"",

    t.""LastModificationTime"" AS ""terminal_last_config_update"",

    ts.""Label"" AS ""terminal_status"",

    CASE WHEN EXISTS (

            SELECT 1

            FROM terminal_modes tm2

            WHERE tm2.terminal_id = t.""Id""

              AND tm2.payment_mode_code = 'TPE_PUSH'

        ) THEN 1 ELSE 0 END AS ""terminal_push_mode_active"",

    CASE WHEN EXISTS (

            SELECT 1

            FROM terminal_modes tm2

            WHERE tm2.terminal_id = t.""Id""

              AND tm2.payment_mode_code = 'EXTRACTIVE'

        ) THEN 1 ELSE 0 END AS ""terminal_extractive_mode_active"",

    CASE WHEN EXISTS (

            SELECT 1

            FROM terminal_modes tm2

            WHERE tm2.terminal_id = t.""Id""

              AND tm2.payment_mode_code = 'DECLARATIVE'

        ) THEN 1 ELSE 0 END AS ""terminal_declarative_mode_active"",

    merchant_actor.""Code"" AS ""merchant_id"",

    merchant_actor.""Name"" AS ""merchant_name"",

    op.""ActorId"" AS ""merchant_actor_id"",

    pdv_actor.""Code"" AS ""pdv_id"",

    pdv_actor.""Name"" AS ""pdv_name"",

    pos.""PrintMode"" AS ""print_mode"",

    pos.""PrintReceiptTypes"" AS ""print_receipt_types"",

    uns.""NtfyUri"" AS ""ntfy_server_url"",

    uns.""UserId"" AS ""ntfy_topic"",

    COALESCE(tpm.payment_methods_json, JSON_ARRAY()) AS ""payment_methods_data"",

    COALESCE(tmodes.payment_modes_json, JSON_ARRAY()) AS ""payment_modes_data"",

    CASE WHEN ct.""Id"" IS NOT NULL THEN

        JSON_OBJECT(

            'id' VALUE ct.""Id"",

            'logo_url' VALUE ct.""LogoUrl"",

            'is_active' VALUE CASE WHEN ct.""IsActive"" = 1 THEN 'true' ELSE 'false' END FORMAT JSON,

            'logo_size' VALUE ct.""LogoSize"",

            'info_color' VALUE ct.""InfoColor"",

            'text_color' VALUE ct.""TextColor"",

            'theme_mode' VALUE ct.""ThemeMode"",

            'card_radius' VALUE ct.""CardRadius"",

            'creditor_id' VALUE ct.""CreditorId"",

            'error_color' VALUE ct.""ErrorColor"",

            'accent_color' VALUE ct.""AccentColor"",

            'border_color' VALUE ct.""BorderColor"",

            'border_width' VALUE ct.""BorderWidth"",

            'button_radius' VALUE ct.""ButtonRadius"",

            'font_size_body' VALUE ct.""FontSizeBody"",

            'logo_position' VALUE ct.""LogoPosition"",

            'primary_color' VALUE ct.""PrimaryColor"",

            'success_color' VALUE ct.""SuccessColor"",

            'surface_color' VALUE ct.""SurfaceColor"",

            'warning_color' VALUE ct.""WarningColor"",

            'compact_layout' VALUE ct.""CompactLayout"",

            'font_size_title' VALUE ct.""FontSizeTitle"",

            'focus_ring_color' VALUE ct.""FocusRingColor"",

            'font_weight_bold' VALUE ct.""FontWeightBold"",

            'line_height_body' VALUE ct.""LineHeightBody"",

            'secondary_color' VALUE ct.""SecondaryColor"",

            'background_color' VALUE ct.""BackgroundColor"",

            'font_size_caption' VALUE ct.""FontSizeCaption"",

            'line_height_title' VALUE ct.""LineHeightTitle"",

            'shadow_elevation' VALUE ct.""ShadowElevation"",

            'enable_animations' VALUE ct.""EnableAnimations"",

            'font_size_subtitle' VALUE ct.""FontSizeSubtitle"",

            'font_weight_medium' VALUE ct.""FontWeightMedium"",

            'show_creditor_name' VALUE ct.""ShowCreditorName"",

            'show_logo_on_screen' VALUE ct.""ShowLogoOnScreen"",

            'show_logo_on_ticket' VALUE ct.""ShowLogoOnTicket"",

            'animation_duration' VALUE ct.""AnimationDuration"",

            'font_family_primary' VALUE ct.""FontFamilyPrimary"",

            'font_weight_regular' VALUE ct.""FontWeightRegular"",

            'payment_button_style' VALUE ct.""PaymentButtonStyle"",

            'text_secondary_color' VALUE ct.""TextSecondaryColor"",

            'font_family_secondary' VALUE ct.""FontFamilySecondary"",

            'show_amount_highlight' VALUE ct.""ShowAmountHighlight""

        )

    ELSE NULL END AS ""creditor_theme_data"",

    pos.""SoftPosMerchantCode"" AS ""softpos_merchant_code""

FROM ""Terminals"" t

LEFT JOIN ""TerminalModels"" tm ON t.""TerminalModelId"" = tm.""Id""

LEFT JOIN ""TerminalOperatingSystems"" tos ON t.""TerminalOsId"" = tos.""Id""

LEFT JOIN ""TerminalStatuses"" ts ON t.""TerminalStatusId"" = ts.""Id""

LEFT JOIN ""PointsOfServices"" pos ON t.""PdvId"" = pos.""ActorId""

LEFT JOIN ""Actors"" pdv_actor ON pos.""ActorId"" = pdv_actor.""Id""

LEFT JOIN ""Operators"" op ON pos.""ParentActorId"" = op.""ActorId""

LEFT JOIN ""Actors"" merchant_actor ON op.""ActorId"" = merchant_actor.""Id""

LEFT JOIN ""CreditorThemes"" ct ON ct.""CreditorId"" = LOWER(

       REGEXP_REPLACE(

         RAWTOHEX(op.""ActorId""),

         '([0-9A-F]{8})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{4})([0-9A-F]{12})',

         '\1-\2-\3-\4-\5'

       )

     )

LEFT JOIN ""UserNotificationSettings"" uns ON t.""ActorId"" = uns.""UserId""

LEFT JOIN terminal_methods_agg tpm ON t.""Id"" = tpm.terminal_id

LEFT JOIN terminal_modes_agg tmodes ON t.""Id"" = tmodes.terminal_id");
        }
    }
}
