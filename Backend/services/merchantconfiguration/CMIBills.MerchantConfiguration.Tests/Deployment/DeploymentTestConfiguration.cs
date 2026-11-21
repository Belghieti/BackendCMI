using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Deployment;

/// <summary>
/// Configuration des tests de déploiement pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de déploiement
/// </summary>
public static class DeploymentTestConfiguration
{
    /// <summary>
    /// Configuration des tests de déploiement d'application
    /// </summary>
    public static class ApplicationDeployment
    {
        public const int MaxDeploymentTimeMinutes = 30;
        public const int MaxRollbackTimeMinutes = 10;
        public const int MaxServiceStartupTimeMinutes = 5;
        public const int MaxHealthCheckTimeMinutes = 2;
        public const int MaxConfigurationUpdateTimeMinutes = 5;

        public static readonly string[] CriticalServices = {
            "MerchantConfigurationService",
            "AuthenticationService",
            "PaymentService",
            "NotificationService",
            "AuditService"
        };

        public static readonly string[] NonCriticalServices = {
            "LoggingService",
            "MonitoringService",
            "AnalyticsService",
            "ReportingService",
            "CacheService"
        };

        public static readonly string[] DeploymentStrategies = {
            "BlueGreen",
            "Canary",
            "Rolling",
            "Recreate",
            "Ramped"
        };

        public static readonly string[] DeploymentPhases = {
            "PreDeployment",
            "Deployment",
            "PostDeployment",
            "Validation",
            "Rollback"
        };

        public const int MaxServiceDowntimeMinutes = 5;
        public const int MaxConfigurationSyncTimeMinutes = 10;
        public const int MaxServiceDiscoveryTimeMinutes = 2;
        public const int MaxLoadBalancerUpdateTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de déploiement d'infrastructure
    /// </summary>
    public static class InfrastructureDeployment
    {
        public const int MaxInfrastructureDeploymentTimeMinutes = 180;
        public const int MaxNetworkDeploymentTimeMinutes = 60;
        public const int MaxStorageDeploymentTimeMinutes = 120;
        public const int MaxComputeDeploymentTimeMinutes = 90;
        public const int MaxSecurityDeploymentTimeMinutes = 45;

        public static readonly string[] InfrastructureComponents = {
            "Compute",
            "Storage",
            "Network",
            "Security",
            "Monitoring",
            "Logging",
            "Backup",
            "DisasterRecovery"
        };

        public static readonly string[] DeploymentTargets = {
            "OnPremise",
            "Cloud",
            "Hybrid",
            "MultiCloud",
            "Edge"
        };

        public static readonly string[] DeploymentTools = {
            "Terraform",
            "Ansible",
            "Chef",
            "Puppet",
            "Kubernetes",
            "Docker",
            "AzureDevOps",
            "Jenkins"
        };

        public static readonly string[] DeploymentPhases = {
            "Assessment",
            "Planning",
            "Deployment",
            "Validation",
            "Optimization"
        };

        public const int MaxInfrastructureDowntimeMinutes = 30;
        public const int MaxNetworkReconfigurationTimeMinutes = 15;
        public const int MaxStorageReconfigurationTimeMinutes = 45;
        public const int MaxSecurityReconfigurationTimeMinutes = 20;
    }

    /// <summary>
    /// Configuration des tests de déploiement de base de données
    /// </summary>
    public static class DatabaseDeployment
    {
        public const int MaxDatabaseDeploymentTimeMinutes = 60;
        public const int MaxSchemaDeploymentTimeMinutes = 30;
        public const int MaxDataDeploymentTimeMinutes = 45;
        public const int MaxIndexDeploymentTimeMinutes = 20;
        public const int MaxConstraintDeploymentTimeMinutes = 15;

        public static readonly string[] DatabaseComponents = {
            "Schema",
            "Data",
            "Indexes",
            "Constraints",
            "Views",
            "Procedures",
            "Functions",
            "Triggers"
        };

        public static readonly string[] DeploymentStrategies = {
            "BigBang",
            "BlueGreen",
            "Canary",
            "Rolling",
            "DatabasePerTenant",
            "SchemaPerTenant",
            "TablePerTenant"
        };

        public static readonly string[] DeploymentPhases = {
            "PreDeployment",
            "Deployment",
            "PostDeployment",
            "Validation",
            "Rollback"
        };

