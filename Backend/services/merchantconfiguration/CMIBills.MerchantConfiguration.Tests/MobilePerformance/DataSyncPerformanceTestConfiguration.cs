using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de synchronisation de données pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de synchronisation de données mobile
/// </summary>
public static class DataSyncPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation initiale
    /// </summary>
    public static class InitialSyncPerformance
    {
        public const int MaxInitialSyncTimeSeconds = 15;
        public const int MaxInitialSyncMemoryMB = 50;
        public const int MaxInitialSyncCpuPercentage = 25;
        public const int MaxInitialSyncBatteryPercentage = 3;
        public const int MaxInitialSyncNetworkMB = 10;

        public static readonly string[] InitialSyncTypes = {
            "AppInitialDataSync",
            "AppFirstTimeSync",
            "AppAfterInstallationSync",
            "CustomInitialSync"
        };

        public static readonly string[] InitialSyncComponents = {
            "DataDownload",
            "DataUpload",
            "DataProcessing",
            "DataStorage",
            "Custom"
        };

        public static readonly string[] InitialSyncValidationTypes = {
            "AppInitialDataSyncValidation",
            "AppFirstTimeSyncValidation",
            "AppAfterInstallationSyncValidation",
            "CustomInitialSyncValidation"
        };

        public static readonly string[] InitialSyncPerformanceMetrics = {
            "InitialSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxInitialSyncValidationTimeMinutes = 20;
        public const int MaxInitialSyncMemoryValidationTimeMinutes = 12;
        public const int MaxInitialSyncCpuValidationTimeMinutes = 15;
        public const int MaxInitialSyncBatteryValidationTimeMinutes = 8;
        public const int MaxInitialSyncNetworkValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation incrémentale
    /// </summary>
    public static class IncrementalSyncPerformance
    {
        public const int MaxIncrementalSyncTimeSeconds = 8;
        public const int MaxIncrementalSyncMemoryMB = 30;
        public const int MaxIncrementalSyncCpuPercentage = 15;
        public const int MaxIncrementalSyncBatteryPercentage = 1.5;
        public const int MaxIncrementalSyncNetworkMB = 5;

        public static readonly string[] IncrementalSyncTypes = {
            "AppIncrementalDataSync",
            "AppDeltaSync",
            "AppChangeSync",
            "CustomIncrementalSync"
        };

        public static readonly string[] IncrementalSyncComponents = {
            "DeltaDataDownload",
            "DeltaDataUpload",
            "DeltaDataProcessing",
            "DeltaDataStorage",
            "Custom"
        };

        public static readonly string[] IncrementalSyncValidationTypes = {
            "AppIncrementalDataSyncValidation",
            "AppDeltaSyncValidation",
            "AppChangeSyncValidation",
            "CustomIncrementalSyncValidation"
        };

        public static readonly string[] IncrementalSyncPerformanceMetrics = {
            "IncrementalSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxIncrementalSyncValidationTimeMinutes = 15;
        public const int MaxIncrementalSyncMemoryValidationTimeMinutes = 8;
        public const int MaxIncrementalSyncCpuValidationTimeMinutes = 10;
        public const int MaxIncrementalSyncBatteryValidationTimeMinutes = 6;
        public const int MaxIncrementalSyncNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation complète
    /// </summary>
    public static class FullSyncPerformance
    {
        public const int MaxFullSyncTimeSeconds = 20;
        public const int MaxFullSyncMemoryMB = 60;
        public const int MaxFullSyncCpuPercentage = 30;
        public const int MaxFullSyncBatteryPercentage = 4;
        public const int MaxFullSyncNetworkMB = 15;

        public static readonly string[] FullSyncTypes = {
            "AppFullDataSync",
            "AppCompleteSync",
            "AppTotalSync",
            "CustomFullSync"
        };

        public static readonly string[] FullSyncComponents = {
            "FullDataDownload",
            "FullDataUpload",
            "FullDataProcessing",
            "FullDataStorage",
            "Custom"
        };

        public static readonly string[] FullSyncValidationTypes = {
            "AppFullDataSyncValidation",
            "AppCompleteSyncValidation",
            "AppTotalSyncValidation",
            "CustomFullSyncValidation"
        };

        public static readonly string[] FullSyncPerformanceMetrics = {
            "FullSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFullSyncValidationTimeMinutes = 25;
        public const int MaxFullSyncMemoryValidationTimeMinutes = 15;
        public const int MaxFullSyncCpuValidationTimeMinutes = 18;
        public const int MaxFullSyncBatteryValidationTimeMinutes = 10;
        public const int MaxFullSyncNetworkValidationTimeMinutes = 12;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation personnalisée
    /// </summary>
    public static class CustomSyncPerformance
    {
        public const int MaxCustomSyncTimeSeconds = 12;
        public const int MaxCustomSyncMemoryMB = 40;
        public const int MaxCustomSyncCpuPercentage = 20;
        public const int MaxCustomSyncBatteryPercentage = 2.5;
        public const int MaxCustomSyncNetworkMB = 8;

        public static readonly string[] CustomSyncTypes = {
            "AppCustomDataSync",
            "AppSelectiveSync",
            "AppConditionalSync",
            "CustomSync"
        };

        public static readonly string[] CustomSyncComponents = {
            "CustomDataDownload",
            "CustomDataUpload",
            "CustomDataProcessing",
            "CustomDataStorage",
            "Custom"
        };

        public static readonly string[] CustomSyncValidationTypes = {
            "AppCustomDataSyncValidation",
            "AppSelectiveSyncValidation",
            "AppConditionalSyncValidation",
            "CustomSyncValidation"
        };

        public static readonly string[] CustomSyncPerformanceMetrics = {
            "CustomSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomSyncValidationTimeMinutes = 18;
        public const int MaxCustomSyncMemoryValidationTimeMinutes = 10;
        public const int MaxCustomSyncCpuValidationTimeMinutes = 12;
        public const int MaxCustomSyncBatteryValidationTimeMinutes = 7;
        public const int MaxCustomSyncNetworkValidationTimeMinutes = 9;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de téléchargement de données
    /// </summary>
    public static class DataDownloadPerformance
    {
        public const int MaxDataDownloadTimeSeconds = 10;
        public const int MaxDataDownloadMemoryMB = 35;
        public const int MaxDataDownloadCpuPercentage = 18;
        public const int MaxDataDownloadBatteryPercentage = 2;
        public const int MaxDataDownloadNetworkMB = 8;

        public static readonly string[] DataDownloadTypes = {
            "AppDataDownload",
            "AppFileDownload",
            "AppResourceDownload",
            "CustomDataDownload"
        };

        public static readonly string[] DataDownloadComponents = {
            "DataDownload",
            "FileDownload",
            "ResourceDownload",
            "Custom"
        };

        public static readonly string[] DataDownloadValidationTypes = {
            "AppDataDownloadValidation",
            "AppFileDownloadValidation",
            "AppResourceDownloadValidation",
            "CustomDataDownloadValidation"
        };

        public static readonly string[] DataDownloadPerformanceMetrics = {
            "DataDownloadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataDownloadValidationTimeMinutes = 15;
        public const int MaxDataDownloadMemoryValidationTimeMinutes = 8;
        public const int MaxDataDownloadCpuValidationTimeMinutes = 10;
        public const int MaxDataDownloadBatteryValidationTimeMinutes = 6;
        public const int MaxDataDownloadNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de téléchargement de données
    /// </summary>
    public static class DataUploadPerformance
    {
        public const int MaxDataUploadTimeSeconds = 8;
        public const int MaxDataUploadMemoryMB = 30;
        public const int MaxDataUploadCpuPercentage = 15;
        public const int MaxDataUploadBatteryPercentage = 1.5;
        public const int MaxDataUploadNetworkMB = 6;

        public static readonly string[] DataUploadTypes = {
            "AppDataUpload",
            "AppFileUpload",
            "AppResourceUpload",
            "CustomDataUpload"
        };

        public static readonly string[] DataUploadComponents = {
            "DataUpload",
            "FileUpload",
            "ResourceUpload",
            "Custom"
        };

        public static readonly string[] DataUploadValidationTypes = {
            "AppDataUploadValidation",
            "AppFileUploadValidation",
            "AppResourceUploadValidation",
            "CustomDataUploadValidation"
        };

        public static readonly string[] DataUploadPerformanceMetrics = {
            "DataUploadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataUploadValidationTimeMinutes = 12;
        public const int MaxDataUploadMemoryValidationTimeMinutes = 6;
        public const int MaxDataUploadCpuValidationTimeMinutes = 8;
        public const int MaxDataUploadBatteryValidationTimeMinutes = 5;
        public const int MaxDataUploadNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement de données
    /// </summary>
    public static class DataProcessingPerformance
    {
        public const int MaxDataProcessingTimeSeconds = 5;
        public const int MaxDataProcessingMemoryMB = 25;
        public const int MaxDataProcessingCpuPercentage = 20;
        public const int MaxDataProcessingBatteryPercentage = 1;
        public const int MaxDataProcessingNetworkMB = 2;

        public static readonly string[] DataProcessingTypes = {
            "AppDataProcessing",
            "AppDataTransformation",
            "AppDataValidation",
            "CustomDataProcessing"
        };

        public static readonly string[] DataProcessingComponents = {
            "DataProcessing",
            "DataTransformation",
            "DataValidation",
            "Custom"
        };

        public static readonly string[] DataProcessingValidationTypes = {
            "AppDataProcessingValidation",
            "AppDataTransformationValidation",
            "AppDataValidationValidation",
            "CustomDataProcessingValidation"
        };

        public static readonly string[] DataProcessingPerformanceMetrics = {
            "DataProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataProcessingValidationTimeMinutes = 10;
        public const int MaxDataProcessingMemoryValidationTimeMinutes = 5;
        public const int MaxDataProcessingCpuValidationTimeMinutes = 7;
        public const int MaxDataProcessingBatteryValidationTimeMinutes = 4;
        public const int MaxDataProcessingNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de stockage de données
    /// </summary>
    public static class DataStoragePerformance
    {
        public const int MaxDataStorageTimeSeconds = 3;
        public const int MaxDataStorageMemoryMB = 20;
        public const int MaxDataStorageCpuPercentage = 12;
        public const int MaxDataStorageBatteryPercentage = 0.5;
        public const int MaxDataStorageNetworkMB = 1;

        public static readonly string[] DataStorageTypes = {
            "AppDataStorage",
            "AppDataPersistence",
            "AppDataCaching",
            "CustomDataStorage"
        };

        public static readonly string[] DataStorageComponents = {
            "DataStorage",
            "DataPersistence",
            "DataCaching",
            "Custom"
        };

        public static readonly string[] DataStorageValidationTypes = {
            "AppDataStorageValidation",
            "AppDataPersistenceValidation",
            "AppDataCachingValidation",
            "CustomDataStorageValidation"
        };

        public static readonly string[] DataStoragePerformanceMetrics = {
            "DataStorageTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataStorageValidationTimeMinutes = 8;
        public const int MaxDataStorageMemoryValidationTimeMinutes = 4;
        public const int MaxDataStorageCpuValidationTimeMinutes = 5;
        public const int MaxDataStorageBatteryValidationTimeMinutes = 3;
        public const int MaxDataStorageNetworkValidationTimeMinutes = 2;
    }
}
