using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Localization;

/// <summary>
/// Configuration des tests de localisation pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de localisation
/// </summary>
public static class LocalizationTestConfiguration
{
    /// <summary>
    /// Configuration des tests de localisation de base
    /// </summary>
    public static class BasicLocalization
    {
        public const int MaxLocalizationErrors = 0;
        public const int MaxTranslationErrors = 0;
        public const int MaxCulturalIssues = 0;
        public const int MaxDateFormatIssues = 0;
        public const int MaxNumberFormatIssues = 0;

        public static readonly string[] SupportedLanguages = {
            "en",
            "fr",
            "es",
            "de",
            "it"
        };

        public static readonly string[] SupportedCultures = {
            "en-US",
            "fr-FR",
            "es-ES",
            "de-DE",
            "it-IT"
        };

        public static readonly string[] LocalizationComponents = {
            "UserInterface",
            "ErrorMessages",
            "ValidationMessages",
            "NotificationMessages",
            "HelpText",
            "Documentation",
            "Tooltips",
            "Placeholders"
        };

        public static readonly string[] LocalizationTypes = {
            "UserInterfaceLocalization",
            "ErrorMessagesLocalization",
            "ValidationMessagesLocalization",
            "NotificationMessagesLocalization",
            "HelpTextLocalization",
            "DocumentationLocalization",
            "TooltipsLocalization",
            "PlaceholdersLocalization"
        };

        public const int MaxLocalizationValidationTimeMinutes = 15;
        public const int MaxTranslationValidationTimeMinutes = 10;
        public const int MaxCulturalValidationTimeMinutes = 5;
        public const int MaxDateFormatValidationTimeMinutes = 3;
        public const int MaxNumberFormatValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de localisation d'interface utilisateur
    /// </summary>
    public static class UserInterfaceLocalization
    {
        public const int MaxUiLocalizationErrors = 0;
        public const int MaxUiTranslationErrors = 0;
        public const int MaxUiLayoutIssues = 0;
        public const int MaxUiTextOverflowIssues = 0;
        public const int MaxUiTextTruncationIssues = 0;

        public static readonly string[] UiComponents = {
            "Buttons",
            "Labels",
            "Menus",
            "Dialogs",
            "Forms",
            "Tables",
            "Charts",
            "Navigation"
        };

        public static readonly string[] UiLocalizationTypes = {
            "ButtonLocalization",
            "LabelLocalization",
            "MenuLocalization",
            "DialogLocalization",
            "FormLocalization",
            "TableLocalization",
            "ChartLocalization",
            "NavigationLocalization"
        };

        public static readonly string[] UiValidationTypes = {
            "ButtonValidation",
            "LabelValidation",
            "MenuValidation",
            "DialogValidation",
            "FormValidation",
            "TableValidation",
            "ChartValidation",
            "NavigationValidation"
        };

        public static readonly string[] UiLayoutTypes = {
            "LeftToRight",
            "RightToLeft",
            "TopToBottom",
            "BottomToTop",
            "Horizontal",
            "Vertical",
            "Grid",
            "Flexible"
        };

        public const int MaxUiLocalizationValidationTimeMinutes = 20;
        public const int MaxUiTranslationValidationTimeMinutes = 15;
        public const int MaxUiLayoutValidationTimeMinutes = 10;
        public const int MaxUiTextOverflowValidationTimeMinutes = 5;
        public const int MaxUiTextTruncationValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de localisation de messages d'erreur
    /// </summary>
    public static class ErrorMessageLocalization
    {
        public const int MaxErrorMessageErrors = 0;
        public const int MaxErrorMessageTranslationErrors = 0;
        public const int MaxErrorMessageCulturalIssues = 0;
        public const int MaxErrorMessageContextIssues = 0;
        public const int MaxErrorMessageConsistencyIssues = 0;

        public static readonly string[] ErrorMessageTypes = {
            "ValidationErrors",
            "SystemErrors",
            "NetworkErrors",
            "DatabaseErrors",
            "AuthenticationErrors",
            "AuthorizationErrors",
            "BusinessErrors",
            "CustomErrors"
        };

        public static readonly string[] ErrorMessageCategories = {
            "Critical",
            "High",
            "Medium",
            "Low",
            "Info",
            "Warning",
            "Error",
            "Fatal"
        };

