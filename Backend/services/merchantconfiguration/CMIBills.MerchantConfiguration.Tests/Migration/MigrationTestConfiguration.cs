using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Migration;

/// <summary>
/// Configuration des tests de migration pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de migration
/// </summary>
public static class MigrationTestConfiguration
{
    /// <summary>
    /// Configuration des tests de migration de base de données
    /// </summary>
    public static class DatabaseMigration
    {
        public const int MaxMigrationTimeMinutes = 60;
        public const int MaxDowntimeMinutes = 10;
        public const int MaxDataLossPercentage = 0; // 0% data loss allowed
        public const int MaxRollbackTimeMinutes = 15;
        public const int MaxSchemaChangeTimeMinutes = 30;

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

        public static readonly string[] NonCriticalTables = {
            "AuditLogs",
            "Notifications",
            "Cache",
            "Sessions",
            "Tokens",
            "TempData"
        };

        public static readonly string[] MigrationTypes = {
            "SchemaMigration",
            "DataMigration",
            "IndexMigration",
            "ConstraintMigration",
            "ViewMigration",
            "ProcedureMigration",
            "FunctionMigration",
            "TriggerMigration"
        };

        public static readonly string[] MigrationStrategies = {
            "BigBang",
            "BlueGreen",
            "Canary",
            "Rolling",
            "DatabasePerTenant",
            "SchemaPerTenant",
            "TablePerTenant"
        };

        public const int MaxTableSizeGB = 100;
        public const int MaxIndexRebuildTimeMinutes = 45;
        public const int MaxConstraintValidationTimeMinutes = 30;
        public const int MaxDataValidationTimeMinutes = 60;
    }

    /// <summary>
    /// Configuration des tests de migration d'application
    /// </summary>
    public static class ApplicationMigration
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

        public static readonly string[] MigrationPhases = {
            "PreMigration",
            "Migration",
            "PostMigration",
            "Validation",
            "Rollback"
        };

        public const int MaxServiceDowntimeMinutes = 5;
        public const int MaxConfigurationSyncTimeMinutes = 10;
        public const int MaxServiceDiscoveryTimeMinutes = 2;
        public const int MaxLoadBalancerUpdateTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de migration de données
    /// </summary>
    public static class DataMigration
    {
        public const int MaxDataMigrationTimeMinutes = 120;
        public const int MaxDataValidationTimeMinutes = 60;
        public const int MaxDataSyncTimeMinutes = 30;
        public const int MaxDataCleanupTimeMinutes = 15;
        public const int MaxDataBackupTimeMinutes = 45;

        public static readonly string[] DataMigrationTypes = {
            "FullMigration",
            "IncrementalMigration",
            "DeltaMigration",
            "RealTimeMigration",
            "BatchMigration"
        };

        public static readonly string[] DataValidationTypes = {
            "RowCountValidation",
            "DataIntegrityValidation",
            "ReferentialIntegrityValidation",
            "BusinessRuleValidation",
            "DataQualityValidation"
        };

        public static readonly string[] DataSyncTypes = {
            "BidirectionalSync",
            "UnidirectionalSync",
            "MasterSlaveSync",
            "PeerToPeerSync",
            "EventDrivenSync"
        };

        public static readonly string[] DataCleanupTypes = {
            "DuplicateRemoval",
            "OrphanedDataRemoval",
            "InvalidDataRemoval",
            "ExpiredDataRemoval",
            "RedundantDataRemoval"
        };

        public const int MaxDataVolumeGB = 1000;
        public const int MaxDataTransferRateMBps = 100;
        public const int MaxDataCompressionRatio = 0.5;
        public const int MaxDataEncryptionTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de migration d'infrastructure
    /// </summary>
    public static class InfrastructureMigration
    {
        public const int MaxInfrastructureMigrationTimeMinutes = 180;
        public const int MaxNetworkMigrationTimeMinutes = 60;
        public const int MaxStorageMigrationTimeMinutes = 120;
        public const int MaxComputeMigrationTimeMinutes = 90;
        public const int MaxSecurityMigrationTimeMinutes = 45;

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

        public static readonly string[] MigrationTargets = {
            "OnPremise",
            "Cloud",
            "Hybrid",
            "MultiCloud",
            "Edge"
        };

        public static readonly string[] MigrationTools = {
            "AzureMigrate",
            "AWSMigrationHub",
            "GoogleCloudMigrate",
            "VMwarevCenter",
            "CustomScripts"
        };

        public static readonly string[] MigrationPhases = {
            "Assessment",
            "Planning",
            "Migration",
            "Validation",
            "Optimization"
        };

        public const int MaxInfrastructureDowntimeMinutes = 30;
        public const int MaxNetworkReconfigurationTimeMinutes = 15;
        public const int MaxStorageReconfigurationTimeMinutes = 45;
        public const int MaxSecurityReconfigurationTimeMinutes = 20;
    }

    /// <summary>
    /// Configuration des tests de migration de configuration
    /// </summary>
    public static class ConfigurationMigration
    {
        public const int MaxConfigurationMigrationTimeMinutes = 30;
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
    /// Configuration des tests de migration de sécurité
    /// </summary>
    public static class SecurityMigration
    {
        public const int MaxSecurityMigrationTimeMinutes = 60;
        public const int MaxCertificateMigrationTimeMinutes = 30;
        public const int MaxKeyMigrationTimeMinutes = 45;
        public const int MaxPolicyMigrationTimeMinutes = 20;
        public const int MaxAccessControlMigrationTimeMinutes = 25;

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