        public static readonly string[] CriticalTables = {
            "Actors",
            "Billers",
            "Bills",
            "PointsOfServices",
            "TerminalTypes",
            "TerminalBrands",
            "TerminalModels",
            "ActorTypes",
            "OperatorTypes",
            "PdvTypes"
        };

        public const int MaxDatabaseDowntimeMinutes = 10;
        public const int MaxSchemaValidationTimeMinutes = 15;
        public const int MaxDataValidationTimeMinutes = 30;
        public const int MaxIndexValidationTimeMinutes = 10;
        public const int MaxConstraintValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de déploiement de configuration
    /// </summary>
    public static class ConfigurationDeployment
    {
        public const int MaxConfigurationDeploymentTimeMinutes = 30;
        public const int MaxConfigurationValidationTimeMinutes = 15;
        public const int MaxConfigurationSyncTimeMinutes = 10;
        public const int MaxConfigurationBackupTimeMinutes = 5;
        public const int MaxConfigurationRollbackTimeMinutes = 10;

        public static readonly string[] ConfigurationTypes = {
            "ApplicationConfiguration",
            "DatabaseConfiguration",
            "NetworkConfiguration",
            "SecurityConfiguration",
            "MonitoringConfiguration",
            "LoggingConfiguration",
            "CacheConfiguration",
            "QueueConfiguration"
        };

        public static readonly string[] ConfigurationSources = {
            "ConfigurationFiles",
            "EnvironmentVariables",
            "CommandLineArguments",
            "ConfigurationService",
            "SecretManagement",
            "FeatureFlags",
            "RuntimeConfiguration",
            "DynamicConfiguration"
        };

        public static readonly string[] ConfigurationTargets = {
            "Development",
            "Staging",
            "Production",
            "Testing",
            "DisasterRecovery"
        };

        public static readonly string[] ConfigurationValidationTypes = {
            "SchemaValidation",
            "ValueValidation",
            "DependencyValidation",
            "SecurityValidation",
            "PerformanceValidation"
        };

        public const int MaxConfigurationFileSizeMB = 10;
        public const int MaxConfigurationParameterCount = 1000;
        public const int MaxConfigurationDependencyDepth = 10;
        public const int MaxConfigurationValidationTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests de déploiement de sécurité
    /// </summary>
    public static class SecurityDeployment
    {
        public const int MaxSecurityDeploymentTimeMinutes = 60;
        public const int MaxCertificateDeploymentTimeMinutes = 30;
        public const int MaxKeyDeploymentTimeMinutes = 45;
        public const int MaxPolicyDeploymentTimeMinutes = 20;
        public const int MaxAccessControlDeploymentTimeMinutes = 25;

        public static readonly string[] SecurityComponents = {
            "Certificates",
            "Keys",
            "Policies",
            "AccessControl",
            "Authentication",
            "Authorization",
            "Encryption",
            "Audit"
        };

        public static readonly string[] SecurityDeploymentTypes = {
            "CertificateDeployment",
            "KeyDeployment",
            "PolicyDeployment",
            "AccessControlDeployment",
            "AuthenticationDeployment",
            "AuthorizationDeployment",
            "EncryptionDeployment",
            "AuditDeployment"
        };

        public static readonly string[] SecurityValidationTypes = {
            "CertificateValidation",
            "KeyValidation",
            "PolicyValidation",
            "AccessControlValidation",
            "AuthenticationValidation",
            "AuthorizationValidation",
            "EncryptionValidation",
            "AuditValidation"
        };

        public static readonly string[] SecurityDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxSecurityDowntimeMinutes = 15;
        public const int MaxCertificateValidationTimeMinutes = 10;
        public const int MaxKeyValidationTimeMinutes = 15;
        public const int MaxPolicyValidationTimeMinutes = 5;
        public const int MaxAccessControlValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de déploiement de monitoring
    /// </summary>
    public static class MonitoringDeployment
    {
        public const int MaxMonitoringDeploymentTimeMinutes = 45;
        public const int MaxMetricsDeploymentTimeMinutes = 30;
        public const int MaxLogsDeploymentTimeMinutes = 60;
        public const int MaxAlertsDeploymentTimeMinutes = 20;
        public const int MaxDashboardsDeploymentTimeMinutes = 25;

        public static readonly string[] MonitoringComponents = {
            "Metrics",
            "Logs",
            "Alerts",
            "Dashboards",
            "Reports",
            "Traces",
            "Profiles",
            "HealthChecks"
        };