        public static readonly string[] ErrorMessageContexts = {
            "UserInput",
            "SystemOperation",
            "NetworkOperation",
            "DatabaseOperation",
            "AuthenticationOperation",
            "AuthorizationOperation",
            "BusinessOperation",
            "CustomOperation"
        };

        public static readonly string[] ErrorMessageValidationTypes = {
            "ValidationErrorValidation",
            "SystemErrorValidation",
            "NetworkErrorValidation",
            "DatabaseErrorValidation",
            "AuthenticationErrorValidation",
            "AuthorizationErrorValidation",
            "BusinessErrorValidation",
            "CustomErrorValidation"
        };

        public const int MaxErrorMessageValidationTimeMinutes = 25;
        public const int MaxErrorMessageTranslationValidationTimeMinutes = 20;
        public const int MaxErrorMessageCulturalValidationTimeMinutes = 15;
        public const int MaxErrorMessageContextValidationTimeMinutes = 10;
        public const int MaxErrorMessageConsistencyValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de localisation de messages de validation
    /// </summary>
    public static class ValidationMessageLocalization
    {
        public const int MaxValidationMessageErrors = 0;
        public const int MaxValidationMessageTranslationErrors = 0;
        public const int MaxValidationMessageCulturalIssues = 0;
        public const int MaxValidationMessageContextIssues = 0;
        public const int MaxValidationMessageConsistencyIssues = 0;

        public static readonly string[] ValidationMessageTypes = {
            "RequiredFieldValidation",
            "FormatValidation",
            "LengthValidation",
            "RangeValidation",
            "PatternValidation",
            "CustomValidation",
            "BusinessValidation",
            "DataValidation"
        };

        public static readonly string[] ValidationMessageCategories = {
            "InputValidation",
            "DataValidation",
            "BusinessValidation",
            "FormatValidation",
            "LengthValidation",
            "RangeValidation",
            "PatternValidation",
            "CustomValidation"
        };

        public static readonly string[] ValidationMessageContexts = {
            "FormInput",
            "DataEntry",
            "BusinessRule",
            "FormatRule",
            "LengthRule",
            "RangeRule",
            "PatternRule",
            "CustomRule"
        };

        public static readonly string[] ValidationMessageValidationTypes = {
            "RequiredFieldValidation",
            "FormatValidation",
            "LengthValidation",
            "RangeValidation",
            "PatternValidation",
            "CustomValidation",
            "BusinessValidation",
            "DataValidation"
        };

        public const int MaxValidationMessageValidationTimeMinutes = 30;
        public const int MaxValidationMessageTranslationValidationTimeMinutes = 25;
        public const int MaxValidationMessageCulturalValidationTimeMinutes = 20;
        public const int MaxValidationMessageContextValidationTimeMinutes = 15;
        public const int MaxValidationMessageConsistencyValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de localisation de messages de notification
    /// </summary>
    public static class NotificationMessageLocalization
    {
        public const int MaxNotificationMessageErrors = 0;
        public const int MaxNotificationMessageTranslationErrors = 0;
        public const int MaxNotificationMessageCulturalIssues = 0;
        public const int MaxNotificationMessageContextIssues = 0;
        public const int MaxNotificationMessageConsistencyIssues = 0;

        public static readonly string[] NotificationMessageTypes = {
            "SuccessNotifications",
            "ErrorNotifications",
            "WarningNotifications",
            "InfoNotifications",
            "ProgressNotifications",
            "StatusNotifications",
            "AlertNotifications",
            "CustomNotifications"
        };

        public static readonly string[] NotificationMessageCategories = {
            "SystemNotifications",
            "UserNotifications",
            "BusinessNotifications",
            "SecurityNotifications",
            "PerformanceNotifications",
            "ComplianceNotifications",
            "CustomNotifications"
        };

        public static readonly string[] NotificationMessageContexts = {
            "SystemOperation",
            "UserAction",
            "BusinessProcess",
            "SecurityEvent",
            "PerformanceEvent",
            "ComplianceEvent",
            "CustomEvent"
        };