        public static readonly string[] SecurityMigrationTypes = {
            "CertificateMigration",
            "KeyMigration",
            "PolicyMigration",
            "AccessControlMigration",
            "AuthenticationMigration",
            "AuthorizationMigration",
            "EncryptionMigration",
            "AuditMigration"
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

        public static readonly string[] SecurityMigrationStrategies = {
            "GradualMigration",
            "BigBangMigration",
            "ParallelMigration",
            "RollingMigration",
            "BlueGreenMigration"
        };

        public const int MaxSecurityDowntimeMinutes = 15;
        public const int MaxCertificateValidationTimeMinutes = 10;
        public const int MaxKeyValidationTimeMinutes = 15;
        public const int MaxPolicyValidationTimeMinutes = 5;
        public const int MaxAccessControlValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de migration de monitoring
    /// </summary>
    public static class MonitoringMigration
    {
        public const int MaxMonitoringMigrationTimeMinutes = 45;
        public const int MaxMetricsMigrationTimeMinutes = 30;
        public const int MaxLogsMigrationTimeMinutes = 60;
        public const int MaxAlertsMigrationTimeMinutes = 20;
        public const int MaxDashboardsMigrationTimeMinutes = 25;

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

        public static readonly string[] MonitoringMigrationTypes = {
            "MetricsMigration",
            "LogsMigration",
            "AlertsMigration",
            "DashboardsMigration",
            "ReportsMigration",
            "TracesMigration",
            "ProfilesMigration",
            "HealthChecksMigration"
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

        public static readonly string[] MonitoringMigrationStrategies = {
            "GradualMigration",
            "BigBangMigration",
            "ParallelMigration",
            "RollingMigration",
            "BlueGreenMigration"
        };

        public const int MaxMonitoringDowntimeMinutes = 10;
        public const int MaxMetricsValidationTimeMinutes = 5;
        public const int MaxLogsValidationTimeMinutes = 10;
        public const int MaxAlertsValidationTimeMinutes = 3;
        public const int MaxDashboardsValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de migration de backup
    /// </summary>
    public static class BackupMigration
    {
        public const int MaxBackupMigrationTimeMinutes = 90;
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

        public static readonly string[] BackupMigrationStrategies = {
            "GradualMigration",
            "BigBangMigration",
            "ParallelMigration",
            "RollingMigration",
            "BlueGreenMigration"
        };

        public const int MaxBackupSizeGB = 1000;
        public const int MaxBackupTransferRateMBps = 50;
        public const int MaxBackupCompressionRatio = 0.3;
        public const int MaxBackupEncryptionTimeMinutes = 20;
    }

    /// <summary>
    /// Configuration des tests de migration de disaster recovery
    /// </summary>
    public static class DisasterRecoveryMigration
    {
        public const int MaxDisasterRecoveryMigrationTimeMinutes = 120;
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

        public static readonly string[] DisasterRecoveryMigrationStrategies = {
            "GradualMigration",
            "BigBangMigration",
            "ParallelMigration",
            "RollingMigration",
            "BlueGreenMigration"
        };

        public const int MaxDisasterRecoveryDowntimeMinutes = 60;
        public const int MaxFailoverValidationTimeMinutes = 15;
        public const int MaxFailbackValidationTimeMinutes = 20;
        public const int MaxRecoveryValidationTimeMinutes = 25;
        public const int MaxDataIntegrityValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de migration de performance
    /// </summary>
    public static class PerformanceMigration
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

        public static readonly string[] PerformanceMigrationStrategies = {
            "GradualMigration",
            "BigBangMigration",
            "ParallelMigration",
            "RollingMigration",
            "BlueGreenMigration"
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
    /// Configuration des tests de migration de conformité
    /// </summary>
    public static class ComplianceMigration
    {
        public const int MaxComplianceMigrationTimeMinutes = 90;
        public const int MaxAuditMigrationTimeMinutes = 60;
        public const int MaxPolicyMigrationTimeMinutes = 30;
        public const int MaxDataRetentionMigrationTimeMinutes = 45;
        public const int MaxSecurityMigrationTimeMinutes = 75;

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

        public static readonly string[] ComplianceMigrationTypes = {
            "DataProtectionMigration",
            "PrivacyMigration",
            "SecurityMigration",
            "AuditMigration",
            "RetentionMigration",
            "AccessMigration",
            "PortabilityMigration",
            "ErasureMigration"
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

        public static readonly string[] ComplianceMigrationStrategies = {
            "GradualMigration",
            "BigBangMigration",
            "ParallelMigration",
            "RollingMigration",
            "BlueGreenMigration"
        };

        public const int MaxComplianceValidationTimeMinutes = 45;
        public const int MaxAuditValidationTimeMinutes = 30;
        public const int MaxPolicyValidationTimeMinutes = 15;
        public const int MaxDataRetentionValidationTimeMinutes = 20;
        public const int MaxSecurityValidationTimeMinutes = 25;
    }
}