        public static readonly string[] MonitoringDeploymentTypes = {
            "MetricsDeployment",
            "LogsDeployment",
            "AlertsDeployment",
            "DashboardsDeployment",
            "ReportsDeployment",
            "TracesDeployment",
            "ProfilesDeployment",
            "HealthChecksDeployment"
        };

        public static readonly string[] MonitoringValidationTypes = {
            "MetricsValidation",
            "LogsValidation",
            "AlertsValidation",
            "DashboardsValidation",
            "ReportsValidation",
            "TracesValidation",
            "ProfilesValidation",
            "HealthChecksValidation"
        };

        public static readonly string[] MonitoringDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxMonitoringDowntimeMinutes = 10;
        public const int MaxMetricsValidationTimeMinutes = 5;
        public const int MaxLogsValidationTimeMinutes = 10;
        public const int MaxAlertsValidationTimeMinutes = 3;
        public const int MaxDashboardsValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de déploiement de backup
    /// </summary>
    public static class BackupDeployment
    {
        public const int MaxBackupDeploymentTimeMinutes = 90;
        public const int MaxBackupValidationTimeMinutes = 30;
        public const int MaxBackupRestoreTimeMinutes = 60;
        public const int MaxBackupSyncTimeMinutes = 45;
        public const int MaxBackupCleanupTimeMinutes = 15;

        public static readonly string[] BackupTypes = {
            "FullBackup",
            "IncrementalBackup",
            "DifferentialBackup",
            "SnapshotBackup",
            "ContinuousBackup"
        };

        public static readonly string[] BackupTargets = {
            "LocalStorage",
            "NetworkStorage",
            "CloudStorage",
            "TapeStorage",
            "OpticalStorage"
        };

        public static readonly string[] BackupValidationTypes = {
            "IntegrityValidation",
            "CompletenessValidation",
            "AccessibilityValidation",
            "RecoveryValidation",
            "PerformanceValidation"
        };

        public static readonly string[] BackupDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxBackupSizeGB = 1000;
        public const int MaxBackupTransferRateMBps = 50;
        public const int MaxBackupCompressionRatio = 0.3;
        public const int MaxBackupEncryptionTimeMinutes = 20;
    }

    /// <summary>
    /// Configuration des tests de déploiement de disaster recovery
    /// </summary>
    public static class DisasterRecoveryDeployment
    {
        public const int MaxDisasterRecoveryDeploymentTimeMinutes = 120;
        public const int MaxFailoverTimeMinutes = 30;
        public const int MaxFailbackTimeMinutes = 45;
        public const int MaxRecoveryTimeMinutes = 60;
        public const int MaxValidationTimeMinutes = 30;

        public static readonly string[] DisasterRecoveryComponents = {
            "PrimarySite",
            "SecondarySite",
            "TertiarySite",
            "CloudSite",
            "EdgeSite"
        };

        public static readonly string[] DisasterRecoveryTypes = {
            "HotStandby",
            "WarmStandby",
            "ColdStandby",
            "ActiveActive",
            "ActivePassive"
        };

        public static readonly string[] DisasterRecoveryValidationTypes = {
            "FailoverValidation",
            "FailbackValidation",
            "RecoveryValidation",
            "DataIntegrityValidation",
            "PerformanceValidation"
        };

        public static readonly string[] DisasterRecoveryDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxDisasterRecoveryDowntimeMinutes = 60;
        public const int MaxFailoverValidationTimeMinutes = 15;
        public const int MaxFailbackValidationTimeMinutes = 20;
        public const int MaxRecoveryValidationTimeMinutes = 25;
        public const int MaxDataIntegrityValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de déploiement de performance
    /// </summary>
    public static class PerformanceDeployment
    {
        public const double MaxPerformanceDegradation = 0.20; // 20%
        public const double MaxMemoryIncrease = 0.15; // 15%
        public const double MaxCpuIncrease = 0.10; // 10%
        public const double MaxResponseTimeIncrease = 0.25; // 25%
        public const double MaxThroughputDecrease = 0.15; // 15%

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
            "LoadTesting",
            "StressTesting",
            "VolumeTesting",
            "SpikeTesting",
            "EnduranceTesting"
        };

        public static readonly string[] PerformanceDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public static readonly string[] PerformanceCriticalEndpoints = {
            "/api/merchant-configuration/actors",
            "/api/merchant-configuration/billers",
            "/api/merchant-configuration/bills",
            "/api/merchant-configuration/auth/login",
            "/api/merchant-configuration/tpe-configuration"
        };

