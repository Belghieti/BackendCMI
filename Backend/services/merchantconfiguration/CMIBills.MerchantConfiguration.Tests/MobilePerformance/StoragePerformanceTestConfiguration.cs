using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de stockage pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de stockage mobile
/// </summary>
public static class StoragePerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de stockage interne
    /// </summary>
    public static class InternalStoragePerformance
    {
        public const int MaxInternalStorageUsageMB = 100;
        public const int MaxInternalStorageReadTimeSeconds = 2;
        public const int MaxInternalStorageWriteTimeSeconds = 3;
        public const int MaxInternalStorageMemoryMB = 25;
        public const int MaxInternalStorageCpuPercentage = 15;

        public static readonly string[] InternalStorageTypes = {
            "AppInternalStorage",
            "AppDataStorage",
            "AppCacheStorage",
            "CustomInternalStorage"
        };

        public static readonly string[] InternalStorageComponents = {
            "DataStorage",
            "CacheStorage",
            "CustomInternalStorage"
        };

        public static readonly string[] InternalStorageValidationTypes = {
            "AppInternalStorageValidation",
            "AppDataStorageValidation",
            "AppCacheStorageValidation",
            "CustomInternalStorageValidation"
        };

        public static readonly string[] InternalStoragePerformanceMetrics = {
            "InternalStorageUsage",
            "InternalStorageReadTime",
            "InternalStorageWriteTime",
            "MemoryUsage",
            "CpuUsage"
        };

        public const int MaxInternalStorageValidationTimeMinutes = 15;
        public const int MaxInternalStorageUsageValidationTimeMinutes = 8;
        public const int MaxInternalStorageReadValidationTimeMinutes = 6;
        public const int MaxInternalStorageWriteValidationTimeMinutes = 8;
        public const int MaxInternalStorageMemoryValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de stockage externe
    /// </summary>
    public static class ExternalStoragePerformance
    {
        public const int MaxExternalStorageUsageMB = 200;
        public const int MaxExternalStorageReadTimeSeconds = 3;
        public const int MaxExternalStorageWriteTimeSeconds = 4;
        public const int MaxExternalStorageMemoryMB = 30;
        public const int MaxExternalStorageCpuPercentage = 18;

        public static readonly string[] ExternalStorageTypes = {
            "AppExternalStorage",
            "AppSDCardStorage",
            "AppUSBStorage",
            "CustomExternalStorage"
        };

        public static readonly string[] ExternalStorageComponents = {
            "SDCardStorage",
            "USBStorage",
            "CustomExternalStorage"
        };

        public static readonly string[] ExternalStorageValidationTypes = {
            "AppExternalStorageValidation",
            "AppSDCardStorageValidation",
            "AppUSBStorageValidation",
            "CustomExternalStorageValidation"
        };

        public static readonly string[] ExternalStoragePerformanceMetrics = {
            "ExternalStorageUsage",
            "ExternalStorageReadTime",
            "ExternalStorageWriteTime",
            "MemoryUsage",
            "CpuUsage"
        };

        public const int MaxExternalStorageValidationTimeMinutes = 18;
        public const int MaxExternalStorageUsageValidationTimeMinutes = 10;
        public const int MaxExternalStorageReadValidationTimeMinutes = 8;
        public const int MaxExternalStorageWriteValidationTimeMinutes = 10;
        public const int MaxExternalStorageMemoryValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de stockage en nuage
    /// </summary>
    public static class CloudStoragePerformance
    {
        public const int MaxCloudStorageUsageMB = 500;
        public const int MaxCloudStorageReadTimeSeconds = 5;
        public const int MaxCloudStorageWriteTimeSeconds = 6;
        public const int MaxCloudStorageMemoryMB = 40;
        public const int MaxCloudStorageCpuPercentage = 20;

        public static readonly string[] CloudStorageTypes = {
            "AppCloudStorage",
            "AppGoogleDriveStorage",
            "AppDropboxStorage",
            "CustomCloudStorage"
        };

        public static readonly string[] CloudStorageComponents = {
            "GoogleDriveStorage",
            "DropboxStorage",
            "CustomCloudStorage"
        };

        public static readonly string[] CloudStorageValidationTypes = {
            "AppCloudStorageValidation",
            "AppGoogleDriveStorageValidation",
            "AppDropboxStorageValidation",
            "CustomCloudStorageValidation"
        };

        public static readonly string[] CloudStoragePerformanceMetrics = {
            "CloudStorageUsage",
            "CloudStorageReadTime",
            "CloudStorageWriteTime",
            "MemoryUsage",
            "CpuUsage"
        };

        public const int MaxCloudStorageValidationTimeMinutes = 22;
        public const int MaxCloudStorageUsageValidationTimeMinutes = 12;
        public const int MaxCloudStorageReadValidationTimeMinutes = 10;
        public const int MaxCloudStorageWriteValidationTimeMinutes = 12;
        public const int MaxCloudStorageMemoryValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de stockage personnalisé
    /// </summary>
    public static class CustomStoragePerformance
    {
        public const int MaxCustomStorageUsageMB = 150;
        public const int MaxCustomStorageReadTimeSeconds = 3.5;
        public const int MaxCustomStorageWriteTimeSeconds = 4.5;
        public const int MaxCustomStorageMemoryMB = 35;
        public const int MaxCustomStorageCpuPercentage = 16;

        public static readonly string[] CustomStorageTypes = {
            "AppCustomStorage",
            "AppEncryptedStorage",
            "AppCompressedStorage",
            "CustomStorage"
        };

        public static readonly string[] CustomStorageComponents = {
            "EncryptedStorage",
            "CompressedStorage",
            "CustomStorage"
        };

        public static readonly string[] CustomStorageValidationTypes = {
            "AppCustomStorageValidation",
            "AppEncryptedStorageValidation",
            "AppCompressedStorageValidation",
            "CustomStorageValidation"
        };

        public static readonly string[] CustomStoragePerformanceMetrics = {
            "CustomStorageUsage",
            "CustomStorageReadTime",
            "CustomStorageWriteTime",
            "MemoryUsage",
            "CpuUsage"
        };

        public const int MaxCustomStorageValidationTimeMinutes = 20;
        public const int MaxCustomStorageUsageValidationTimeMinutes = 10;
        public const int MaxCustomStorageReadValidationTimeMinutes = 8;
        public const int MaxCustomStorageWriteValidationTimeMinutes = 10;
        public const int MaxCustomStorageMemoryValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de lecture de stockage
    /// </summary>
    public static class StorageReadPerformance
    {
        public const int MaxStorageReadTimeSeconds = 2;
        public const int MaxStorageReadMemoryMB = 20;
        public const int MaxStorageReadCpuPercentage = 12;
        public const int MaxStorageReadBatteryPercentage = 0.8;
        public const int MaxStorageReadNetworkMB = 1;

        public static readonly string[] StorageReadTypes = {
            "AppStorageRead",
            "AppSequentialRead",
            "AppRandomRead",
            "CustomStorageRead"
        };

        public static readonly string[] StorageReadComponents = {
            "SequentialRead",
            "RandomRead",
            "CustomStorageRead"
        };

        public static readonly string[] StorageReadValidationTypes = {
            "AppStorageReadValidation",
            "AppSequentialReadValidation",
            "AppRandomReadValidation",
            "CustomStorageReadValidation"
        };

        public static readonly string[] StorageReadPerformanceMetrics = {
            "StorageReadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxStorageReadValidationTimeMinutes = 10;
        public const int MaxStorageReadMemoryValidationTimeMinutes = 5;
        public const int MaxStorageReadCpuValidationTimeMinutes = 6;
        public const int MaxStorageReadBatteryValidationTimeMinutes = 4;
        public const int MaxStorageReadNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'écriture de stockage
    /// </summary>
    public static class StorageWritePerformance
    {
        public const int MaxStorageWriteTimeSeconds = 3;
        public const int MaxStorageWriteMemoryMB = 25;
        public const int MaxStorageWriteCpuPercentage = 15;
        public const int MaxStorageWriteBatteryPercentage = 1;
        public const int MaxStorageWriteNetworkMB = 1.5;

        public static readonly string[] StorageWriteTypes = {
            "AppStorageWrite",
            "AppSequentialWrite",
            "AppRandomWrite",
            "CustomStorageWrite"
        };

        public static readonly string[] StorageWriteComponents = {
            "SequentialWrite",
            "RandomWrite",
            "CustomStorageWrite"
        };

        public static readonly string[] StorageWriteValidationTypes = {
            "AppStorageWriteValidation",
            "AppSequentialWriteValidation",
            "AppRandomWriteValidation",
            "CustomStorageWriteValidation"
        };

        public static readonly string[] StorageWritePerformanceMetrics = {
            "StorageWriteTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxStorageWriteValidationTimeMinutes = 12;
        public const int MaxStorageWriteMemoryValidationTimeMinutes = 6;
        public const int MaxStorageWriteCpuValidationTimeMinutes = 7;
        public const int MaxStorageWriteBatteryValidationTimeMinutes = 5;
        public const int MaxStorageWriteNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache de stockage
    /// </summary>
    public static class StorageCachePerformance
    {
        public const int MaxStorageCacheTimeSeconds = 1;
        public const int MaxStorageCacheMemoryMB = 15;
        public const int MaxStorageCacheCpuPercentage = 8;
        public const int MaxStorageCacheBatteryPercentage = 0.5;
        public const int MaxStorageCacheNetworkMB = 0.5;

        public static readonly string[] StorageCacheTypes = {
            "AppStorageCache",
            "AppReadCache",
            "AppWriteCache",
            "CustomStorageCache"
        };

        public static readonly string[] StorageCacheComponents = {
            "ReadCache",
            "WriteCache",
            "CustomStorageCache"
        };

        public static readonly string[] StorageCacheValidationTypes = {
            "AppStorageCacheValidation",
            "AppReadCacheValidation",
            "AppWriteCacheValidation",
            "CustomStorageCacheValidation"
        };

        public static readonly string[] StorageCachePerformanceMetrics = {
            "StorageCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxStorageCacheValidationTimeMinutes = 6;
        public const int MaxStorageCacheMemoryValidationTimeMinutes = 3;
        public const int MaxStorageCacheCpuValidationTimeMinutes = 4;
        public const int MaxStorageCacheBatteryValidationTimeMinutes = 2;
        public const int MaxStorageCacheNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de fragmentation de stockage
    /// </summary>
    public static class StorageFragmentationPerformance
    {
        public const int MaxStorageFragmentationPercentage = 15;
        public const int MaxStorageFragmentationTimeSeconds = 5;
        public const int MaxStorageFragmentationMemoryMB = 20;
        public const int MaxStorageFragmentationCpuPercentage = 10;
        public const int MaxStorageFragmentationBatteryPercentage = 0.8;

        public static readonly string[] StorageFragmentationTypes = {
            "AppStorageFragmentation",
            "AppFileFragmentation",
            "AppDiskFragmentation",
            "CustomStorageFragmentation"
        };

        public static readonly string[] StorageFragmentationComponents = {
            "FileFragmentation",
            "DiskFragmentation",
            "CustomStorageFragmentation"
        };

        public static readonly string[] StorageFragmentationValidationTypes = {
            "AppStorageFragmentationValidation",
            "AppFileFragmentationValidation",
            "AppDiskFragmentationValidation",
            "CustomStorageFragmentationValidation"
        };

        public static readonly string[] StorageFragmentationPerformanceMetrics = {
            "StorageFragmentationPercentage",
            "StorageFragmentationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage"
        };

        public const int MaxStorageFragmentationValidationTimeMinutes = 8;
        public const int MaxStorageFragmentationMemoryValidationTimeMinutes = 4;
        public const int MaxStorageFragmentationCpuValidationTimeMinutes = 5;
        public const int MaxStorageFragmentationBatteryValidationTimeMinutes = 3;
        public const int MaxStorageFragmentationNetworkValidationTimeMinutes = 2;
    }
}