using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de cache pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de cache mobile
/// </summary>
public static class CachePerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de cache de données
    /// </summary>
    public static class DataCachePerformance
    {
        public const int MaxDataCacheTimeSeconds = 1;
        public const int MaxDataCacheMemoryMB = 15;
        public const int MaxDataCacheCpuPercentage = 8;
        public const int MaxDataCacheBatteryPercentage = 0.5;
        public const int MaxDataCacheNetworkMB = 0.5;

        public static readonly string[] DataCacheTypes = {
            "AppDataCache",
            "AppMemoryCache",
            "AppDiskCache",
            "CustomDataCache"
        };

        public static readonly string[] DataCacheComponents = {
            "MemoryCache",
            "DiskCache",
            "CustomDataCache"
        };

        public static readonly string[] DataCacheValidationTypes = {
            "AppDataCacheValidation",
            "AppMemoryCacheValidation",
            "AppDiskCacheValidation",
            "CustomDataCacheValidation"
        };

        public static readonly string[] DataCachePerformanceMetrics = {
            "DataCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataCacheValidationTimeMinutes = 4;
        public const int MaxDataCacheMemoryValidationTimeMinutes = 2;
        public const int MaxDataCacheCpuValidationTimeMinutes = 3;
        public const int MaxDataCacheBatteryValidationTimeMinutes = 2;
        public const int MaxDataCacheNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache de fichiers
    /// </summary>
    public static class FileCachePerformance
    {
        public const int MaxFileCacheTimeSeconds = 1.5;
        public const int MaxFileCacheMemoryMB = 20;
        public const int MaxFileCacheCpuPercentage = 10;
        public const int MaxFileCacheBatteryPercentage = 0.8;
        public const int MaxFileCacheNetworkMB = 1;

        public static readonly string[] FileCacheTypes = {
            "AppFileCache",
            "AppImageCache",
            "AppDocumentCache",
            "CustomFileCache"
        };

        public static readonly string[] FileCacheComponents = {
            "ImageCache",
            "DocumentCache",
            "CustomFileCache"
        };

        public static readonly string[] FileCacheValidationTypes = {
            "AppFileCacheValidation",
            "AppImageCacheValidation",
            "AppDocumentCacheValidation",
            "CustomFileCacheValidation"
        };

        public static readonly string[] FileCachePerformanceMetrics = {
            "FileCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFileCacheValidationTimeMinutes = 6;
        public const int MaxFileCacheMemoryValidationTimeMinutes = 3;
        public const int MaxFileCacheCpuValidationTimeMinutes = 4;
        public const int MaxFileCacheBatteryValidationTimeMinutes = 3;
        public const int MaxFileCacheNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache de réseau
    /// </summary>
    public static class NetworkCachePerformance
    {
        public const int MaxNetworkCacheTimeSeconds = 0.8;
        public const int MaxNetworkCacheMemoryMB = 10;
        public const int MaxNetworkCacheCpuPercentage = 6;
        public const int MaxNetworkCacheBatteryPercentage = 0.4;
        public const int MaxNetworkCacheNetworkMB = 0.8;

        public static readonly string[] NetworkCacheTypes = {
            "AppNetworkCache",
            "AppHttpCache",
            "AppApiCache",
            "CustomNetworkCache"
        };

        public static readonly string[] NetworkCacheComponents = {
            "HttpCache",
            "ApiCache",
            "CustomNetworkCache"
        };

        public static readonly string[] NetworkCacheValidationTypes = {
            "AppNetworkCacheValidation",
            "AppHttpCacheValidation",
            "AppApiCacheValidation",
            "CustomNetworkCacheValidation"
        };

        public static readonly string[] NetworkCachePerformanceMetrics = {
            "NetworkCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkCacheValidationTimeMinutes = 3;
        public const int MaxNetworkCacheMemoryValidationTimeMinutes = 2;
        public const int MaxNetworkCacheCpuValidationTimeMinutes = 2;
        public const int MaxNetworkCacheBatteryValidationTimeMinutes = 1;
        public const int MaxNetworkCacheNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache personnalisé
    /// </summary>
    public static class CustomCachePerformance
    {
        public const int MaxCustomCacheTimeSeconds = 2;
        public const int MaxCustomCacheMemoryMB = 25;
        public const int MaxCustomCacheCpuPercentage = 12;
        public const int MaxCustomCacheBatteryPercentage = 1;
        public const int MaxCustomCacheNetworkMB = 1.5;

        public static readonly string[] CustomCacheTypes = {
            "AppCustomCache",
            "AppBusinessLogicCache",
            "AppUserInterfaceCache",
            "CustomCache"
        };

        public static readonly string[] CustomCacheComponents = {
            "BusinessLogicCache",
            "UserInterfaceCache",
            "CustomCache"
        };

        public static readonly string[] CustomCacheValidationTypes = {
            "AppCustomCacheValidation",
            "AppBusinessLogicCacheValidation",
            "AppUserInterfaceCacheValidation",
            "CustomCacheValidation"
        };

        public static readonly string[] CustomCachePerformanceMetrics = {
            "CustomCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomCacheValidationTimeMinutes = 8;
        public const int MaxCustomCacheMemoryValidationTimeMinutes = 4;
        public const int MaxCustomCacheCpuValidationTimeMinutes = 5;
        public const int MaxCustomCacheBatteryValidationTimeMinutes = 3;
        public const int MaxCustomCacheNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache en mémoire
    /// </summary>
    public static class MemoryCachePerformance
    {
        public const int MaxMemoryCacheTimeSeconds = 0.5;
        public const int MaxMemoryCacheMemoryMB = 8;
        public const int MaxMemoryCacheCpuPercentage = 4;
        public const int MaxMemoryCacheBatteryPercentage = 0.3;
        public const int MaxMemoryCacheNetworkMB = 0.2;

        public static readonly string[] MemoryCacheTypes = {
            "AppMemoryCache",
            "AppLRUCache",
            "AppFIFOCache",
            "CustomMemoryCache"
        };

        public static readonly string[] MemoryCacheComponents = {
            "LRUCache",
            "FIFOCache",
            "CustomMemoryCache"
        };

        public static readonly string[] MemoryCacheValidationTypes = {
            "AppMemoryCacheValidation",
            "AppLRUCacheValidation",
            "AppFIFOCacheValidation",
            "CustomMemoryCacheValidation"
        };

        public static readonly string[] MemoryCachePerformanceMetrics = {
            "MemoryCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMemoryCacheValidationTimeMinutes = 2;
        public const int MaxMemoryCacheMemoryValidationTimeMinutes = 1;
        public const int MaxMemoryCacheCpuValidationTimeMinutes = 2;
        public const int MaxMemoryCacheBatteryValidationTimeMinutes = 1;
        public const int MaxMemoryCacheNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache sur disque
    /// </summary>
    public static class DiskCachePerformance
    {
        public const int MaxDiskCacheTimeSeconds = 1.2;
        public const int MaxDiskCacheMemoryMB = 12;
        public const int MaxDiskCacheCpuPercentage = 6;
        public const int MaxDiskCacheBatteryPercentage = 0.5;
        public const int MaxDiskCacheNetworkMB = 0.3;

        public static readonly string[] DiskCacheTypes = {
            "AppDiskCache",
            "AppFileSystemCache",
            "AppDatabaseCache",
            "CustomDiskCache"
        };

        public static readonly string[] DiskCacheComponents = {
            "FileSystemCache",
            "DatabaseCache",
            "CustomDiskCache"
        };

        public static readonly string[] DiskCacheValidationTypes = {
            "AppDiskCacheValidation",
            "AppFileSystemCacheValidation",
            "AppDatabaseCacheValidation",
            "CustomDiskCacheValidation"
        };

        public static readonly string[] DiskCachePerformanceMetrics = {
            "DiskCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDiskCacheValidationTimeMinutes = 4;
        public const int MaxDiskCacheMemoryValidationTimeMinutes = 2;
        public const int MaxDiskCacheCpuValidationTimeMinutes = 3;
        public const int MaxDiskCacheBatteryValidationTimeMinutes = 2;
        public const int MaxDiskCacheNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache distribué
    /// </summary>
    public static class DistributedCachePerformance
    {
        public const int MaxDistributedCacheTimeSeconds = 2.5;
        public const int MaxDistributedCacheMemoryMB = 30;
        public const int MaxDistributedCacheCpuPercentage = 15;
        public const int MaxDistributedCacheBatteryPercentage = 1.2;
        public const int MaxDistributedCacheNetworkMB = 2;

        public static readonly string[] DistributedCacheTypes = {
            "AppDistributedCache",
            "AppClusterCache",
            "AppReplicatedCache",
            "CustomDistributedCache"
        };

        public static readonly string[] DistributedCacheComponents = {
            "ClusterCache",
            "ReplicatedCache",
            "CustomDistributedCache"
        };

        public static readonly string[] DistributedCacheValidationTypes = {
            "AppDistributedCacheValidation",
            "AppClusterCacheValidation",
            "AppReplicatedCacheValidation",
            "CustomDistributedCacheValidation"
        };

        public static readonly string[] DistributedCachePerformanceMetrics = {
            "DistributedCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDistributedCacheValidationTimeMinutes = 10;
        public const int MaxDistributedCacheMemoryValidationTimeMinutes = 5;
        public const int MaxDistributedCacheCpuValidationTimeMinutes = 6;
        public const int MaxDistributedCacheBatteryValidationTimeMinutes = 4;
        public const int MaxDistributedCacheNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cache intelligent
    /// </summary>
    public static class IntelligentCachePerformance
    {
        public const int MaxIntelligentCacheTimeSeconds = 1.8;
        public const int MaxIntelligentCacheMemoryMB = 22;
        public const int MaxIntelligentCacheCpuPercentage = 11;
        public const int MaxIntelligentCacheBatteryPercentage = 0.9;
        public const int MaxIntelligentCacheNetworkMB = 1.2;

        public static readonly string[] IntelligentCacheTypes = {
            "AppIntelligentCache",
            "AppPredictiveCache",
            "AppAdaptiveCache",
            "CustomIntelligentCache"
        };

        public static readonly string[] IntelligentCacheComponents = {
            "PredictiveCache",
            "AdaptiveCache",
            "CustomIntelligentCache"
        };

        public static readonly string[] IntelligentCacheValidationTypes = {
            "AppIntelligentCacheValidation",
            "AppPredictiveCacheValidation",
            "AppAdaptiveCacheValidation",
            "CustomIntelligentCacheValidation"
        };

        public static readonly string[] IntelligentCachePerformanceMetrics = {
            "IntelligentCacheTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxIntelligentCacheValidationTimeMinutes = 7;
        public const int MaxIntelligentCacheMemoryValidationTimeMinutes = 4;
        public const int MaxIntelligentCacheCpuValidationTimeMinutes = 4;
        public const int MaxIntelligentCacheBatteryValidationTimeMinutes = 3;
        public const int MaxIntelligentCacheNetworkValidationTimeMinutes = 3;
    }
}