        public const int MaxPerformanceValidationTimeMinutes = 60;
        public const int MaxLoadTestingTimeMinutes = 30;
        public const int MaxStressTestingTimeMinutes = 45;
        public const int MaxVolumeTestingTimeMinutes = 60;
        public const int MaxSpikeTestingTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests de déploiement de conformité
    /// </summary>
    public static class ComplianceDeployment
    {
        public const int MaxComplianceDeploymentTimeMinutes = 90;
        public const int MaxAuditDeploymentTimeMinutes = 60;
        public const int MaxPolicyDeploymentTimeMinutes = 30;
        public const int MaxDataRetentionDeploymentTimeMinutes = 45;
        public const int MaxSecurityDeploymentTimeMinutes = 75;

        public static readonly string[] ComplianceAreas = {
            "DataProtection",
            "Privacy",
            "Security",
            "Audit",
            "Retention",
            "Access",
            "Portability",
            "Erasure"
        };

        public static readonly string[] ComplianceDeploymentTypes = {
            "DataProtectionDeployment",
            "PrivacyDeployment",
            "SecurityDeployment",
            "AuditDeployment",
            "RetentionDeployment",
            "AccessDeployment",
            "PortabilityDeployment",
            "ErasureDeployment"
        };

        public static readonly string[] ComplianceValidationTypes = {
            "DataProtectionValidation",
            "PrivacyValidation",
            "SecurityValidation",
            "AuditValidation",
            "RetentionValidation",
            "AccessValidation",
            "PortabilityValidation",
            "ErasureValidation"
        };

        public static readonly string[] ComplianceDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxComplianceValidationTimeMinutes = 45;
        public const int MaxAuditValidationTimeMinutes = 30;
        public const int MaxPolicyValidationTimeMinutes = 15;
        public const int MaxDataRetentionValidationTimeMinutes = 20;
        public const int MaxSecurityValidationTimeMinutes = 25;
    }

    /// <summary>
    /// Configuration des tests de déploiement de localisation
    /// </summary>
    public static class LocalizationDeployment
    {
        public const int MaxLocalizationDeploymentTimeMinutes = 30;
        public const int MaxTranslationDeploymentTimeMinutes = 20;
        public const int MaxCulturalDeploymentTimeMinutes = 15;
        public const int MaxDateFormatDeploymentTimeMinutes = 10;
        public const int MaxNumberFormatDeploymentTimeMinutes = 10;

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

        public static readonly string[] LocalizationDeploymentTypes = {
            "UserInterfaceDeployment",
            "ErrorMessagesDeployment",
            "ValidationMessagesDeployment",
            "NotificationMessagesDeployment",
            "HelpTextDeployment",
            "DocumentationDeployment",
            "TooltipsDeployment",
            "PlaceholdersDeployment"
        };

        public const int MaxLocalizationValidationTimeMinutes = 15;
        public const int MaxTranslationValidationTimeMinutes = 10;
        public const int MaxCulturalValidationTimeMinutes = 5;
        public const int MaxDateFormatValidationTimeMinutes = 3;
        public const int MaxNumberFormatValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de déploiement d'accessibilité
    /// </summary>
    public static class AccessibilityDeployment
    {
        public const int MaxAccessibilityDeploymentTimeMinutes = 20;
        public const int MaxColorContrastDeploymentTimeMinutes = 5;
        public const int MaxKeyboardNavigationDeploymentTimeMinutes = 10;
        public const int MaxScreenReaderDeploymentTimeMinutes = 8;
        public const int MaxFocusManagementDeploymentTimeMinutes = 7;

        public static readonly string[] AccessibilityComponents = {
            "Navigation",
            "Forms",
            "Buttons",
            "Links",
            "Tables",
            "Images",
            "Videos",
            "Audio",
            "Animations"
        };

        public static readonly string[] AccessibilityDeploymentTypes = {
            "NavigationDeployment",
            "FormsDeployment",
            "ButtonsDeployment",
            "LinksDeployment",
            "TablesDeployment",
            "ImagesDeployment",
            "VideosDeployment",
            "AudioDeployment",
            "AnimationsDeployment"
        };

        public static readonly string[] AccessibilityValidationTypes = {
            "NavigationValidation",
            "FormsValidation",
            "ButtonsValidation",
            "LinksValidation",
            "TablesValidation",
            "ImagesValidation",
            "VideosValidation",
            "AudioValidation",
            "AnimationsValidation"
        };

