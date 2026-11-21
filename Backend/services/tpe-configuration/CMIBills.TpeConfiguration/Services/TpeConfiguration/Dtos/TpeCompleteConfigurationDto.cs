using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour la configuration complète du TPE incluant les menus
    /// </summary>
    public class TpeCompleteConfigurationDto
    {
        /// <summary>
        /// Statut de la réponse
        /// </summary>
        [JsonPropertyName("status")]
        public string Status { get; set; }

        /// <summary>
        /// Message de la réponse
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; }

        /// <summary>
        /// Données de configuration du TPE
        /// </summary>
        [JsonPropertyName("data")]
        public TpeConfigurationDataDto? Data { get; set; }

        /// <summary>
        /// Métadonnées de la réponse
        /// </summary>
        [JsonPropertyName("metadata")]
        public TpeConfigurationMetadataDto? Metadata { get; set; }
    }

    /// <summary>
    /// DTO pour les données de configuration du TPE
    /// </summary>
    public class TpeConfigurationDataDto
    {
        /// <summary>
        /// Informations du terminal TPE
        /// </summary>
        [JsonPropertyName("tpe_info")]
        public TpeInfoDto? TpeInfo { get; set; }

        /// <summary>
        /// Configuration des notifications push
        /// </summary>
        [JsonPropertyName("push_configuration")]
        public PushConfigurationDto? PushConfiguration { get; set; }

        /// <summary>
        /// Méthodes de paiement disponibles
        /// </summary>
        [JsonPropertyName("payment_methods")]
        public PaymentMethodsDto? PaymentMethods { get; set; }

        /// <summary>
        /// Configuration de sécurité
        /// </summary>
        [JsonPropertyName("security_config")]
        public SecurityConfigDto? SecurityConfig { get; set; }

        /// <summary>
        /// Configuration d'impression
        /// </summary>
        [JsonPropertyName("printing_config")]
        public PrintingConfigDto? PrintingConfig { get; set; }

        /// <summary>
        /// Configuration du créancier
        /// </summary>
        [JsonPropertyName("creditor_config")]
        public CreditorConfigDto? CreditorConfig { get; set; }

        /// <summary>
        /// Configuration des menus (tableau direct - null si push_mode_active = false)
        /// </summary>
        [JsonPropertyName("menu_configuration")]
        public List<MenuDto>? MenuConfiguration { get; set; }

        /// <summary>
        /// Configuration réseau
        /// </summary>
        [JsonPropertyName("network_config")]
        public NetworkConfigDto? NetworkConfig { get; set; }

        /// <summary>
        /// Conformité réglementaire
        /// </summary>
        [JsonPropertyName("compliance")]
        public ComplianceDto? Compliance { get; set; }

        /// <summary>
        /// Configuration de maintenance
        /// </summary>
        [JsonPropertyName("maintenance")]
        public MaintenanceDto? Maintenance { get; set; }
    }

    /// <summary>
    /// DTO pour les informations du terminal TPE
    /// </summary>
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
        public string LastConfigUpdate { get; set; }
        [JsonPropertyName("status")]
        public string Status { get; set; }
        [JsonPropertyName("merchant_affiliation")]
        public MerchantAffiliationDto MerchantAffiliation { get; set; }
    }

    /// <summary>
    /// DTO pour l'affiliation commerçant
    /// </summary>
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
        public string AffiliationDate { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration push
    /// </summary>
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

    /// <summary>
    /// DTO pour la configuration ntfy
    /// </summary>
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

    /// <summary>
    /// DTO pour les paramètres push
    /// </summary>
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

    /// <summary>
    /// DTO pour les méthodes de paiement
    /// </summary>
    public class PaymentMethodsDto
    {
        [JsonPropertyName("enabled_methods")]
        public List<PaymentMethodDto> EnabledMethods { get; set; }
        
        [JsonPropertyName("default_method")]
        public string DefaultMethod { get; set; }
        
        [JsonPropertyName("method_selection_rules")]
        public MethodSelectionRulesDto MethodSelectionRules { get; set; }
    }

    /// <summary>
    /// DTO pour une méthode de paiement
    /// </summary>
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
        
        [JsonPropertyName("app2app_config")]
        public App2AppConfigDto? App2AppConfig { get; set; }
        
        [JsonPropertyName("fatourati_config")]
        public FatouratiConfigDto? FatouratiConfig { get; set; }
        
        [JsonPropertyName("limits")]
        public PaymentLimitsDto Limits { get; set; }
        
        [JsonPropertyName("commission")]
        public CommissionDto Commission { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration App2App
    /// </summary>
    public class App2AppConfigDto
    {
        [JsonPropertyName("monetic_app_package")]
        public string MoneticAppPackage { get; set; }
        
        [JsonPropertyName("monetic_app_version")]
        public string MoneticAppVersion { get; set; }
        
        [JsonPropertyName("fallback_supported")]
        public bool FallbackSupported { get; set; }
        
        [JsonPropertyName("timeout")]
        public int Timeout { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration Fatourati
    /// </summary>
    public class FatouratiConfigDto
    {
        [JsonPropertyName("api_endpoint")]
        public string ApiEndpoint { get; set; }
        
        [JsonPropertyName("timeout")]
        public int Timeout { get; set; }
        
        [JsonPropertyName("retry_count")]
        public int RetryCount { get; set; }
    }

    /// <summary>
    /// DTO pour les limites de paiement
    /// </summary>
    public class PaymentLimitsDto
    {
        [JsonPropertyName("min_amount")]
        public decimal MinAmount { get; set; }
        
        [JsonPropertyName("max_amount")]
        public decimal MaxAmount { get; set; }
        
        [JsonPropertyName("daily_limit")]
        public decimal DailyLimit { get; set; }
        
        [JsonPropertyName("monthly_limit")]
        public decimal MonthlyLimit { get; set; }
    }

    /// <summary>
    /// DTO pour la commission
    /// </summary>
    public class CommissionDto
    {
        [JsonPropertyName("percentage")]
        public decimal Percentage { get; set; }
        
        [JsonPropertyName("fixed_fee")]
        public decimal FixedFee { get; set; }
    }

    /// <summary>
    /// DTO pour les règles de sélection des méthodes
    /// </summary>
    public class MethodSelectionRulesDto
    {
        [JsonPropertyName("auto_select_single_method")]
        public bool AutoSelectSingleMethod { get; set; }
        
        [JsonPropertyName("show_methods_if_multiple")]
        public bool ShowMethodsIfMultiple { get; set; }
        
        [JsonPropertyName("allow_method_switching")]
        public bool AllowMethodSwitching { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration de sécurité
    /// </summary>
    public class SecurityConfigDto
    {
        [JsonPropertyName("authentication")]
        public AuthenticationDto Authentication { get; set; }
        
        [JsonPropertyName("encryption")]
        public EncryptionDto Encryption { get; set; }
        
        [JsonPropertyName("session_management")]
        public SessionManagementDto SessionManagement { get; set; }
    }

    /// <summary>
    /// DTO pour l'authentification
    /// </summary>
    public class AuthenticationDto
    {
        [JsonPropertyName("method")]
        public string Method { get; set; }
        
        [JsonPropertyName("key_rotation_enabled")]
        public bool KeyRotationEnabled { get; set; }
        
        [JsonPropertyName("last_key_rotation")]
        public string LastKeyRotation { get; set; }
        
        [JsonPropertyName("next_key_rotation")]
        public string NextKeyRotation { get; set; }
    }

    /// <summary>
    /// DTO pour le chiffrement
    /// </summary>
    public class EncryptionDto
    {
        [JsonPropertyName("algorithm")]
        public string Algorithm { get; set; }
        
        [JsonPropertyName("key_length")]
        public int KeyLength { get; set; }
        
        [JsonPropertyName("tls_version")]
        public string TlsVersion { get; set; }
    }

    /// <summary>
    /// DTO pour la gestion des sessions
    /// </summary>
    public class SessionManagementDto
    {
        [JsonPropertyName("session_timeout")]
        public int SessionTimeout { get; set; }
        
        [JsonPropertyName("max_concurrent_sessions")]
        public int MaxConcurrentSessions { get; set; }
        
        [JsonPropertyName("auto_logout")]
        public bool AutoLogout { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration d'impression
    /// </summary>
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
    }

    /// <summary>
    /// DTO pour la configuration du créancier
    /// </summary>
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

    /// <summary>
    /// DTO pour les couleurs de marque
    /// </summary>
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

    /// <summary>
    /// DTO pour la typographie
    /// </summary>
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
        public decimal LineHeightTitle { get; set; }
        
        [JsonPropertyName("line_height_body")]
        public decimal LineHeightBody { get; set; }
    }

    /// <summary>
    /// DTO pour les éléments UI
    /// </summary>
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

    /// <summary>
    /// DTO pour les préférences d'affichage
    /// </summary>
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

    /// <summary>
    /// DTO pour la configuration réseau
    /// </summary>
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

    /// <summary>
    /// DTO pour la conformité
    /// </summary>
    public class ComplianceDto
    {
        [JsonPropertyName("pci_dss_compliant")]
        public bool PciDssCompliant { get; set; }
        
        [JsonPropertyName("emv_compliant")]
        public bool EmvCompliant { get; set; }
        
        [JsonPropertyName("local_regulations")]
        public List<string>? LocalRegulations { get; set; }
        
        [JsonPropertyName("last_compliance_check")]
        public string? LastComplianceCheck { get; set; }
    }

    /// <summary>
    /// DTO pour la maintenance
    /// </summary>
    public class MaintenanceDto
    {
        [JsonPropertyName("auto_update_enabled")]
        public bool AutoUpdateEnabled { get; set; }
        
        [JsonPropertyName("update_channel")]
        public string? UpdateChannel { get; set; }
        
        [JsonPropertyName("last_update_check")]
        public string? LastUpdateCheck { get; set; }
        
        [JsonPropertyName("next_update_check")]
        public string? NextUpdateCheck { get; set; }
        
        [JsonPropertyName("maintenance_window")]
        public MaintenanceWindowDto? MaintenanceWindow { get; set; }
    }

    /// <summary>
    /// DTO pour la fenêtre de maintenance
    /// </summary>
    public class MaintenanceWindowDto
    {
        [JsonPropertyName("start_time")]
        public string StartTime { get; set; }
        
        [JsonPropertyName("end_time")]
        public string EndTime { get; set; }
        
        [JsonPropertyName("timezone")]
        public string Timezone { get; set; }
    }

    /// <summary>
    /// DTO pour les métadonnées
    /// </summary>
    public class TpeConfigurationMetadataDto
    {
        [JsonPropertyName("response_timestamp")]
        public string? ResponseTimestamp { get; set; }
        
        [JsonPropertyName("api_version")]
        public string? ApiVersion { get; set; }
        
        [JsonPropertyName("request_id")]
        public string? RequestId { get; set; }
    }
}