        public static readonly string[] NotificationMessageValidationTypes = {
            "SuccessNotificationValidation",
            "ErrorNotificationValidation",
            "WarningNotificationValidation",
            "InfoNotificationValidation",
            "ProgressNotificationValidation",
            "StatusNotificationValidation",
            "AlertNotificationValidation",
            "CustomNotificationValidation"
        };

        public const int MaxNotificationMessageValidationTimeMinutes = 35;
        public const int MaxNotificationMessageTranslationValidationTimeMinutes = 30;
        public const int MaxNotificationMessageCulturalValidationTimeMinutes = 25;
        public const int MaxNotificationMessageContextValidationTimeMinutes = 20;
        public const int MaxNotificationMessageConsistencyValidationTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests de localisation de texte d'aide
    /// </summary>
    public static class HelpTextLocalization
    {
        public const int MaxHelpTextErrors = 0;
        public const int MaxHelpTextTranslationErrors = 0;
        public const int MaxHelpTextCulturalIssues = 0;
        public const int MaxHelpTextContextIssues = 0;
        public const int MaxHelpTextConsistencyIssues = 0;

        public static readonly string[] HelpTextTypes = {
            "Tooltips",
            "HelpMessages",
            "Instructions",
            "Guidelines",
            "Tutorials",
            "Documentation",
            "FAQs",
            "CustomHelp"
        };

        public static readonly string[] HelpTextCategories = {
            "UserHelp",
            "SystemHelp",
            "BusinessHelp",
            "TechnicalHelp",
            "AdministrativeHelp",
            "CustomHelp"
        };

        public static readonly string[] HelpTextContexts = {
            "UserInterface",
            "SystemOperation",
            "BusinessProcess",
            "TechnicalOperation",
            "AdministrativeOperation",
            "CustomOperation"
        };

        public static readonly string[] HelpTextValidationTypes = {
            "TooltipValidation",
            "HelpMessageValidation",
            "InstructionValidation",
            "GuidelineValidation",
            "TutorialValidation",
            "DocumentationValidation",
            "FAQValidation",
            "CustomHelpValidation"
        };

        public const int MaxHelpTextValidationTimeMinutes = 40;
        public const int MaxHelpTextTranslationValidationTimeMinutes = 35;
        public const int MaxHelpTextCulturalValidationTimeMinutes = 30;
        public const int MaxHelpTextContextValidationTimeMinutes = 25;
        public const int MaxHelpTextConsistencyValidationTimeMinutes = 20;
    }

    /// <summary>
    /// Configuration des tests de localisation de documentation
    /// </summary>
    public static class DocumentationLocalization
    {
        public const int MaxDocumentationErrors = 0;
        public const int MaxDocumentationTranslationErrors = 0;
        public const int MaxDocumentationCulturalIssues = 0;
        public const int MaxDocumentationContextIssues = 0;
        public const int MaxDocumentationConsistencyIssues = 0;

        public static readonly string[] DocumentationTypes = {
            "UserManuals",
            "TechnicalDocumentation",
            "API Documentation",
            "BusinessDocumentation",
            "AdministrativeDocumentation",
            "CustomDocumentation"
        };

        public static readonly string[] DocumentationCategories = {
            "UserDocumentation",
            "TechnicalDocumentation",
            "BusinessDocumentation",
            "AdministrativeDocumentation",
            "CustomDocumentation"
        };

        public static readonly string[] DocumentationContexts = {
            "UserInterface",
            "SystemOperation",
            "BusinessProcess",
            "TechnicalOperation",
            "AdministrativeOperation",
            "CustomOperation"
        };

        public static readonly string[] DocumentationValidationTypes = {
            "UserManualValidation",
            "TechnicalDocumentationValidation",
            "APIDocumentationValidation",
            "BusinessDocumentationValidation",
            "AdministrativeDocumentationValidation",
            "CustomDocumentationValidation"
        };

        public const int MaxDocumentationValidationTimeMinutes = 45;
        public const int MaxDocumentationTranslationValidationTimeMinutes = 40;
        public const int MaxDocumentationCulturalValidationTimeMinutes = 35;
        public const int MaxDocumentationContextValidationTimeMinutes = 30;
        public const int MaxDocumentationConsistencyValidationTimeMinutes = 25;
    }

