using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations
{
    public class TpeConfigurationDto
    {
        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("data")]
        public TpeConfigurationDataDto Data { get; set; }

        [JsonPropertyName("metadata")]
        public MetadataDto Metadata { get; set; }
    }

    public class TpeConfigurationDataDto
    {
        [JsonPropertyName("tpe_info")]
        public TpeInfoDto TpeInfo { get; set; }

        [JsonPropertyName("push_configuration")]
        public PushConfigurationDto PushConfiguration { get; set; }

        [JsonPropertyName("menu_configuration")]
        public List<MenuItemDto> MenuConfiguration { get; set; }

        [JsonPropertyName("payment_methods")]
        public PaymentMethodsConfigDto PaymentMethods { get; set; }

        [JsonPropertyName("payment_modes")]
        public PaymentModesConfigDto PaymentModes { get; set; }

        [JsonPropertyName("security_config")]
        public SecurityConfigDto SecurityConfig { get; set; }

        [JsonPropertyName("printing_config")]
        public PrintingConfigDto PrintingConfig { get; set; }

        [JsonPropertyName("creditor_config")]
        public CreditorConfigDto CreditorConfig { get; set; }

        [JsonPropertyName("network_config")]
        public NetworkConfigDto NetworkConfig { get; set; }

        [JsonPropertyName("compliance")]
        public ComplianceDto Compliance { get; set; }

        [JsonPropertyName("maintenance")]
        public MaintenanceDto Maintenance { get; set; }
    }

    public class TpeInfoDto
    {
        [JsonPropertyName("terminal_id")]
        public string TerminalId { get; set; }

        [JsonPropertyName("serial_number")]
        public string SerialNumber { get; set; }

        [JsonPropertyName("mac_address")]
        public string MacAddress { get; set; }

        [JsonPropertyName("model")]
        public string Model { get; set; }

        [JsonPropertyName("firmware_version")]
        public string FirmwareVersion { get; set; }

        [JsonPropertyName("last_config_update")]
        public DateTime? LastConfigUpdate { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("extractive_mode_active")]
        public bool ExtractiveModeActive { get; set; }

        [JsonPropertyName("declarative_mode_active")]
        public bool DeclarativeModeActive { get; set; }

        [JsonPropertyName("merchant_affiliation")]
        public MerchantAffiliationDto MerchantAffiliation { get; set; }
    }

    public class MerchantAffiliationDto
    {
        [JsonPropertyName("merchant_id")]
        public string MerchantId { get; set; }

        [JsonPropertyName("merchant_name")]
        public string MerchantName { get; set; }

        [JsonPropertyName("pdv_id")]
        public string PdvId { get; set; }

        [JsonPropertyName("pdv_name")]
        public string PdvName { get; set; }

        [JsonPropertyName("affiliation_date")]
        public DateTime? AffiliationDate { get; set; }

        /// <summary>
        /// The merchant code this point of service accepts SoftPOS under, or null when it does not
        /// accept SoftPOS at all. Server to device only - it is never read back off a request.
        /// </summary>
        [JsonPropertyName("softpos_merchant_code")]
        public string? SoftPosMerchantCode { get; set; }
    }

    public class PushConfigurationDto
    {
        [JsonPropertyName("push_mode_active")]
        public bool PushModeActive { get; set; }

        [JsonPropertyName("ntfy_config")]
        public NtfyConfigDto NtfyConfig { get; set; }

        [JsonPropertyName("push_settings")]
        public PushSettingsDto PushSettings { get; set; }

        [JsonPropertyName("push_rules")]
        public Dictionary<string, string> PushRules { get; set; }
    }

    public class NtfyConfigDto
    {
        [JsonPropertyName("server_url")]
        public string ServerUrl { get; set; }

        [JsonPropertyName("topic")]
        public string Topic { get; set; }

        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; }

        [JsonPropertyName("priority")]
        public int Priority { get; set; }
    }

    public class PushSettingsDto
    {
        [JsonPropertyName("auto_return_timeout")]
        public int AutoReturnTimeout { get; set; }

        [JsonPropertyName("max_push_retry")]
        public int MaxPushRetry { get; set; }

        [JsonPropertyName("push_retry_interval")]
        public int PushRetryInterval { get; set; }

        [JsonPropertyName("notification_sound")]
        public bool NotificationSound { get; set; }

        [JsonPropertyName("vibration")]
        public bool Vibration { get; set; }
    }

    public class MenuItemDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("show")]
        public bool Show { get; set; }

        [JsonPropertyName("label")]
        public string Label { get; set; }

        [JsonPropertyName("icon")]
        public string Icon { get; set; }

        // Additive fields (non-breaking) so the actor-conditioned, group-collapsed menu can be
        // reconstructed client-side. Existing consumers reading only id/show/label/icon are unaffected.
        [JsonPropertyName("route")]
        public string? Route { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }

        [JsonPropertyName("is_group")]
        public bool IsGroup { get; set; }

        [JsonPropertyName("parent_id")]
        public int? ParentId { get; set; }
    }

    public class PaymentMethodsConfigDto
    {
        [JsonPropertyName("enabled_methods")]
        public List<PaymentMethodDto> EnabledMethods { get; set; }

        [JsonPropertyName("default_method")]
        public string DefaultMethod { get; set; }

        [JsonPropertyName("method_selection_rules")]
        public MethodSelectionRulesDto MethodSelectionRules { get; set; }
    }

    public class PaymentModesConfigDto
    {
        [JsonPropertyName("enabled_modes")]
        public List<PaymentModeDto> EnabledModes { get; set; }
    }

    public class PaymentModeDto
    {
        [JsonPropertyName("mode_id")]
        public int ModeId { get; set; }

        [JsonPropertyName("mode_code")]
        public string ModeCode { get; set; }

        [JsonPropertyName("mode_name")]
        public string ModeName { get; set; }

        [JsonPropertyName("mode_description")]
        public string ModeDescription { get; set; }

        /// <summary>
        /// Resolved authentication requirement for this (PDV/actor x payment mode), sourced from
        /// the Payment service's <c>ActorPaymentModes.AuthRequirement</c> column and surfaced through
        /// <c>vw_terminal_configuration2</c>'s <c>payment_modes_data</c> aggregate.
        /// Flags value: None = 0, User = 1, Terminal = 2, Both = 3. Null = not configured
        /// (the Payment enforcer falls back to the legacy clientType rules). Exposed as an int to
        /// avoid coupling MerchantConfiguration to the Payment enum; the TPE reads it to know up-front
        /// whether an operator login and/or terminal session must be collected.
        /// </summary>
        [JsonPropertyName("auth_requirement")]
        public int? AuthRequirement { get; set; }
    }

    public class PaymentMethodDto
    {
        [JsonPropertyName("method_id")]
        public string MethodId { get; set; }

        [JsonPropertyName("method_name")]
        public string MethodName { get; set; }

        [JsonPropertyName("method_type")]
        public string MethodType { get; set; }

        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }

        [JsonPropertyName("priority")]
        public int Priority { get; set; }

        [JsonPropertyName("configuration")]
        public object Configuration { get; set; }

        [JsonPropertyName("supported_payment_flows")]
        public int? SupportedPaymentFlowsRaw { get; set; }

        [JsonPropertyName("supported_payments")]
        public List<string> SupportedPayments { get; set; }

        [JsonPropertyName("limits")]
        public LimitsDto Limits { get; set; }

        [JsonPropertyName("commission")]
        public CommissionDto Commission { get; set; }
    }

    public class LimitsDto
    {
        [JsonPropertyName("min_amount")]
        public decimal MinAmount { get; set; }

        [JsonPropertyName("max_amount")]
        public decimal MaxAmount { get; set; }

        [JsonPropertyName("daily_limit")]
        public decimal? DailyLimit { get; set; }

        [JsonPropertyName("monthly_limit")]
        public decimal? MonthlyLimit { get; set; }
    }

    public class CommissionDto
    {
        [JsonPropertyName("percentage")]
        public decimal Percentage { get; set; }

        [JsonPropertyName("fixed_fee")]
        public decimal FixedFee { get; set; }
    }

    public class MethodSelectionRulesDto
    {
        [JsonPropertyName("auto_select_single_method")]
        public bool AutoSelectSingleMethod { get; set; }

        [JsonPropertyName("show_methods_if_multiple")]
        public bool ShowMethodsIfMultiple { get; set; }

        [JsonPropertyName("allow_method_switching")]
        public bool AllowMethodSwitching { get; set; }
    }

    public class SecurityConfigDto
    {
        [JsonPropertyName("authentication")]
        public AuthenticationDto Authentication { get; set; }

        [JsonPropertyName("encryption")]
        public EncryptionDto Encryption { get; set; }

        [JsonPropertyName("session_management")]
        public SessionManagementDto SessionManagement { get; set; }
    }

    public class AuthenticationDto
    {
        [JsonPropertyName("method")]
        public string Method { get; set; }

        [JsonPropertyName("key_rotation_enabled")]
        public bool KeyRotationEnabled { get; set; }

        [JsonPropertyName("last_key_rotation")]
        public DateTime? LastKeyRotation { get; set; }

        [JsonPropertyName("next_key_rotation")]
        public DateTime? NextKeyRotation { get; set; }
    }

    public class EncryptionDto
    {
        [JsonPropertyName("algorithm")]
        public string Algorithm { get; set; }

        [JsonPropertyName("key_length")]
        public int KeyLength { get; set; }

        [JsonPropertyName("tls_version")]
        public string TlsVersion { get; set; }
    }

    public class SessionManagementDto
    {
        [JsonPropertyName("session_timeout")]
        public int SessionTimeout { get; set; }

        [JsonPropertyName("max_concurrent_sessions")]
        public int MaxConcurrentSessions { get; set; }

        [JsonPropertyName("auto_logout")]
        public bool AutoLogout { get; set; }
    }

    public class PrintingConfigDto
    {
        [JsonPropertyName("ticket_template")]
        public string TicketTemplate { get; set; }

        [JsonPropertyName("logo_enabled")]
        public bool LogoEnabled { get; set; }

        [JsonPropertyName("merchant_info_display")]
        public bool MerchantInfoDisplay { get; set; }

        [JsonPropertyName("qr_code_on_ticket")]
        public bool QrCodeOnTicket { get; set; }

        [JsonPropertyName("duplicate_support")]
        public bool DuplicateSupport { get; set; }

        [JsonPropertyName("print_mode")]
        public ReceiptPrintMode PrintMode { get; set; }

        [JsonPropertyName("print_receipt_types")]
        public string? PrintReceiptTypes { get; set; }
    }

    public class CreditorConfigDto
    {
        [JsonPropertyName("creditor_id")]
        public string CreditorId { get; set; }

        [JsonPropertyName("creditor_name")]
        public string CreditorName { get; set; }

        [JsonPropertyName("creditor_short_name")]
        public string CreditorShortName { get; set; }

        [JsonPropertyName("logo_url")]
        public string LogoUrl { get; set; }

        [JsonPropertyName("brand_colors")]
        public BrandColorsDto BrandColors { get; set; }

        [JsonPropertyName("typography")]
        public TypographyDto Typography { get; set; }

        [JsonPropertyName("ui_elements")]
        public UiElementsDto UiElements { get; set; }

        [JsonPropertyName("display_preferences")]
        public DisplayPreferencesDto DisplayPreferences { get; set; }
    }

    public class BrandColorsDto
    {
        [JsonPropertyName("primary_color")]
        public string PrimaryColor { get; set; }

        [JsonPropertyName("secondary_color")]
        public string SecondaryColor { get; set; }

        [JsonPropertyName("accent_color")]
        public string AccentColor { get; set; }

        [JsonPropertyName("background_color")]
        public string BackgroundColor { get; set; }

        [JsonPropertyName("surface_color")]
        public string SurfaceColor { get; set; }

        [JsonPropertyName("text_color")]
        public string TextColor { get; set; }

        [JsonPropertyName("text_secondary_color")]
        public string TextSecondaryColor { get; set; }

        [JsonPropertyName("border_color")]
        public string BorderColor { get; set; }

        [JsonPropertyName("success_color")]
        public string SuccessColor { get; set; }

        [JsonPropertyName("warning_color")]
        public string WarningColor { get; set; }

        [JsonPropertyName("error_color")]
        public string ErrorColor { get; set; }

        [JsonPropertyName("info_color")]
        public string InfoColor { get; set; }
    }

    public class TypographyDto
    {
        [JsonPropertyName("font_family_primary")]
        public string FontFamilyPrimary { get; set; }

        [JsonPropertyName("font_family_secondary")]
        public string FontFamilySecondary { get; set; }

        [JsonPropertyName("font_size_title")]
        public int FontSizeTitle { get; set; }

        [JsonPropertyName("font_size_subtitle")]
        public int FontSizeSubtitle { get; set; }

        [JsonPropertyName("font_size_body")]
        public int FontSizeBody { get; set; }

        [JsonPropertyName("font_size_caption")]
        public int FontSizeCaption { get; set; }

        [JsonPropertyName("font_weight_bold")]
        public int FontWeightBold { get; set; }

        [JsonPropertyName("font_weight_medium")]
        public int FontWeightMedium { get; set; }

        [JsonPropertyName("font_weight_regular")]
        public int FontWeightRegular { get; set; }

        [JsonPropertyName("line_height_title")]
        public double LineHeightTitle { get; set; }

        [JsonPropertyName("line_height_body")]
        public double LineHeightBody { get; set; }
    }

    public class UiElementsDto
    {
        [JsonPropertyName("button_radius")]
        public int ButtonRadius { get; set; }

        [JsonPropertyName("card_radius")]
        public int CardRadius { get; set; }

        [JsonPropertyName("border_width")]
        public int BorderWidth { get; set; }

        [JsonPropertyName("shadow_elevation")]
        public string ShadowElevation { get; set; }

        [JsonPropertyName("animation_duration")]
        public int AnimationDuration { get; set; }

        [JsonPropertyName("focus_ring_color")]
        public string FocusRingColor { get; set; }
    }

    public class DisplayPreferencesDto
    {
        [JsonPropertyName("show_logo_on_screen")]
        public bool ShowLogoOnScreen { get; set; }

        [JsonPropertyName("show_logo_on_ticket")]
        public bool ShowLogoOnTicket { get; set; }

        [JsonPropertyName("logo_position")]
        public string LogoPosition { get; set; }

        [JsonPropertyName("logo_size")]
        public string LogoSize { get; set; }

        [JsonPropertyName("theme_mode")]
        public string ThemeMode { get; set; }

        [JsonPropertyName("compact_layout")]
        public bool CompactLayout { get; set; }

        [JsonPropertyName("show_creditor_name")]
        public bool ShowCreditorName { get; set; }

        [JsonPropertyName("show_amount_highlight")]
        public bool ShowAmountHighlight { get; set; }

        [JsonPropertyName("enable_animations")]
        public bool EnableAnimations { get; set; }

        [JsonPropertyName("payment_button_style")]
        public string PaymentButtonStyle { get; set; }
    }

    public class NetworkConfigDto
    {
        [JsonPropertyName("primary_endpoint")]
        public string PrimaryEndpoint { get; set; }

        [JsonPropertyName("backup_endpoint")]
        public string BackupEndpoint { get; set; }

        [JsonPropertyName("heartbeat_interval")]
        public int HeartbeatInterval { get; set; }

        [JsonPropertyName("connection_timeout")]
        public int ConnectionTimeout { get; set; }

        [JsonPropertyName("retry_attempts")]
        public int RetryAttempts { get; set; }
    }

    public class ComplianceDto
    {
        [JsonPropertyName("pci_dss_compliant")]
        public bool PciDssCompliant { get; set; }

        [JsonPropertyName("emv_compliant")]
        public bool EmvCompliant { get; set; }

        [JsonPropertyName("local_regulations")]
        public List<string> LocalRegulations { get; set; }

        [JsonPropertyName("last_compliance_check")]
        public DateTime? LastComplianceCheck { get; set; }
    }

    public class MaintenanceDto
    {
        [JsonPropertyName("auto_update_enabled")]
        public bool AutoUpdateEnabled { get; set; }

        [JsonPropertyName("update_channel")]
        public string UpdateChannel { get; set; }

        [JsonPropertyName("last_update_check")]
        public DateTime? LastUpdateCheck { get; set; }

        [JsonPropertyName("next_update_check")]
        public DateTime? NextUpdateCheck { get; set; }

        [JsonPropertyName("maintenance_window")]
        public MaintenanceWindowDto MaintenanceWindow { get; set; }
    }

    public class MaintenanceWindowDto
    {
        [JsonPropertyName("start_time")]
        public string StartTime { get; set; }

        [JsonPropertyName("end_time")]
        public string EndTime { get; set; }

        [JsonPropertyName("timezone")]
        public string Timezone { get; set; }
    }

    public class MetadataDto
    {
        [JsonPropertyName("response_timestamp")]
        public DateTime ResponseTimestamp { get; set; }

        [JsonPropertyName("api_version")]
        public string ApiVersion { get; set; }

        [JsonPropertyName("request_id")]
        public string RequestId { get; set; }
    }

    /// <summary>
    /// INBOUND read model for <c>vw_terminal_configuration2.creditor_theme_data</c>. Never serialised
    /// outward — the TPE receives <see cref="CreditorConfigDto"/>.
    ///
    /// <para>
    /// D14. Every member is nullable, <see cref="Id"/> and <see cref="IsActive"/> included. The view's
    /// <c>jsonb_build_object</c> always builds an OBJECT, so an operator with no <c>CreditorThemes</c>
    /// row yields <c>{"id": null, …, "is_active": null}</c> rather than SQL NULL. While those two were
    /// non-nullable CLR types, System.Text.Json threw on that object and the whole configuration read
    /// 500'd — a terminal in that state could not boot. Nullable, the same object deserialises into an
    /// empty theme and the mapper's existing per-field defaults apply.
    /// </para>
    /// </summary>
    public class CreditorThemeDto
    {
        [JsonPropertyName("id")]
        public Guid? Id { get; set; }

        [JsonPropertyName("creditor_id")]
        public string CreditorId { get; set; }

        [JsonPropertyName("creditor_name")]
        public string CreditorName { get; set; }

        [JsonPropertyName("creditor_short_name")]
        public string CreditorShortName { get; set; }

        [JsonPropertyName("logo_url")]
        public string LogoUrl { get; set; }

        [JsonPropertyName("primary_color")]
        public string PrimaryColor { get; set; }

        [JsonPropertyName("secondary_color")]
        public string SecondaryColor { get; set; }

        [JsonPropertyName("accent_color")]
        public string AccentColor { get; set; }

        [JsonPropertyName("background_color")]
        public string BackgroundColor { get; set; }

        [JsonPropertyName("surface_color")]
        public string SurfaceColor { get; set; }

        [JsonPropertyName("text_color")]
        public string TextColor { get; set; }

        [JsonPropertyName("text_secondary_color")]
        public string TextSecondaryColor { get; set; }

        [JsonPropertyName("border_color")]
        public string BorderColor { get; set; }

        [JsonPropertyName("success_color")]
        public string SuccessColor { get; set; }

        [JsonPropertyName("warning_color")]
        public string WarningColor { get; set; }

        [JsonPropertyName("error_color")]
        public string ErrorColor { get; set; }

        [JsonPropertyName("info_color")]
        public string InfoColor { get; set; }

        [JsonPropertyName("font_family_primary")]
        public string FontFamilyPrimary { get; set; }

        [JsonPropertyName("font_family_secondary")]
        public string FontFamilySecondary { get; set; }

        [JsonPropertyName("font_size_title")]
        public int? FontSizeTitle { get; set; }

        [JsonPropertyName("font_size_subtitle")]
        public int? FontSizeSubtitle { get; set; }

        [JsonPropertyName("font_size_body")]
        public int? FontSizeBody { get; set; }

        [JsonPropertyName("font_size_caption")]
        public int? FontSizeCaption { get; set; }

        [JsonPropertyName("font_weight_bold")]
        public int? FontWeightBold { get; set; }

        [JsonPropertyName("font_weight_medium")]
        public int? FontWeightMedium { get; set; }

        [JsonPropertyName("font_weight_regular")]
        public int? FontWeightRegular { get; set; }

        [JsonPropertyName("line_height_title")]
        public double? LineHeightTitle { get; set; }

        [JsonPropertyName("line_height_body")]
        public double? LineHeightBody { get; set; }

        [JsonPropertyName("button_radius")]
        public int? ButtonRadius { get; set; }

        [JsonPropertyName("card_radius")]
        public int? CardRadius { get; set; }

        [JsonPropertyName("border_width")]
        public int? BorderWidth { get; set; }

        [JsonPropertyName("shadow_elevation")]
        public string ShadowElevation { get; set; }

        [JsonPropertyName("animation_duration")]
        public int? AnimationDuration { get; set; }

        [JsonPropertyName("focus_ring_color")]
        public string FocusRingColor { get; set; }

        [JsonPropertyName("show_logo_on_screen")]
        public bool? ShowLogoOnScreen { get; set; }

        [JsonPropertyName("show_logo_on_ticket")]
        public bool? ShowLogoOnTicket { get; set; }

        [JsonPropertyName("logo_position")]
        public string LogoPosition { get; set; }

        [JsonPropertyName("logo_size")]
        public string LogoSize { get; set; }

        [JsonPropertyName("theme_mode")]
        public string ThemeMode { get; set; }

        [JsonPropertyName("compact_layout")]
        public bool? CompactLayout { get; set; }

        [JsonPropertyName("show_creditor_name")]
        public bool? ShowCreditorName { get; set; }

        [JsonPropertyName("show_amount_highlight")]
        public bool? ShowAmountHighlight { get; set; }

        [JsonPropertyName("enable_animations")]
        public bool? EnableAnimations { get; set; }

        [JsonPropertyName("payment_button_style")]
        public string PaymentButtonStyle { get; set; }

        [JsonPropertyName("is_active")]
        public bool? IsActive { get; set; }
    }
}
