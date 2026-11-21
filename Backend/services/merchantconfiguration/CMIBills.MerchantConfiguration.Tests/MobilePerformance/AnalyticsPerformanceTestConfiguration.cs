using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile d'analytics pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance d'analytics mobile
/// </summary>
public static class AnalyticsPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de suivi d'événements
    /// </summary>
    public static class EventTrackingPerformance
    {
        public const int MaxEventTrackingTimeSeconds = 0.5;
        public const int MaxEventTrackingMemoryMB = 5;
        public const int MaxEventTrackingCpuPercentage = 3;
        public const int MaxEventTrackingBatteryPercentage = 0.1;
        public const int MaxEventTrackingNetworkMB = 0.2;

        public static readonly string[] EventTrackingTypes = {
            "AppEventTracking",
            "AppUserEventTracking",
            "AppSystemEventTracking",
            "CustomEventTracking"
        };

        public static readonly string[] EventTrackingComponents = {
            "EventCollection",
            "EventProcessing",
            "EventTransmission",
            "Custom"
        };

        public static readonly string[] EventTrackingValidationTypes = {
            "AppEventTrackingValidation",
            "AppUserEventTrackingValidation",
            "AppSystemEventTrackingValidation",
            "CustomEventTrackingValidation"
        };

        public static readonly string[] EventTrackingPerformanceMetrics = {
            "EventTrackingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxEventTrackingValidationTimeMinutes = 4;
        public const int MaxEventTrackingMemoryValidationTimeMinutes = 2;
        public const int MaxEventTrackingCpuValidationTimeMinutes = 2;
        public const int MaxEventTrackingBatteryValidationTimeMinutes = 1;
        public const int MaxEventTrackingNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de suivi de performance
    /// </summary>
    public static class PerformanceTrackingPerformance
    {
        public const int MaxPerformanceTrackingTimeSeconds = 0.8;
        public const int MaxPerformanceTrackingMemoryMB = 8;
        public const int MaxPerformanceTrackingCpuPercentage = 5;
        public const int MaxPerformanceTrackingBatteryPercentage = 0.2;
        public const int MaxPerformanceTrackingNetworkMB = 0.3;

        public static readonly string[] PerformanceTrackingTypes = {
            "AppPerformanceTracking",
            "AppUIPerformanceTracking",
            "AppNetworkPerformanceTracking",
            "CustomPerformanceTracking"
        };

        public static readonly string[] PerformanceTrackingComponents = {
            "PerformanceDataCollection",
            "PerformanceDataProcessing",
            "PerformanceDataTransmission",
            "Custom"
        };

        public static readonly string[] PerformanceTrackingValidationTypes = {
            "AppPerformanceTrackingValidation",
            "AppUIPerformanceTrackingValidation",
            "AppNetworkPerformanceTrackingValidation",
            "CustomPerformanceTrackingValidation"
        };

        public static readonly string[] PerformanceTrackingPerformanceMetrics = {
            "PerformanceTrackingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxPerformanceTrackingValidationTimeMinutes = 5;
        public const int MaxPerformanceTrackingMemoryValidationTimeMinutes = 3;
        public const int MaxPerformanceTrackingCpuValidationTimeMinutes = 3;
        public const int MaxPerformanceTrackingBatteryValidationTimeMinutes = 2;
        public const int MaxPerformanceTrackingNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de suivi d'erreurs
    /// </summary>
    public static class ErrorTrackingPerformance
    {
        public const int MaxErrorTrackingTimeSeconds = 0.6;
        public const int MaxErrorTrackingMemoryMB = 6;
        public const int MaxErrorTrackingCpuPercentage = 4;
        public const int MaxErrorTrackingBatteryPercentage = 0.15;
        public const int MaxErrorTrackingNetworkMB = 0.25;

        public static readonly string[] ErrorTrackingTypes = {
            "AppErrorTracking",
            "AppCrashTracking",
            "AppExceptionTracking",
            "CustomErrorTracking"
        };

        public static readonly string[] ErrorTrackingComponents = {
            "ErrorDataCollection",
            "ErrorDataProcessing",
            "ErrorDataTransmission",
            "Custom"
        };

        public static readonly string[] ErrorTrackingValidationTypes = {
            "AppErrorTrackingValidation",
            "AppCrashTrackingValidation",
            "AppExceptionTrackingValidation",
            "CustomErrorTrackingValidation"
        };

        public static readonly string[] ErrorTrackingPerformanceMetrics = {
            "ErrorTrackingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxErrorTrackingValidationTimeMinutes = 4;
        public const int MaxErrorTrackingMemoryValidationTimeMinutes = 2;
        public const int MaxErrorTrackingCpuValidationTimeMinutes = 2;
        public const int MaxErrorTrackingBatteryValidationTimeMinutes = 1;
        public const int MaxErrorTrackingNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'analytics personnalisées
    /// </summary>
    public static class CustomAnalyticsPerformance
    {
        public const int MaxCustomAnalyticsTimeSeconds = 1;
        public const int MaxCustomAnalyticsMemoryMB = 10;
        public const int MaxCustomAnalyticsCpuPercentage = 6;
        public const int MaxCustomAnalyticsBatteryPercentage = 0.3;
        public const int MaxCustomAnalyticsNetworkMB = 0.4;

        public static readonly string[] CustomAnalyticsTypes = {
            "AppCustomAnalytics",
            "AppBusinessAnalytics",
            "AppUserBehaviorAnalytics",
            "CustomAnalytics"
        };

        public static readonly string[] CustomAnalyticsComponents = {
            "CustomDataCollection",
            "CustomDataProcessing",
            "CustomDataTransmission",
            "Custom"
        };

        public static readonly string[] CustomAnalyticsValidationTypes = {
            "AppCustomAnalyticsValidation",
            "AppBusinessAnalyticsValidation",
            "AppUserBehaviorAnalyticsValidation",
            "CustomAnalyticsValidation"
        };

        public static readonly string[] CustomAnalyticsPerformanceMetrics = {
            "CustomAnalyticsTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomAnalyticsValidationTimeMinutes = 6;
        public const int MaxCustomAnalyticsMemoryValidationTimeMinutes = 3;
        public const int MaxCustomAnalyticsCpuValidationTimeMinutes = 4;
        public const int MaxCustomAnalyticsBatteryValidationTimeMinutes = 2;
        public const int MaxCustomAnalyticsNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de collecte de données
    /// </summary>
    public static class DataCollectionPerformance
    {
        public const int MaxDataCollectionTimeSeconds = 0.7;
        public const int MaxDataCollectionMemoryMB = 7;
        public const int MaxDataCollectionCpuPercentage = 4;
        public const int MaxDataCollectionBatteryPercentage = 0.18;
        public const int MaxDataCollectionNetworkMB = 0.3;

        public static readonly string[] DataCollectionTypes = {
            "AppDataCollection",
            "AppUserDataCollection",
            "AppSystemDataCollection",
            "CustomDataCollection"
        };

        public static readonly string[] DataCollectionComponents = {
            "DataCollection",
            "DataCustom"
        };

        public static readonly string[] DataCollectionValidationTypes = {
            "AppDataCollectionValidation",
            "AppUserDataCollectionValidation",
            "AppSystemDataCollectionValidation",
            "CustomDataCollectionValidation"
        };

        public static readonly string[] DataCollectionPerformanceMetrics = {
            "DataCollectionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataCollectionValidationTimeMinutes = 4;
        public const int MaxDataCollectionMemoryValidationTimeMinutes = 2;
        public const int MaxDataCollectionCpuValidationTimeMinutes = 3;
        public const int MaxDataCollectionBatteryValidationTimeMinutes = 2;
        public const int MaxDataCollectionNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement de données
    /// </summary>
    public static class DataProcessingPerformance
    {
        public const int MaxDataProcessingTimeSeconds = 0.9;
        public const int MaxDataProcessingMemoryMB = 9;
        public const int MaxDataProcessingCpuPercentage = 6;
        public const int MaxDataProcessingBatteryPercentage = 0.25;
        public const int MaxDataProcessingNetworkMB = 0.35;

        public static readonly string[] DataProcessingTypes = {
            "AppDataProcessing",
            "AppAnalyticsDataProcessing",
            "AppMetricsDataProcessing",
            "CustomDataProcessing"
        };

        public static readonly string[] DataProcessingComponents = {
            "DataProcessing",
            "AnalyticsDataProcessing",
            "MetricsDataProcessing",
            "Custom"
        };

        public static readonly string[] DataProcessingValidationTypes = {
            "AppDataProcessingValidation",
            "AppAnalyticsDataProcessingValidation",
            "AppMetricsDataProcessingValidation",
            "CustomDataProcessingValidation"
        };

        public static readonly string[] DataProcessingPerformanceMetrics = {
            "DataProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataProcessingValidationTimeMinutes = 5;
        public const int MaxDataProcessingMemoryValidationTimeMinutes = 3;
        public const int MaxDataProcessingCpuValidationTimeMinutes = 3;
        public const int MaxDataProcessingBatteryValidationTimeMinutes = 2;
        public const int MaxDataProcessingNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transmission de données
    /// </summary>
    public static class DataTransmissionPerformance
    {
        public const int MaxDataTransmissionTimeSeconds = 1.2;
        public const int MaxDataTransmissionMemoryMB = 12;
        public const int MaxDataTransmissionCpuPercentage = 7;
        public const int MaxDataTransmissionBatteryPercentage = 0.35;
        public const int MaxDataTransmissionNetworkMB = 0.5;

        public static readonly string[] DataTransmissionTypes = {
            "AppDataTransmission",
            "AppAnalyticsDataTransmission",
            "AppBatchDataTransmission",
            "CustomDataTransmission"
        };

        public static readonly string[] DataTransmissionComponents = {
            "DataTransmission",
            "AnalyticsDataTransmission",
            "BatchDataTransmission",
            "Custom"
        };

        public static readonly string[] DataTransmissionValidationTypes = {
            "AppDataTransmissionValidation",
            "AppAnalyticsDataTransmissionValidation",
            "AppBatchDataTransmissionValidation",
            "CustomDataTransmissionValidation"
        };

        public static readonly string[] DataTransmissionPerformanceMetrics = {
            "DataTransmissionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataTransmissionValidationTimeMinutes = 6;
        public const int MaxDataTransmissionMemoryValidationTimeMinutes = 3;
        public const int MaxDataTransmissionCpuValidationTimeMinutes = 4;
        public const int MaxDataTransmissionBatteryValidationTimeMinutes = 3;
        public const int MaxDataTransmissionNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de métriques
    /// </summary>
    public static class MetricsPerformance
    {
        public const int MaxMetricsTimeSeconds = 0.4;
        public const int MaxMetricsMemoryMB = 4;
        public const int MaxMetricsCpuPercentage = 2;
        public const int MaxMetricsBatteryPercentage = 0.08;
        public const int MaxMetricsNetworkMB = 0.15;

        public static readonly string[] MetricsTypes = {
            "AppMetrics",
            "AppPerformanceMetrics",
            "AppUsageMetrics",
            "CustomMetrics"
        };

        public static readonly string[] MetricsComponents = {
            "PerformanceMetrics",
            "UsageMetrics",
            "CustomMetrics"
        };

        public static readonly string[] MetricsValidationTypes = {
            "AppMetricsValidation",
            "AppPerformanceMetricsValidation",
            "AppUsageMetricsValidation",
            "CustomMetricsValidation"
        };

        public static readonly string[] MetricsPerformanceMetrics = {
            "MetricsTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMetricsValidationTimeMinutes = 3;
        public const int MaxMetricsMemoryValidationTimeMinutes = 2;
        public const int MaxMetricsCpuValidationTimeMinutes = 2;
        public const int MaxMetricsBatteryValidationTimeMinutes = 1;
        public const int MaxMetricsNetworkValidationTimeMinutes = 1;
    }
}