    /// <summary>
    /// Configuration des tests de localisation de formatage
    /// </summary>
    public static class FormattingLocalization
    {
        public const int MaxFormattingErrors = 0;
        public const int MaxDateFormatErrors = 0;
        public const int MaxNumberFormatErrors = 0;
        public const int MaxCurrencyFormatErrors = 0;
        public const int MaxTimeFormatErrors = 0;

        public static readonly string[] FormattingTypes = {
            "DateFormat",
            "NumberFormat",
            "CurrencyFormat",
            "TimeFormat",
            "PercentageFormat",
            "CustomFormat"
        };

        public static readonly string[] FormattingCategories = {
            "Date",
            "Number",
            "Currency",
            "Time",
            "Percentage",
            "Custom"
        };

        public static readonly string[] FormattingContexts = {
            "UserInterface",
            "DataDisplay",
            "Reports",
            "Forms",
            "Tables",
            "Custom"
        };

        public static readonly string[] FormattingValidationTypes = {
            "DateFormatValidation",
            "NumberFormatValidation",
            "CurrencyFormatValidation",
            "TimeFormatValidation",
            "PercentageFormatValidation",
            "CustomFormatValidation"
        };

        public const int MaxFormattingValidationTimeMinutes = 20;
        public const int MaxDateFormatValidationTimeMinutes = 10;
        public const int MaxNumberFormatValidationTimeMinutes = 10;
        public const int MaxCurrencyFormatValidationTimeMinutes = 15;
        public const int MaxTimeFormatValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de localisation de culture
    /// </summary>
    public static class CulturalLocalization
    {
        public const int MaxCulturalErrors = 0;
        public const int MaxCulturalTranslationErrors = 0;
        public const int MaxCulturalContextIssues = 0;
        public const int MaxCulturalConsistencyIssues = 0;
        public const int MaxCulturalSensitivityIssues = 0;

        public static readonly string[] CulturalTypes = {
            "Language",
            "Region",
            "Currency",
            "TimeZone",
            "Calendar",
            "Custom"
        };

        public static readonly string[] CulturalCategories = {
            "Language",
            "Region",
            "Currency",
            "TimeZone",
            "Calendar",
            "Custom"
        };

        public static readonly string[] CulturalContexts = {
            "UserInterface",
            "DataDisplay",
            "Reports",
            "Forms",
            "Tables",
            "Custom"
        };

        public static readonly string[] CulturalValidationTypes = {
            "LanguageValidation",
            "RegionValidation",
            "CurrencyValidation",
            "TimeZoneValidation",
            "CalendarValidation",
            "CustomValidation"
        };

        public const int MaxCulturalValidationTimeMinutes = 25;
        public const int MaxCulturalTranslationValidationTimeMinutes = 20;
        public const int MaxCulturalContextValidationTimeMinutes = 15;
        public const int MaxCulturalConsistencyValidationTimeMinutes = 10;
        public const int MaxCulturalSensitivityValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de localisation de performance
    /// </summary>
    public static class PerformanceLocalization
    {
        public const int MaxLocalizationPerformanceDegradation = 0.10; // 10%
        public const int MaxTranslationPerformanceDegradation = 0.15; // 15%
        public const int MaxFormattingPerformanceDegradation = 0.05; // 5%
        public const int MaxCulturalPerformanceDegradation = 0.08; // 8%
        public const int MaxLocalizationMemoryIncrease = 0.05; // 5%

        public static readonly string[] PerformanceMetrics = {
            "ResponseTime",
            "Throughput",
            "MemoryUsage",
            "CpuUsage",
            "DiskUsage",
            "NetworkUsage",
            "ErrorRate",
            "Availability"
        };

        public static readonly string[] PerformanceValidationTypes = {
            "LocalizationPerformanceValidation",
            "TranslationPerformanceValidation",
            "FormattingPerformanceValidation",
            "CulturalPerformanceValidation",
            "CustomPerformanceValidation"
        };

        public static readonly string[] PerformanceCriticalComponents = {
            "UserInterface",
            "ErrorMessages",
            "ValidationMessages",
            "NotificationMessages",
            "HelpText",
            "Documentation",
            "Tooltips",
            "Placeholders"
        };