        public static readonly string[] AccessibilityDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxAccessibilityValidationTimeMinutes = 10;
        public const int MaxColorContrastValidationTimeMinutes = 2;
        public const int MaxKeyboardNavigationValidationTimeMinutes = 5;
        public const int MaxScreenReaderValidationTimeMinutes = 3;
        public const int MaxFocusManagementValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de déploiement de performance mobile
    /// </summary>
    public static class MobilePerformanceDeployment
    {
        public const double MaxPageLoadTimeIncrease = 0.25; // 25%
        public const double MaxAppStartupTimeIncrease = 0.30; // 30%
        public const double MaxMemoryUsageIncrease = 0.20; // 20%
        public const double MaxBatteryDrainIncrease = 0.25; // 25%
        public const double MaxNetworkUsageIncrease = 0.20; // 20%

        public static readonly string[] MobileComponents = {
            "AppStartup",
            "PageLoading",
            "DataSync",
            "OfflineMode",
            "PushNotifications",
            "Animations",
            "Transitions",
            "BackgroundTasks",
            "Analytics"
        };

        public static readonly string[] MobileDeploymentTypes = {
            "AppStartupDeployment",
            "PageLoadingDeployment",
            "DataSyncDeployment",
            "OfflineModeDeployment",
            "PushNotificationsDeployment",
            "AnimationsDeployment",
            "TransitionsDeployment",
            "BackgroundTasksDeployment",
            "AnalyticsDeployment"
        };

        public static readonly string[] MobileValidationTypes = {
            "AppStartupValidation",
            "PageLoadingValidation",
            "DataSyncValidation",
            "OfflineModeValidation",
            "PushNotificationsValidation",
            "AnimationsValidation",
            "TransitionsValidation",
            "BackgroundTasksValidation",
            "AnalyticsValidation"
        };

        public static readonly string[] MobileDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxMobileValidationTimeMinutes = 30;
        public const int MaxAppStartupValidationTimeMinutes = 10;
        public const int MaxPageLoadingValidationTimeMinutes = 15;
        public const int MaxDataSyncValidationTimeMinutes = 20;
        public const int MaxOfflineModeValidationTimeMinutes = 25;
    }

    /// <summary>
    /// Configuration des tests de déploiement de sécurité mobile
    /// </summary>
    public static class MobileSecurityDeployment
    {
        public const int MaxMobileSecurityDeploymentTimeMinutes = 45;
        public const int MaxBiometricDeploymentTimeMinutes = 20;
        public const int MaxSessionManagementDeploymentTimeMinutes = 25;
        public const int MaxDataEncryptionDeploymentTimeMinutes = 30;
        public const int MaxNetworkSecurityDeploymentTimeMinutes = 35;

        public static readonly string[] MobileSecurityComponents = {
            "Authentication",
            "Authorization",
            "DataEncryption",
            "NetworkSecurity",
            "SessionManagement",
            "Biometric",
            "Logging",
            "Analytics",
            "CrashReporting",
            "PerformanceMonitoring"
        };

        public static readonly string[] MobileSecurityDeploymentTypes = {
            "AuthenticationDeployment",
            "AuthorizationDeployment",
            "DataEncryptionDeployment",
            "NetworkSecurityDeployment",
            "SessionManagementDeployment",
            "BiometricDeployment",
            "LoggingDeployment",
            "AnalyticsDeployment",
            "CrashReportingDeployment",
            "PerformanceMonitoringDeployment"
        };

        public static readonly string[] MobileSecurityValidationTypes = {
            "AuthenticationValidation",
            "AuthorizationValidation",
            "DataEncryptionValidation",
            "NetworkSecurityValidation",
            "SessionManagementValidation",
            "BiometricValidation",
            "LoggingValidation",
            "AnalyticsValidation",
            "CrashReportingValidation",
            "PerformanceMonitoringValidation"
        };

        public static readonly string[] MobileSecurityDeploymentStrategies = {
            "GradualDeployment",
            "BigBangDeployment",
            "ParallelDeployment",
            "RollingDeployment",
            "BlueGreenDeployment"
        };

        public const int MaxMobileSecurityValidationTimeMinutes = 25;
        public const int MaxBiometricValidationTimeMinutes = 10;
        public const int MaxSessionManagementValidationTimeMinutes = 8;
        public const int MaxDataEncryptionValidationTimeMinutes = 12;
        public const int MaxNetworkSecurityValidationTimeMinutes = 15;
    }
}
