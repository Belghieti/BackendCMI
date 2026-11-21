using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Modularity;

namespace CMIBills.MerchantConfiguration.Tests;

/// <summary>
/// Configuration des tests pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests
/// </summary>
public static class TestConfiguration
{
    /// <summary>
    /// Configuration des paramètres de performance pour les tests
    /// </summary>
    public static class Performance
    {
        public const int MaxConcurrentRequests = 100;
        public const int MaxResponseTimeMs = 150;
        public const int MaxMemoryIncreaseMB = 100;
        public const int TargetThroughputPerSecond = 100;
        public const int StressTestLevels = 4;
    }

    /// <summary>
    /// Configuration des paramètres de base de données pour les tests
    /// </summary>
    public static class Database
    {
        public const string TestConnectionString = "Data Source=:memory:";
        public const int MaxTestRecords = 10000;
        public const int BatchSize = 100;
    }

    /// <summary>
    /// Configuration des paramètres d'API pour les tests
    /// </summary>
    public static class Api
    {
        public const string BaseUrl = "/api/merchant-configuration";
        public const int MaxRetryAttempts = 3;
        public const int RetryDelayMs = 100;
    }

    /// <summary>
    /// Configuration des scénarios de test
    /// </summary>
    public static class Scenarios
    {
        public const int DefaultActorCount = 10;
        public const int DefaultBillerCount = 5;
        public const int DefaultBillCount = 20;
        public const int DefaultPosCount = 3;
    }

    /// <summary>
    /// Configuration des données de test
    /// </summary>
    public static class TestData
    {
        public static readonly Dictionary<string, string> DefaultActorTypes = new()
        {
            { "MERCHANT", "Merchant" },
            { "OPERATOR", "Operator" },
            { "BILLER", "Biller" }
        };

        public static readonly Dictionary<string, string> DefaultBusinessTypes = new()
        {
            { "RETAIL", "Retail" },
            { "WHOLESALE", "Wholesale" },
            { "SERVICE", "Service" }
        };

        public static readonly Dictionary<string, string> DefaultBillCategories = new()
        {
            { "UTILITIES", "Utilities" },
            { "TELECOM", "Telecommunications" },
            { "INSURANCE", "Insurance" }
        };

        public static readonly Dictionary<string, string> DefaultStatuses = new()
        {
            { "PENDING", "Pending" },
            { "PROCESSING", "Processing" },
            { "COMPLETED", "Completed" },
            { "PAID", "Paid" },
            { "FAILED", "Failed" }
        };
    }

    /// <summary>
    /// Configuration des assertions pour les tests
    /// </summary>
    public static class Assertions
    {
        public const double TolerancePercentage = 0.1; // 10% tolerance
        public const int MaxRetryCount = 3;
        public const int DefaultTimeoutSeconds = 30;
    }

    /// <summary>
    /// Configuration des métriques de qualité
    /// </summary>
    public static class QualityMetrics
    {
        public const double MinCodeCoverage = 0.90; // 90%
        public const double MinDomainCoverage = 0.95; // 95%
        public const int MaxCyclomaticComplexity = 10;
        public const int MaxMethodLength = 50;
        public const int MaxClassLength = 500;
    }

    /// <summary>
    /// Configuration des tests de sécurité
    /// </summary>
    public static class Security
    {
        public const int MaxPasswordLength = 128;
        public const int MinPasswordLength = 8;
        public const int MaxLoginAttempts = 5;
        public const int LockoutDurationMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests d'intégration
    /// </summary>
    public static class Integration
    {
        public const int MaxExternalServiceTimeoutMs = 5000;
        public const int MaxRetryAttempts = 3;
        public const int CircuitBreakerThreshold = 5;
    }

    /// <summary>
    /// Configuration des tests End-to-End
    /// </summary>
    public static class EndToEnd
    {
        public const int MaxScenarioDurationMinutes = 10;
        public const int MaxStepsPerScenario = 20;
        public const int DefaultWaitTimeoutSeconds = 30;
    }