        public const int MaxPerformanceValidationTimeMinutes = 30;
        public const int MaxLocalizationPerformanceValidationTimeMinutes = 25;
        public const int MaxTranslationPerformanceValidationTimeMinutes = 20;
        public const int MaxFormattingPerformanceValidationTimeMinutes = 15;
        public const int MaxCulturalPerformanceValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de localisation de sécurité
    /// </summary>
    public static class SecurityLocalization
    {
        public const int MaxSecurityLocalizationErrors = 0;
        public const int MaxSecurityTranslationErrors = 0;
        public const int MaxSecurityCulturalIssues = 0;
        public const int MaxSecurityContextIssues = 0;
        public const int MaxSecurityConsistencyIssues = 0;

        public static readonly string[] SecurityLocalizationTypes = {
            "AuthenticationMessages",
            "AuthorizationMessages",
            "SecurityAlerts",
            "SecurityWarnings",
            "SecurityNotifications",
            "SecurityHelp",
            "SecurityDocumentation",
            "CustomSecurityMessages"
        };

        public static readonly string[] SecurityLocalizationCategories = {
            "Authentication",
            "Authorization",
            "SecurityAlerts",
            "SecurityWarnings",
            "SecurityNotifications",
            "SecurityHelp",
            "SecurityDocumentation",
            "CustomSecurity"
        };

        public static readonly string[] SecurityLocalizationContexts = {
            "AuthenticationOperation",
            "AuthorizationOperation",
            "SecurityEvent",
            "SecurityWarning",
            "SecurityNotification",
            "SecurityHelp",
            "SecurityDocumentation",
            "CustomSecurityEvent"
        };

        public static readonly string[] SecurityLocalizationValidationTypes = {
            "AuthenticationMessageValidation",
            "AuthorizationMessageValidation",
            "SecurityAlertValidation",
            "SecurityWarningValidation",
            "SecurityNotificationValidation",
            "SecurityHelpValidation",
            "SecurityDocumentationValidation",
            "CustomSecurityMessageValidation"
        };

        public const int MaxSecurityLocalizationValidationTimeMinutes = 35;
        public const int MaxSecurityTranslationValidationTimeMinutes = 30;
        public const int MaxSecurityCulturalValidationTimeMinutes = 25;
        public const int MaxSecurityContextValidationTimeMinutes = 20;
        public const int MaxSecurityConsistencyValidationTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests de localisation de conformité
    /// </summary>
    public static class ComplianceLocalization
    {
        public const int MaxComplianceLocalizationErrors = 0;
        public const int MaxComplianceTranslationErrors = 0;
        public const int MaxComplianceCulturalIssues = 0;
        public const int MaxComplianceContextIssues = 0;
        public const int MaxComplianceConsistencyIssues = 0;

        public static readonly string[] ComplianceLocalizationTypes = {
            "DataProtectionMessages",
            "PrivacyMessages",
            "SecurityMessages",
            "AuditMessages",
            "RetentionMessages",
            "AccessMessages",
            "PortabilityMessages",
            "ErasureMessages"
        };

        public static readonly string[] ComplianceLocalizationCategories = {
            "DataProtection",
            "Privacy",
            "Security",
            "Audit",
            "Retention",
            "Access",
            "Portability",
            "Erasure"
        };

        public static readonly string[] ComplianceLocalizationContexts = {
            "DataProtectionOperation",
            "PrivacyOperation",
            "SecurityOperation",
            "AuditOperation",
            "RetentionOperation",
            "AccessOperation",
            "PortabilityOperation",
            "ErasureOperation"
        };

        public static readonly string[] ComplianceLocalizationValidationTypes = {
            "DataProtectionMessageValidation",
            "PrivacyMessageValidation",
            "SecurityMessageValidation",
            "AuditMessageValidation",
            "RetentionMessageValidation",
            "AccessMessageValidation",
            "PortabilityMessageValidation",
            "ErasureMessageValidation"
        };

        public const int MaxComplianceLocalizationValidationTimeMinutes = 40;
        public const int MaxComplianceTranslationValidationTimeMinutes = 35;
        public const int MaxComplianceCulturalValidationTimeMinutes = 30;
        public const int MaxComplianceContextValidationTimeMinutes = 25;
        public const int MaxComplianceConsistencyValidationTimeMinutes = 20;
    }
}
