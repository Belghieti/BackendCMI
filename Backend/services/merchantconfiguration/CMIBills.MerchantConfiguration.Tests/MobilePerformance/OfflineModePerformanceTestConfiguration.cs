using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de mode hors ligne pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de mode hors ligne mobile
/// </summary>
public static class OfflineModePerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile d'accès aux données hors ligne
    /// </summary>
    public static class OfflineDataAccessPerformance
    {
        public const int MaxOfflineDataAccessTimeSeconds = 2;
        public const int MaxOfflineDataAccessMemoryMB = 20;
        public const int MaxOfflineDataAccessCpuPercentage = 10;
        public const int MaxOfflineDataAccessBatteryPercentage = 0.5;
        public const int MaxOfflineDataAccessStorageMB = 30;

        public static readonly string[] OfflineDataAccessTypes = {
            "AppOfflineDataAccess",
            "AppCachedDataAccess",
            "AppLocalDataAccess",
            "CustomOfflineDataAccess"
        };

        public static readonly string[] OfflineDataAccessComponents = {
            "OfflineDataStorage",
            "CachedDataAccess",
            "LocalDataAccess",
            "Custom"
        };

        public static readonly string[] OfflineDataAccessValidationTypes = {
            "AppOfflineDataAccessValidation",
            "AppCachedDataAccessValidation",
            "AppLocalDataAccessValidation",
            "CustomOfflineDataAccessValidation"
        };

        public static readonly string[] OfflineDataAccessPerformanceMetrics = {
            "OfflineDataAccessTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxOfflineDataAccessValidationTimeMinutes = 8;
        public const int MaxOfflineDataAccessMemoryValidationTimeMinutes = 4;
        public const int MaxOfflineDataAccessCpuValidationTimeMinutes = 5;
        public const int MaxOfflineDataAccessBatteryValidationTimeMinutes = 3;
        public const int MaxOfflineDataAccessStorageValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de modification des données hors ligne
    /// </summary>
    public static class OfflineDataModificationPerformance
    {
        public const int MaxOfflineDataModificationTimeSeconds = 3;
        public const int MaxOfflineDataModificationMemoryMB = 25;
        public const int MaxOfflineDataModificationCpuPercentage = 15;
        public const int MaxOfflineDataModificationBatteryPercentage = 0.8;
        public const int MaxOfflineDataModificationStorageMB = 40;

        public static readonly string[] OfflineDataModificationTypes = {
            "AppOfflineDataModification",
            "AppOfflineDataUpdate",
            "AppOfflineDataCreation",
            "CustomOfflineDataModification"
        };

        public static readonly string[] OfflineDataModificationComponents = {
            "OfflineDataUpdate",
            "OfflineDataCreation",
            "OfflineDataDeletion",
            "Custom"
        };

        public static readonly string[] OfflineDataModificationValidationTypes = {
            "AppOfflineDataModificationValidation",
            "AppOfflineDataUpdateValidation",
            "AppOfflineDataCreationValidation",
            "CustomOfflineDataModificationValidation"
        };

        public static readonly string[] OfflineDataModificationPerformanceMetrics = {
            "OfflineDataModificationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxOfflineDataModificationValidationTimeMinutes = 10;
        public const int MaxOfflineDataModificationMemoryValidationTimeMinutes = 5;
        public const int MaxOfflineDataModificationCpuValidationTimeMinutes = 7;
        public const int MaxOfflineDataModificationBatteryValidationTimeMinutes = 4;
        public const int MaxOfflineDataModificationStorageValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation des données hors ligne
    /// </summary>
    public static class OfflineDataSyncPerformance
    {
        public const int MaxOfflineDataSyncTimeSeconds = 15;
        public const int MaxOfflineDataSyncMemoryMB = 35;
        public const int MaxOfflineDataSyncCpuPercentage = 20;
        public const int MaxOfflineDataSyncBatteryPercentage = 2;
        public const int MaxOfflineDataSyncNetworkMB = 8;

        public static readonly string[] OfflineDataSyncTypes = {
            "AppOfflineDataSync",
            "AppOfflineDataUpload",
            "AppOfflineDataDownload",
            "CustomOfflineDataSync"
        };

        public static readonly string[] OfflineDataSyncComponents = {
            "OfflineDataUpload",
            "OfflineDataDownload",
            "OfflineDataConflictResolution",
            "Custom"
        };

        public static readonly string[] OfflineDataSyncValidationTypes = {
            "AppOfflineDataSyncValidation",
            "AppOfflineDataUploadValidation",
            "AppOfflineDataDownloadValidation",
            "CustomOfflineDataSyncValidation"
        };

        public static readonly string[] OfflineDataSyncPerformanceMetrics = {
            "OfflineDataSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxOfflineDataSyncValidationTimeMinutes = 18;
        public const int MaxOfflineDataSyncMemoryValidationTimeMinutes = 10;
        public const int MaxOfflineDataSyncCpuValidationTimeMinutes = 12;
        public const int MaxOfflineDataSyncBatteryValidationTimeMinutes = 8;
        public const int MaxOfflineDataSyncNetworkValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mode hors ligne personnalisé
    /// </summary>
    public static class CustomOfflineModePerformance
    {
        public const int MaxCustomOfflineModeTimeSeconds = 5;
        public const int MaxCustomOfflineModeMemoryMB = 30;
        public const int MaxCustomOfflineModeCpuPercentage = 18;
        public const int MaxCustomOfflineModeBatteryPercentage = 1.2;
        public const int MaxCustomOfflineModeStorageMB = 50;

        public static readonly string[] CustomOfflineModeTypes = {
            "AppCustomOfflineMode",
            "AppSelectiveOfflineMode",
            "AppConditionalOfflineMode",
            "CustomOfflineMode"
        };

        public static readonly string[] CustomOfflineModeComponents = {
            "CustomOfflineDataStorage",
            "CustomOfflineDataAccess",
            "CustomOfflineDataModification",
            "Custom"
        };

        public static readonly string[] CustomOfflineModeValidationTypes = {
            "AppCustomOfflineModeValidation",
            "AppSelectiveOfflineModeValidation",
            "AppConditionalOfflineModeValidation",
            "CustomOfflineModeValidation"
        };

        public static readonly string[] CustomOfflineModePerformanceMetrics = {
            "CustomOfflineModeTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxCustomOfflineModeValidationTimeMinutes = 12;
        public const int MaxCustomOfflineModeMemoryValidationTimeMinutes = 6;
        public const int MaxCustomOfflineModeCpuValidationTimeMinutes = 8;
        public const int MaxCustomOfflineModeBatteryValidationTimeMinutes = 5;
        public const int MaxCustomOfflineModeStorageValidationTimeMinutes = 9;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de stockage de données hors ligne
    /// </summary>
    public static class OfflineDataStoragePerformance
    {
        public const int MaxOfflineDataStorageTimeSeconds = 2;
        public const int MaxOfflineDataStorageMemoryMB = 15;
        public const int MaxOfflineDataStorageCpuPercentage = 8;
        public const int MaxOfflineDataStorageBatteryPercentage = 0.3;
        public const int MaxOfflineDataStorageStorageMB = 25;

        public static readonly string[] OfflineDataStorageTypes = {
            "AppOfflineDataStorage",
            "AppOfflineDataPersistence",
            "AppOfflineDataCaching",
            "CustomOfflineDataStorage"
        };

        public static readonly string[] OfflineDataStorageComponents = {
            "OfflineDataStorage",
            "OfflineDataPersistence",
            "OfflineDataCaching",
            "Custom"
        };

        public static readonly string[] OfflineDataStorageValidationTypes = {
            "AppOfflineDataStorageValidation",
            "AppOfflineDataPersistenceValidation",
            "AppOfflineDataCachingValidation",
            "CustomOfflineDataStorageValidation"
        };

        public static readonly string[] OfflineDataStoragePerformanceMetrics = {
            "OfflineDataStorageTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxOfflineDataStorageValidationTimeMinutes = 6;
        public const int MaxOfflineDataStorageMemoryValidationTimeMinutes = 3;
        public const int MaxOfflineDataStorageCpuValidationTimeMinutes = 4;
        public const int MaxOfflineDataStorageBatteryValidationTimeMinutes = 2;
        public const int MaxOfflineDataStorageStorageValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de résolution de conflits hors ligne
    /// </summary>
    public static class OfflineConflictResolutionPerformance
    {
        public const int MaxOfflineConflictResolutionTimeSeconds = 5;
        public const int MaxOfflineConflictResolutionMemoryMB = 20;
        public const int MaxOfflineConflictResolutionCpuPercentage = 12;
        public const int MaxOfflineConflictResolutionBatteryPercentage = 0.8;
        public const int MaxOfflineConflictResolutionStorageMB = 15;

        public static readonly string[] OfflineConflictResolutionTypes = {
            "AppOfflineConflictResolution",
            "AppOfflineDataConflictResolution",
            "AppOfflineSyncConflictResolution",
            "CustomOfflineConflictResolution"
        };

        public static readonly string[] OfflineConflictResolutionComponents = {
            "ConflictDetection",
            "ConflictResolution",
            "ConflictCustom"
        };

        public static readonly string[] OfflineConflictResolutionValidationTypes = {
            "AppOfflineConflictResolutionValidation",
            "AppOfflineDataConflictResolutionValidation",
            "AppOfflineSyncConflictResolutionValidation",
            "CustomOfflineConflictResolutionValidation"
        };

        public static readonly string[] OfflineConflictResolutionPerformanceMetrics = {
            "OfflineConflictResolutionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxOfflineConflictResolutionValidationTimeMinutes = 8;
        public const int MaxOfflineConflictResolutionMemoryValidationTimeMinutes = 4;
        public const int MaxOfflineConflictResolutionCpuValidationTimeMinutes = 5;
        public const int MaxOfflineConflictResolutionBatteryValidationTimeMinutes = 3;
        public const int MaxOfflineConflictResolutionStorageValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache hors ligne
    /// </summary>
    public static class OfflineCachePerformance
    {
        public const int MaxOfflineCacheTimeSeconds = 1;
        public const int MaxOfflineCacheMemoryMB = 10;
        public const int MaxOfflineCacheCpuPercentage = 5;
        public const int MaxOfflineCacheBatteryPercentage = 0.2;
        public const int MaxOfflineCacheStorageMB = 20;

        public static readonly string[] OfflineCacheTypes = {
            "AppOfflineCache",
            "AppOfflineDataCache",
            "AppOfflineResourceCache",
            "CustomOfflineCache"
        };

        public static readonly string[] OfflineCacheComponents = {
            "OfflineCache",
            "OfflineDataCache",
            "OfflineResourceCache",
            "Custom"
        };

        public static readonly string[] OfflineCacheValidationTypes = {
            "AppOfflineCacheValidation",
            "AppOfflineDataCacheValidation",
            "AppOfflineResourceCacheValidation",
            "CustomOfflineCacheValidation"
        };

        public static readonly string[] OfflineCachePerformanceMetrics = {
            "OfflineCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxOfflineCacheValidationTimeMinutes = 4;
        public const int MaxOfflineCacheMemoryValidationTimeMinutes = 2;
        public const int MaxOfflineCacheCpuValidationTimeMinutes = 3;
        public const int MaxOfflineCacheBatteryValidationTimeMinutes = 1;
        public const int MaxOfflineCacheStorageValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de persistance hors ligne
    /// </summary>
    public static class OfflinePersistencePerformance
    {
        public const int MaxOfflinePersistenceTimeSeconds = 2;
        public const int MaxOfflinePersistenceMemoryMB = 12;
        public const int MaxOfflinePersistenceCpuPercentage = 6;
        public const int MaxOfflinePersistenceBatteryPercentage = 0.4;
        public const int MaxOfflinePersistenceStorageMB = 18;

        public static readonly string[] OfflinePersistenceTypes = {
            "AppOfflinePersistence",
            "AppOfflineDataPersistence",
            "AppOfflineStatePersistence",
            "CustomOfflinePersistence"
        };

        public static readonly string[] OfflinePersistenceComponents = {
            "OfflinePersistence",
            "OfflineDataPersistence",
            "OfflineStatePersistence",
            "Custom"
        };

        public static readonly string[] OfflinePersistenceValidationTypes = {
            "AppOfflinePersistenceValidation",
            "AppOfflineDataPersistenceValidation",
            "AppOfflineStatePersistenceValidation",
            "CustomOfflinePersistenceValidation"
        };

        public static readonly string[] OfflinePersistencePerformanceMetrics = {
            "OfflinePersistenceTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "StorageUsage"
        };

        public const int MaxOfflinePersistenceValidationTimeMinutes = 5;
        public const int MaxOfflinePersistenceMemoryValidationTimeMinutes = 3;
        public const int MaxOfflinePersistenceCpuValidationTimeMinutes = 3;
        public const int MaxOfflinePersistenceBatteryValidationTimeMinutes = 2;
        public const int MaxOfflinePersistenceStorageValidationTimeMinutes = 3;
    }
}