    /// <summary>
    /// Configuration des tests de charge
    /// </summary>
    public static class LoadTesting
    {
        public const int DefaultConcurrentUsers = 50;
        public const int DefaultTestDurationMinutes = 5;
        public const int DefaultRampUpTimeSeconds = 30;
        public const int DefaultRampDownTimeSeconds = 30;
    }

    /// <summary>
    /// Configuration des tests de stress
    /// </summary>
    public static class StressTesting
    {
        public const int MaxConcurrentUsers = 200;
        public const int MaxTestDurationMinutes = 15;
        public const int MemoryThresholdMB = 500;
        public const int CpuThresholdPercentage = 80;
    }

    /// <summary>
    /// Configuration des tests de régression
    /// </summary>
    public static class Regression
    {
        public const int MaxTestExecutionTimeMinutes = 30;
        public const int MaxTestSuiteSize = 1000;
        public const int DefaultParallelism = 4;
    }

    /// <summary>
    /// Configuration des tests de compatibilité
    /// </summary>
    public static class Compatibility
    {
        public static readonly string[] SupportedBrowsers = { "Chrome", "Firefox", "Edge", "Safari" };
        public static readonly string[] SupportedOperatingSystems = { "Windows", "Linux", "macOS" };
        public static readonly string[] SupportedDatabaseVersions = { "PostgreSQL 13+", "SQL Server 2019+", "MySQL 8.0+" };
    }

    /// <summary>
    /// Configuration des tests de migration
    /// </summary>
    public static class Migration
    {
        public const int MaxMigrationTimeMinutes = 10;
        public const int MaxDowntimeMinutes = 5;
        public const int MaxDataLossPercentage = 0; // 0% data loss allowed
    }

    /// <summary>
    /// Configuration des tests de déploiement
    /// </summary>
    public static class Deployment
    {
        public const int MaxDeploymentTimeMinutes = 15;
        public const int MaxRollbackTimeMinutes = 5;
        public const int HealthCheckTimeoutSeconds = 60;
    }

    /// <summary>
    /// Configuration des tests de monitoring
    /// </summary>
    public static class Monitoring
    {
        public const int MetricsCollectionIntervalSeconds = 10;
        public const int AlertThresholdMs = 200;
        public const int ErrorRateThresholdPercentage = 1;
    }

    /// <summary>
    /// Configuration des tests de backup et recovery
    /// </summary>
    public static class BackupRecovery
    {
        public const int MaxBackupTimeMinutes = 30;
        public const int MaxRecoveryTimeMinutes = 60;
        public const int MaxDataLossMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de conformité
    /// </summary>
    public static class Compliance
    {
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int DataRetentionDays = 1095; // 3 years
        public const int EncryptionKeyRotationDays = 90;
    }

    /// <summary>
    /// Configuration des tests de localisation
    /// </summary>
    public static class Localization
    {
        public static readonly string[] SupportedLanguages = { "en", "fr", "es", "de", "it" };
        public static readonly string[] SupportedCultures = { "en-US", "fr-FR", "es-ES", "de-DE", "it-IT" };
        public const int MaxTranslationTimeSeconds = 5;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité
    /// </summary>
    public static class Accessibility
    {
        public const int MaxColorContrastRatio = 4.5;
        public const int MaxFontSize = 12;
        public const int MaxTabIndex = 100;
    }

    /// <summary>
    /// Configuration des tests de performance mobile
    /// </summary>
    public static class MobilePerformance
    {
        public const int MaxPageLoadTimeSeconds = 3;
        public const int MaxAppStartupTimeSeconds = 5;
        public const int MaxMemoryUsageMB = 100;
    }

    /// <summary>
    /// Configuration des tests de sécurité mobile
    /// </summary>
    public static class MobileSecurity
    {
        public const int MaxBiometricTimeoutSeconds = 30;
        public const int MaxSessionTimeoutMinutes = 15;
        public const int MaxFailedAttempts = 3;
    }
}
