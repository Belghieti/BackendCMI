using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de synchronisation pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de synchronisation mobile
/// </summary>
public static class SyncPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de données
    /// </summary>
    public static class DataSyncPerformance
    {
        public const int MaxDataSyncTimeSeconds = 3;
        public const int MaxDataSyncMemoryMB = 30;
        public const int MaxDataSyncCpuPercentage = 18;
        public const int MaxDataSyncBatteryPercentage = 1.5;
        public const int MaxDataSyncNetworkMB = 2.5;

        public static readonly string[] DataSyncTypes = {
            "AppDataSync",
            "AppIncrementalSync",
            "AppFullSync",
            "CustomDataSync"
        };

        public static readonly string[] DataSyncComponents = {
            "IncrementalSync",
            "FullSync",
            "CustomDataSync"
        };

        public static readonly string[] DataSyncValidationTypes = {
            "AppDataSyncValidation",
            "AppIncrementalSyncValidation",
            "AppFullSyncValidation",
            "CustomDataSyncValidation"
        };

        public static readonly string[] DataSyncPerformanceMetrics = {
            "DataSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataSyncValidationTimeMinutes = 12;
        public const int MaxDataSyncMemoryValidationTimeMinutes = 6;
        public const int MaxDataSyncCpuValidationTimeMinutes = 7;
        public const int MaxDataSyncBatteryValidationTimeMinutes = 5;
        public const int MaxDataSyncNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de fichiers
    /// </summary>
    public static class FileSyncPerformance
    {
        public const int MaxFileSyncTimeSeconds = 4;
        public const int MaxFileSyncMemoryMB = 35;
        public const int MaxFileSyncCpuPercentage = 20;
        public const int MaxFileSyncBatteryPercentage = 2;
        public const int MaxFileSyncNetworkMB = 3;

        public static readonly string[] FileSyncTypes = {
            "AppFileSync",
            "AppImageSync",
            "AppDocumentSync",
            "CustomFileSync"
        };

        public static readonly string[] FileSyncComponents = {
            "ImageSync",
            "DocumentSync",
            "CustomFileSync"
        };

        public static readonly string[] FileSyncValidationTypes = {
            "AppFileSyncValidation",
            "AppImageSyncValidation",
            "AppDocumentSyncValidation",
            "CustomFileSyncValidation"
        };

        public static readonly string[] FileSyncPerformanceMetrics = {
            "FileSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFileSyncValidationTimeMinutes = 15;
        public const int MaxFileSyncMemoryValidationTimeMinutes = 8;
        public const int MaxFileSyncCpuValidationTimeMinutes = 9;
        public const int MaxFileSyncBatteryValidationTimeMinutes = 6;
        public const int MaxFileSyncNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de configuration
    /// </summary>
    public static class ConfigurationSyncPerformance
    {
        public const int MaxConfigurationSyncTimeSeconds = 2.5;
        public const int MaxConfigurationSyncMemoryMB = 25;
        public const int MaxConfigurationSyncCpuPercentage = 15;
        public const int MaxConfigurationSyncBatteryPercentage = 1.2;
        public const int MaxConfigurationSyncNetworkMB = 2;

        public static readonly string[] ConfigurationSyncTypes = {
            "AppConfigurationSync",
            "AppSettingsSync",
            "AppPreferencesSync",
            "CustomConfigurationSync"
        };

        public static readonly string[] ConfigurationSyncComponents = {
            "SettingsSync",
            "PreferencesSync",
            "CustomConfigurationSync"
        };

        public static readonly string[] ConfigurationSyncValidationTypes = {
            "AppConfigurationSyncValidation",
            "AppSettingsSyncValidation",
            "AppPreferencesSyncValidation",
            "CustomConfigurationSyncValidation"
        };

        public static readonly string[] ConfigurationSyncPerformanceMetrics = {
            "ConfigurationSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxConfigurationSyncValidationTimeMinutes = 10;
        public const int MaxConfigurationSyncMemoryValidationTimeMinutes = 5;
        public const int MaxConfigurationSyncCpuValidationTimeMinutes = 6;
        public const int MaxConfigurationSyncBatteryValidationTimeMinutes = 4;
        public const int MaxConfigurationSyncNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation en temps réel
    /// </summary>
    public static class RealTimeSyncPerformance
    {
        public const int MaxRealTimeSyncTimeSeconds = 1.5;
        public const int MaxRealTimeSyncMemoryMB = 20;
        public const int MaxRealTimeSyncCpuPercentage = 12;
        public const int MaxRealTimeSyncBatteryPercentage = 1;
        public const int MaxRealTimeSyncNetworkMB = 1.5;

        public static readonly string[] RealTimeSyncTypes = {
            "AppRealTimeSync",
            "AppLiveSync",
            "AppInstantSync",
            "CustomRealTimeSync"
        };

        public static readonly string[] RealTimeSyncComponents = {
            "LiveSync",
            "InstantSync",
            "CustomRealTimeSync"
        };

        public static readonly string[] RealTimeSyncValidationTypes = {
            "AppRealTimeSyncValidation",
            "AppLiveSyncValidation",
            "AppInstantSyncValidation",
            "CustomRealTimeSyncValidation"
        };

        public static readonly string[] RealTimeSyncPerformanceMetrics = {
            "RealTimeSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxRealTimeSyncValidationTimeMinutes = 8;
        public const int MaxRealTimeSyncMemoryValidationTimeMinutes = 4;
        public const int MaxRealTimeSyncCpuValidationTimeMinutes = 5;
        public const int MaxRealTimeSyncBatteryValidationTimeMinutes = 3;
        public const int MaxRealTimeSyncNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation en arrière-plan
    /// </summary>
    public static class BackgroundSyncPerformance
    {
        public const int MaxBackgroundSyncTimeSeconds = 5;
        public const int MaxBackgroundSyncMemoryMB = 40;
        public const int MaxBackgroundSyncCpuPercentage = 25;
        public const int MaxBackgroundSyncBatteryPercentage = 2.5;
        public const int MaxBackgroundSyncNetworkMB = 3.5;

        public static readonly string[] BackgroundSyncTypes = {
            "AppBackgroundSync",
            "AppScheduledSync",
            "AppPeriodicSync",
            "CustomBackgroundSync"
        };

        public static readonly string[] BackgroundSyncComponents = {
            "ScheduledSync",
            "PeriodicSync",
            "CustomBackgroundSync"
        };

        public static readonly string[] BackgroundSyncValidationTypes = {
            "AppBackgroundSyncValidation",
            "AppScheduledSyncValidation",
            "AppPeriodicSyncValidation",
            "CustomBackgroundSyncValidation"
        };

        public static readonly string[] BackgroundSyncPerformanceMetrics = {
            "BackgroundSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxBackgroundSyncValidationTimeMinutes = 20;
        public const int MaxBackgroundSyncMemoryValidationTimeMinutes = 10;
        public const int MaxBackgroundSyncCpuValidationTimeMinutes = 12;
        public const int MaxBackgroundSyncBatteryValidationTimeMinutes = 8;
        public const int MaxBackgroundSyncNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de cache
    /// </summary>
    public static class CacheSyncPerformance
    {
        public const int MaxCacheSyncTimeSeconds = 2;
        public const int MaxCacheSyncMemoryMB = 22;
        public const int MaxCacheSyncCpuPercentage = 14;
        public const int MaxCacheSyncBatteryPercentage = 1.1;
        public const int MaxCacheSyncNetworkMB = 1.8;

        public static readonly string[] CacheSyncTypes = {
            "AppCacheSync",
            "AppMemoryCacheSync",
            "AppDiskCacheSync",
            "CustomCacheSync"
        };

        public static readonly string[] CacheSyncComponents = {
            "MemoryCacheSync",
            "DiskCacheSync",
            "CustomCacheSync"
        };

        public static readonly string[] CacheSyncValidationTypes = {
            "AppCacheSyncValidation",
            "AppMemoryCacheSyncValidation",
            "AppDiskCacheSyncValidation",
            "CustomCacheSyncValidation"
        };

        public static readonly string[] CacheSyncPerformanceMetrics = {
            "CacheSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCacheSyncValidationTimeMinutes = 9;
        public const int MaxCacheSyncMemoryValidationTimeMinutes = 4;
        public const int MaxCacheSyncCpuValidationTimeMinutes = 5;
        public const int MaxCacheSyncBatteryValidationTimeMinutes = 3;
        public const int MaxCacheSyncNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de métadonnées
    /// </summary>
    public static class MetadataSyncPerformance
    {
        public const int MaxMetadataSyncTimeSeconds = 1.8;
        public const int MaxMetadataSyncMemoryMB = 18;
        public const int MaxMetadataSyncCpuPercentage = 11;
        public const int MaxMetadataSyncBatteryPercentage = 0.9;
        public const int MaxMetadataSyncNetworkMB = 1.2;

        public static readonly string[] MetadataSyncTypes = {
            "AppMetadataSync",
            "AppSchemaSync",
            "AppStructureSync",
            "CustomMetadataSync"
        };

        public static readonly string[] MetadataSyncComponents = {
            "SchemaSync",
            "StructureSync",
            "CustomMetadataSync"
        };

        public static readonly string[] MetadataSyncValidationTypes = {
            "AppMetadataSyncValidation",
            "AppSchemaSyncValidation",
            "AppStructureSyncValidation",
            "CustomMetadataSyncValidation"
        };

        public static readonly string[] MetadataSyncPerformanceMetrics = {
            "MetadataSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMetadataSyncValidationTimeMinutes = 7;
        public const int MaxMetadataSyncMemoryValidationTimeMinutes = 3;
        public const int MaxMetadataSyncCpuValidationTimeMinutes = 4;
        public const int MaxMetadataSyncBatteryValidationTimeMinutes = 3;
        public const int MaxMetadataSyncNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de sécurité
    /// </summary>
    public static class SecuritySyncPerformance
    {
        public const int MaxSecuritySyncTimeSeconds = 2.2;
        public const int MaxSecuritySyncMemoryMB = 24;
        public const int MaxSecuritySyncCpuPercentage = 16;
        public const int MaxSecuritySyncBatteryPercentage = 1.3;
        public const int MaxSecuritySyncNetworkMB = 1.8;

        public static readonly string[] SecuritySyncTypes = {
            "AppSecuritySync",
            "AppEncryptionSync",
            "AppKeySync",
            "CustomSecuritySync"
        };

        public static readonly string[] SecuritySyncComponents = {
            "EncryptionSync",
            "KeySync",
            "CustomSecuritySync"
        };

        public static readonly string[] SecuritySyncValidationTypes = {
            "AppSecuritySyncValidation",
            "AppEncryptionSyncValidation",
            "AppKeySyncValidation",
            "CustomSecuritySyncValidation"
        };

        public static readonly string[] SecuritySyncPerformanceMetrics = {
            "SecuritySyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxSecuritySyncValidationTimeMinutes = 11;
        public const int MaxSecuritySyncMemoryValidationTimeMinutes = 5;
        public const int MaxSecuritySyncCpuValidationTimeMinutes = 6;
        public const int MaxSecuritySyncBatteryValidationTimeMinutes = 4;
        public const int MaxSecuritySyncNetworkValidationTimeMinutes = 4;
    }
}