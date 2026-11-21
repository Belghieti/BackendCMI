using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Regression;

/// <summary>
/// Configuration des tests de régression pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de régression
/// </summary>
public static class RegressionTestConfiguration
{
    /// <summary>
    /// Configuration des tests de régression fonctionnelle
    /// </summary>
    public static class FunctionalRegression
    {
        public const int MaxTestExecutionTimeMinutes = 30;
        public const int MaxTestSuiteSize = 1000;
        public const int DefaultParallelism = 4;
        public const int MaxRetryAttempts = 3;
        public const int RetryDelaySeconds = 5;

        public static readonly string[] CriticalTestCategories = {
            "Authentication",
            "Authorization",
            "DataValidation",
            "PaymentProcessing",
            "UserManagement",
            "ConfigurationManagement"
        };

        public static readonly string[] NonCriticalTestCategories = {
            "UI",
            "Reporting",
            "Analytics",
            "Notifications",
            "Logging"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de performance
    /// </summary>
    public static class PerformanceRegression
    {
        public const double MaxPerformanceDegradation = 0.20; // 20%
        public const double MaxMemoryIncrease = 0.10; // 10%
        public const double MaxCpuIncrease = 0.15; // 15%
        public const double MaxResponseTimeIncrease = 0.25; // 25%
        public const double MaxThroughputDecrease = 0.15; // 15%

        public static readonly Dictionary<string, double> PerformanceThresholds = new()
        {
            { "ResponseTime", 150.0 }, // milliseconds
            { "Throughput", 100.0 }, // requests per second
            { "MemoryUsage", 500.0 }, // MB
            { "CpuUsage", 80.0 }, // percentage
            { "ErrorRate", 1.0 } // percentage
        };

        public static readonly string[] PerformanceCriticalEndpoints = {
            "/api/merchant-configuration/actors",
            "/api/merchant-configuration/billers",
            "/api/merchant-configuration/bills",
            "/api/merchant-configuration/auth/login",
            "/api/merchant-configuration/tpe-configuration"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de sécurité
    /// </summary>
    public static class SecurityRegression
    {
        public const int MaxSecurityVulnerabilities = 0;
        public const int MaxAuthenticationFailures = 0;
        public const int MaxAuthorizationFailures = 0;
        public const int MaxDataValidationFailures = 0;
        public const int MaxEncryptionFailures = 0;

        public static readonly string[] SecurityCriticalTests = {
            "AuthenticationTests",
            "AuthorizationTests",
            "DataValidationTests",
            "EncryptionTests",
            "SessionManagementTests",
            "CsrfProtectionTests"
        };

        public static readonly string[] SecurityNonCriticalTests = {
            "LoggingSecurityTests",
            "CacheSecurityTests",
            "FileSecurityTests",
            "NotificationSecurityTests"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de compatibilité
    /// </summary>
    public static class CompatibilityRegression
    {
        public static readonly string[] SupportedBrowsers = {
            "Chrome",
            "Firefox",
            "Edge",
            "Safari"
        };

        public static readonly string[] SupportedOperatingSystems = {
            "Windows",
            "Linux",
            "macOS"
        };

        public static readonly string[] SupportedDatabaseVersions = {
            "PostgreSQL 13+",
            "SQL Server 2019+",
            "MySQL 8.0+"
        };

        public static readonly string[] SupportedNetVersions = {
            "NET 9.0",
            "NET 8.0",
            "NET 7.0"
        };

        public const int MaxCompatibilityIssues = 0;
        public const int MaxBrowserCompatibilityIssues = 0;
        public const int MaxOsCompatibilityIssues = 0;
    }

    /// <summary>
    /// Configuration des tests de régression de données
    /// </summary>
    public static class DataRegression
    {
        public const int MaxDataLossPercentage = 0; // 0% data loss allowed
        public const int MaxDataCorruptionPercentage = 0; // 0% data corruption allowed
        public const int MaxDataInconsistencyPercentage = 0; // 0% data inconsistency allowed
        public const int MaxDataMigrationTimeMinutes = 60;
        public const int MaxDataBackupTimeMinutes = 30;

        public static readonly string[] CriticalDataTables = {
            "Actors",
            "Billers",
            "Bills",
            "PointsOfServices",
            "TerminalTypes",
            "TerminalBrands",
            "TerminalModels"
        };

        public static readonly string[] NonCriticalDataTables = {
            "AuditLogs",
            "Notifications",
            "Cache",
            "Sessions",
            "Tokens"
        };
    }

    /// <summary>
    /// Configuration des tests de régression d'API
    /// </summary>
    public static class ApiRegression
    {
        public const int MaxApiBreakingChanges = 0;
        public const int MaxApiDeprecations = 0;
        public const int MaxApiVersionChanges = 0;
        public const int MaxApiResponseTimeIncrease = 0.25; // 25%
        public const int MaxApiErrorRateIncrease = 0.01; // 1%

        public static readonly string[] CriticalApiEndpoints = {
            "GET /api/merchant-configuration/actors",
            "POST /api/merchant-configuration/actors",
            "PUT /api/merchant-configuration/actors/{id}",
            "DELETE /api/merchant-configuration/actors/{id}",
            "GET /api/merchant-configuration/billers",
            "POST /api/merchant-configuration/billers",
            "GET /api/merchant-configuration/bills",
            "POST /api/merchant-configuration/bills"
        };

        public static readonly string[] NonCriticalApiEndpoints = {
            "GET /api/merchant-configuration/health",
            "GET /api/merchant-configuration/version",
            "GET /api/merchant-configuration/metrics",
            "GET /api/merchant-configuration/logs"
        };
    }

    /// <summary>
    /// Configuration des tests de régression d'intégration
    /// </summary>
    public static class IntegrationRegression
    {
        public const int MaxIntegrationFailures = 0;
        public const int MaxExternalServiceFailures = 0;
        public const int MaxDataSyncFailures = 0;
        public const int MaxMessageQueueFailures = 0;
        public const int MaxCacheFailures = 0;

        public static readonly string[] CriticalIntegrations = {
            "FatouratiIntegration",
            "KeycloakIntegration",
            "DatabaseIntegration",
            "RedisIntegration",
            "MessageQueueIntegration"
        };

        public static readonly string[] NonCriticalIntegrations = {
            "LoggingIntegration",
            "MonitoringIntegration",
            "AnalyticsIntegration",
            "NotificationIntegration"
        };
    }

    /// <summary>
    /// Configuration des tests de régression d'interface utilisateur
    /// </summary>
    public static class UiRegression
    {
        public const int MaxUiBreakingChanges = 0;
        public const int MaxUiLayoutChanges = 0;
        public const int MaxUiFunctionalityChanges = 0;
        public const int MaxUiPerformanceDegradation = 0.20; // 20%
        public const int MaxUiAccessibilityIssues = 0;

        public static readonly string[] CriticalUiPages = {
            "LoginPage",
            "DashboardPage",
            "ActorsPage",
            "BillersPage",
            "BillsPage",
            "ConfigurationPage"
        };

        public static readonly string[] NonCriticalUiPages = {
            "HelpPage",
            "AboutPage",
            "SettingsPage",
            "ProfilePage"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de déploiement
    /// </summary>
    public static class DeploymentRegression
    {
        public const int MaxDeploymentTimeIncrease = 0.30; // 30%
        public const int MaxRollbackTimeIncrease = 0.20; // 20%
        public const int MaxDowntimeIncrease = 0.25; // 25%
        public const int MaxServiceStartupTimeIncrease = 0.25; // 25%
        public const int MaxHealthCheckTimeIncrease = 0.20; // 20%

        public static readonly string[] CriticalDeploymentSteps = {
            "DatabaseMigration",
            "ServiceStartup",
            "HealthCheck",
            "LoadBalancerUpdate",
            "CacheWarmup"
        };

        public static readonly string[] NonCriticalDeploymentSteps = {
            "LoggingConfiguration",
            "MonitoringConfiguration",
            "AnalyticsConfiguration",
            "NotificationConfiguration"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de monitoring
    /// </summary>
    public static class MonitoringRegression
    {
        public const int MaxMonitoringFailures = 0;
        public const int MaxAlertFailures = 0;
        public const int MaxMetricsCollectionFailures = 0;
        public const int MaxLoggingFailures = 0;
        public const int MaxHealthCheckFailures = 0;

        public static readonly string[] CriticalMonitoringComponents = {
            "HealthChecks",
            "MetricsCollection",
            "Alerting",
            "Logging",
            "PerformanceMonitoring"
        };

        public static readonly string[] NonCriticalMonitoringComponents = {
            "Analytics",
            "Reporting",
            "Dashboard",
            "Visualization"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de backup et recovery
    /// </summary>
    public static class BackupRecoveryRegression
    {
        public const int MaxBackupTimeIncrease = 0.25; // 25%
        public const int MaxRecoveryTimeIncrease = 0.30; // 30%
        public const int MaxDataLossIncrease = 0; // 0% data loss allowed
        public const int MaxBackupFailureRate = 0; // 0% backup failures allowed
        public const int MaxRecoveryFailureRate = 0; // 0% recovery failures allowed

        public static readonly string[] CriticalBackupComponents = {
            "DatabaseBackup",
            "ConfigurationBackup",
            "UserDataBackup",
            "SystemBackup"
        };

        public static readonly string[] NonCriticalBackupComponents = {
            "LogBackup",
            "CacheBackup",
            "TempFileBackup"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de conformité
    /// </summary>
    public static class ComplianceRegression
    {
        public const int MaxComplianceViolations = 0;
        public const int MaxAuditFailures = 0;
        public const int MaxDataRetentionViolations = 0;
        public const int MaxPrivacyViolations = 0;
        public const int MaxSecurityViolations = 0;

        public static readonly string[] CriticalComplianceAreas = {
            "DataProtection",
            "Privacy",
            "Security",
            "Audit",
            "Retention"
        };

        public static readonly string[] NonCriticalComplianceAreas = {
            "Documentation",
            "Training",
            "Reporting",
            "Communication"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de localisation
    /// </summary>
    public static class LocalizationRegression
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

        public static readonly string[] CriticalLocalizationComponents = {
            "UserInterface",
            "ErrorMessages",
            "ValidationMessages",
            "NotificationMessages"
        };

        public static readonly string[] NonCriticalLocalizationComponents = {
            "HelpText",
            "Documentation",
            "Tooltips",
            "Placeholders"
        };
    }

    /// <summary>
    /// Configuration des tests de régression d'accessibilité
    /// </summary>
    public static class AccessibilityRegression
    {
        public const int MaxAccessibilityIssues = 0;
        public const int MaxColorContrastIssues = 0;
        public const int MaxKeyboardNavigationIssues = 0;
        public const int MaxScreenReaderIssues = 0;
        public const int MaxFocusManagementIssues = 0;

        public static readonly string[] CriticalAccessibilityComponents = {
            "Navigation",
            "Forms",
            "Buttons",
            "Links",
            "Tables"
        };

        public static readonly string[] NonCriticalAccessibilityComponents = {
            "Images",
            "Videos",
            "Audio",
            "Animations"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de performance mobile
    /// </summary>
    public static class MobilePerformanceRegression
    {
        public const double MaxPageLoadTimeIncrease = 0.25; // 25%
        public const double MaxAppStartupTimeIncrease = 0.30; // 30%
        public const double MaxMemoryUsageIncrease = 0.20; // 20%
        public const double MaxBatteryDrainIncrease = 0.25; // 25%
        public const double MaxNetworkUsageIncrease = 0.20; // 20%

        public static readonly string[] CriticalMobileComponents = {
            "AppStartup",
            "PageLoading",
            "DataSync",
            "OfflineMode",
            "PushNotifications"
        };

        public static readonly string[] NonCriticalMobileComponents = {
            "Animations",
            "Transitions",
            "BackgroundTasks",
            "Analytics"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de sécurité mobile
    /// </summary>
    public static class MobileSecurityRegression
    {
        public const int MaxMobileSecurityIssues = 0;
        public const int MaxBiometricIssues = 0;
        public const int MaxSessionManagementIssues = 0;
        public const int MaxDataEncryptionIssues = 0;
        public const int MaxNetworkSecurityIssues = 0;

        public static readonly string[] CriticalMobileSecurityComponents = {
            "Authentication",
            "Authorization",
            "DataEncryption",
            "NetworkSecurity",
            "SessionManagement"
        };

        public static readonly string[] NonCriticalMobileSecurityComponents = {
            "Logging",
            "Analytics",
            "CrashReporting",
            "PerformanceMonitoring"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de migration
    /// </summary>
    public static class MigrationRegression
    {
        public const int MaxMigrationTimeIncrease = 0.30; // 30%
        public const int MaxDowntimeIncrease = 0.25; // 25%
        public const int MaxDataLossIncrease = 0; // 0% data loss allowed
        public const int MaxMigrationFailureRate = 0; // 0% migration failures allowed
        public const int MaxRollbackTimeIncrease = 0.20; // 20%

        public static readonly string[] CriticalMigrationComponents = {
            "DatabaseMigration",
            "SchemaMigration",
            "DataMigration",
            "ConfigurationMigration"
        };

        public static readonly string[] NonCriticalMigrationComponents = {
            "LogMigration",
            "CacheMigration",
            "TempFileMigration"
        };
    }

    /// <summary>
    /// Configuration des tests de régression de déploiement
    /// </summary>
    public static class DeploymentRegression
    {
        public const int MaxDeploymentTimeIncrease = 0.30; // 30%
        public const int MaxRollbackTimeIncrease = 0.20; // 20%
        public const int MaxDowntimeIncrease = 0.25; // 25%
        public const int MaxServiceStartupTimeIncrease = 0.25; // 25%
        public const int MaxHealthCheckTimeIncrease = 0.20; // 20%

        public static readonly string[] CriticalDeploymentSteps = {
            "DatabaseMigration",
            "ServiceStartup",
            "HealthCheck",
            "LoadBalancerUpdate",
            "CacheWarmup"
        };

        public static readonly string[] NonCriticalDeploymentSteps = {
            "LoggingConfiguration",
            "MonitoringConfiguration",
            "AnalyticsConfiguration",
            "NotificationConfiguration"
        };
    }
}
