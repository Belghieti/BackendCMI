using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance mobile
/// </summary>
public static class MobilePerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de base
    /// </summary>
    public static class BasicMobilePerformance
    {
        public const int MaxPageLoadTimeSeconds = 3;
        public const int MaxAppStartupTimeSeconds = 5;
        public const int MaxMemoryUsageMB = 100;
        public const int MaxBatteryDrainPercentage = 5;
        public const int MaxNetworkUsageMB = 10;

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

        public static readonly string[] MobilePerformanceTypes = {
            "AppStartupPerformance",
            "PageLoadingPerformance",
            "DataSyncPerformance",
            "OfflineModePerformance",
            "PushNotificationPerformance",
            "AnimationPerformance",
            "TransitionPerformance",
            "BackgroundTaskPerformance",
            "AnalyticsPerformance"
        };

        public static readonly string[] MobilePerformanceValidationTypes = {
            "AppStartupValidation",
            "PageLoadingValidation",
            "DataSyncValidation",
            "OfflineModeValidation",
            "PushNotificationValidation",
            "AnimationValidation",
            "TransitionValidation",
            "BackgroundTaskValidation",
            "AnalyticsValidation"
        };

        public const int MaxMobilePerformanceValidationTimeMinutes = 30;
        public const int MaxAppStartupValidationTimeMinutes = 10;
        public const int MaxPageLoadingValidationTimeMinutes = 15;
        public const int MaxDataSyncValidationTimeMinutes = 20;
        public const int MaxOfflineModeValidationTimeMinutes = 25;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de démarrage d'application
    /// </summary>
    public static class AppStartupPerformance
    {
        public const int MaxAppStartupTimeSeconds = 5;
        public const int MaxColdStartTimeSeconds = 8;
        public const int MaxWarmStartTimeSeconds = 3;
        public const int MaxHotStartTimeSeconds = 1;
        public const int MaxAppStartupMemoryMB = 50;

        public static readonly string[] AppStartupTypes = {
            "ColdStart",
            "WarmStart",
            "HotStart",
            "CustomStart"
        };

        public static readonly string[] AppStartupComponents = {
            "AppInitialization",
            "ResourceLoading",
            "DataLoading",
            "UI Rendering",
            "Custom"
        };

        public static readonly string[] AppStartupValidationTypes = {
            "ColdStartValidation",
            "WarmStartValidation",
            "HotStartValidation",
            "CustomStartValidation"
        };

        public static readonly string[] AppStartupPerformanceMetrics = {
            "StartupTime",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage",
            "BatteryUsage"
        };

        public const int MaxAppStartupValidationTimeMinutes = 12;
        public const int MaxColdStartValidationTimeMinutes = 8;
        public const int MaxWarmStartValidationTimeMinutes = 6;
        public const int MaxHotStartValidationTimeMinutes = 4;
        public const int MaxAppStartupMemoryValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de chargement de page
    /// </summary>
    public static class PageLoadingPerformance
    {
        public const int MaxPageLoadTimeSeconds = 3;
        public const int MaxFirstContentfulPaintSeconds = 2;
        public const int MaxLargestContentfulPaintSeconds = 2.5;
        public const int MaxFirstInputDelaySeconds = 0.1;
        public const int MaxCumulativeLayoutShift = 0.1;

        public static readonly string[] PageLoadingTypes = {
            "InitialPageLoad",
            "SubsequentPageLoad",
            "CachedPageLoad",
            "CustomPageLoad"
        };

        public static readonly string[] PageLoadingComponents = {
            "HTMLParsing",
            "CSSLoading",
            "JavaScriptLoading",
            "ImageLoading",
            "Custom"
        };

        public static readonly string[] PageLoadingValidationTypes = {
            "InitialPageLoadValidation",
            "SubsequentPageLoadValidation",
            "CachedPageLoadValidation",
            "CustomPageLoadValidation"
        };

        public static readonly string[] PageLoadingPerformanceMetrics = {
            "PageLoadTime",
            "FirstContentfulPaint",
            "LargestContentfulPaint",
            "FirstInputDelay",
            "CumulativeLayoutShift"
        };

        public const int MaxPageLoadingValidationTimeMinutes = 18;
        public const int MaxFirstContentfulPaintValidationTimeMinutes = 10;
        public const int MaxLargestContentfulPaintValidationTimeMinutes = 12;
        public const int MaxFirstInputDelayValidationTimeMinutes = 8;
        public const int MaxCumulativeLayoutShiftValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de données
    /// </summary>
    public static class DataSyncPerformance
    {
        public const int MaxDataSyncTimeSeconds = 10;
        public const int MaxDataSyncMemoryMB = 30;
        public const int MaxDataSyncNetworkMB = 5;
        public const int MaxDataSyncBatteryPercentage = 2;
        public const int MaxDataSyncRetryAttempts = 3;

        public static readonly string[] DataSyncTypes = {
            "InitialSync",
            "IncrementalSync",
            "FullSync",
            "CustomSync"
        };

        public static readonly string[] DataSyncComponents = {
            "DataDownload",
            "DataUpload",
            "DataProcessing",
            "DataStorage",
            "Custom"
        };

        public static readonly string[] DataSyncValidationTypes = {
            "InitialSyncValidation",
            "IncrementalSyncValidation",
            "FullSyncValidation",
            "CustomSyncValidation"
        };

        public static readonly string[] DataSyncPerformanceMetrics = {
            "SyncTime",
            "MemoryUsage",
            "NetworkUsage",
            "BatteryUsage",
            "RetryAttempts"
        };

        public const int MaxDataSyncValidationTimeMinutes = 25;
        public const int MaxDataSyncMemoryValidationTimeMinutes = 15;
        public const int MaxDataSyncNetworkValidationTimeMinutes = 12;
        public const int MaxDataSyncBatteryValidationTimeMinutes = 10;
        public const int MaxDataSyncRetryValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mode hors ligne
    /// </summary>
    public static class OfflineModePerformance
    {
        public const int MaxOfflineModeTimeSeconds = 5;
        public const int MaxOfflineModeMemoryMB = 20;
        public const int MaxOfflineModeStorageMB = 50;
        public const int MaxOfflineModeBatteryPercentage = 1;
        public const int MaxOfflineModeSyncTimeSeconds = 15;

        public static readonly string[] OfflineModeTypes = {
            "OfflineDataAccess",
            "OfflineDataModification",
            "OfflineDataSync",
            "CustomOfflineMode"
        };

        public static readonly string[] OfflineModeComponents = {
            "OfflineDataStorage",
            "OfflineDataAccess",
            "OfflineDataModification",
            "OfflineDataSync",
            "Custom"
        };

        public static readonly string[] OfflineModeValidationTypes = {
            "OfflineDataAccessValidation",
            "OfflineDataModificationValidation",
            "OfflineDataSyncValidation",
            "CustomOfflineModeValidation"
        };

        public static readonly string[] OfflineModePerformanceMetrics = {
            "OfflineModeTime",
            "MemoryUsage",
            "StorageUsage",
            "BatteryUsage",
            "SyncTime"
        };

        public const int MaxOfflineModeValidationTimeMinutes = 22;
        public const int MaxOfflineModeMemoryValidationTimeMinutes = 12;
        public const int MaxOfflineModeStorageValidationTimeMinutes = 15;
        public const int MaxOfflineModeBatteryValidationTimeMinutes = 8;
        public const int MaxOfflineModeSyncValidationTimeMinutes = 18;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de notifications push
    /// </summary>
    public static class PushNotificationPerformance
    {
        public const int MaxPushNotificationTimeSeconds = 2;
        public const int MaxPushNotificationMemoryMB = 10;
        public const int MaxPushNotificationNetworkMB = 1;
        public const int MaxPushNotificationBatteryPercentage = 0.5;
        public const int MaxPushNotificationDeliveryTimeSeconds = 5;

        public static readonly string[] PushNotificationTypes = {
            "TextNotification",
            "ImageNotification",
            "ActionNotification",
            "CustomNotification"
        };

        public static readonly string[] PushNotificationComponents = {
            "NotificationDelivery",
            "NotificationDisplay",
            "NotificationAction",
            "NotificationCustom"
        };

        public static readonly string[] PushNotificationValidationTypes = {
            "TextNotificationValidation",
            "ImageNotificationValidation",
            "ActionNotificationValidation",
            "CustomNotificationValidation"
        };

        public static readonly string[] PushNotificationPerformanceMetrics = {
            "NotificationTime",
            "MemoryUsage",
            "NetworkUsage",
            "BatteryUsage",
            "DeliveryTime"
        };

        public const int MaxPushNotificationValidationTimeMinutes = 15;
        public const int MaxPushNotificationMemoryValidationTimeMinutes = 8;
        public const int MaxPushNotificationNetworkValidationTimeMinutes = 6;
        public const int MaxPushNotificationBatteryValidationTimeMinutes = 5;
        public const int MaxPushNotificationDeliveryValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'animations
    /// </summary>
    public static class AnimationPerformance
    {
        public const int MaxAnimationTimeSeconds = 1;
        public const int MaxAnimationMemoryMB = 15;
        public const int MaxAnimationCpuPercentage = 20;
        public const int MaxAnimationBatteryPercentage = 0.5;
        public const int MaxAnimationFrameRate = 60;

        public static readonly string[] AnimationTypes = {
            "LoadingAnimation",
            "TransitionAnimation",
            "InteractiveAnimation",
            "CustomAnimation"
        };

        public static readonly string[] AnimationComponents = {
            "AnimationRendering",
            "AnimationProcessing",
            "AnimationCustom"
        };

        public static readonly string[] AnimationValidationTypes = {
            "LoadingAnimationValidation",
            "TransitionAnimationValidation",
            "InteractiveAnimationValidation",
            "CustomAnimationValidation"
        };

        public static readonly string[] AnimationPerformanceMetrics = {
            "AnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxAnimationValidationTimeMinutes = 12;
        public const int MaxAnimationMemoryValidationTimeMinutes = 6;
        public const int MaxAnimationCpuValidationTimeMinutes = 8;
        public const int MaxAnimationBatteryValidationTimeMinutes = 4;
        public const int MaxAnimationFrameRateValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions
    /// </summary>
    public static class TransitionPerformance
    {
        public const int MaxTransitionTimeSeconds = 0.5;
        public const int MaxTransitionMemoryMB = 10;
        public const int MaxTransitionCpuPercentage = 15;
        public const int MaxTransitionBatteryPercentage = 0.3;
        public const int MaxTransitionFrameRate = 60;

        public static readonly string[] TransitionTypes = {
            "PageTransition",
            "ModalTransition",
            "TabTransition",
            "CustomTransition"
        };

        public static readonly string[] TransitionComponents = {
            "TransitionRendering",
            "TransitionProcessing",
            "TransitionCustom"
        };

        public static readonly string[] TransitionValidationTypes = {
            "PageTransitionValidation",
            "ModalTransitionValidation",
            "TabTransitionValidation",
            "CustomTransitionValidation"
        };

        public static readonly string[] TransitionPerformanceMetrics = {
            "TransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxTransitionValidationTimeMinutes = 10;
        public const int MaxTransitionMemoryValidationTimeMinutes = 5;
        public const int MaxTransitionCpuValidationTimeMinutes = 6;
        public const int MaxTransitionBatteryValidationTimeMinutes = 3;
        public const int MaxTransitionFrameRateValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de tâches en arrière-plan
    /// </summary>
    public static class BackgroundTaskPerformance
    {
        public const int MaxBackgroundTaskTimeSeconds = 30;
        public const int MaxBackgroundTaskMemoryMB = 25;
        public const int MaxBackgroundTaskCpuPercentage = 10;
        public const int MaxBackgroundTaskBatteryPercentage = 2;
        public const int MaxBackgroundTaskNetworkMB = 3;

        public static readonly string[] BackgroundTaskTypes = {
            "DataSync",
            "NotificationProcessing",
            "CacheUpdate",
            "CustomBackgroundTask"
        };

        public static readonly string[] BackgroundTaskComponents = {
            "TaskExecution",
            "TaskScheduling",
            "TaskCustom"
        };

        public static readonly string[] BackgroundTaskValidationTypes = {
            "DataSyncValidation",
            "NotificationProcessingValidation",
            "CacheUpdateValidation",
            "CustomBackgroundTaskValidation"
        };

        public static readonly string[] BackgroundTaskPerformanceMetrics = {
            "TaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxBackgroundTaskValidationTimeMinutes = 20;
        public const int MaxBackgroundTaskMemoryValidationTimeMinutes = 12;
        public const int MaxBackgroundTaskCpuValidationTimeMinutes = 10;
        public const int MaxBackgroundTaskBatteryValidationTimeMinutes = 8;
        public const int MaxBackgroundTaskNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'analytics
    /// </summary>
    public static class AnalyticsPerformance
    {
        public const int MaxAnalyticsTimeSeconds = 1;
        public const int MaxAnalyticsMemoryMB = 5;
        public const int MaxAnalyticsCpuPercentage = 5;
        public const int MaxAnalyticsBatteryPercentage = 0.2;
        public const int MaxAnalyticsNetworkMB = 0.5;

        public static readonly string[] AnalyticsTypes = {
            "EventTracking",
            "PerformanceTracking",
            "ErrorTracking",
            "CustomAnalytics"
        };

        public static readonly string[] AnalyticsComponents = {
            "DataCollection",
            "DataProcessing",
            "DataTransmission",
            "AnalyticsCustom"
        };

        public static readonly string[] AnalyticsValidationTypes = {
            "EventTrackingValidation",
            "PerformanceTrackingValidation",
            "ErrorTrackingValidation",
            "CustomAnalyticsValidation"
        };

        public static readonly string[] AnalyticsPerformanceMetrics = {
            "AnalyticsTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAnalyticsValidationTimeMinutes = 8;
        public const int MaxAnalyticsMemoryValidationTimeMinutes = 4;
        public const int MaxAnalyticsCpuValidationTimeMinutes = 3;
        public const int MaxAnalyticsBatteryValidationTimeMinutes = 2;
        public const int MaxAnalyticsNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mémoire
    /// </summary>
    public static class MemoryPerformance
    {
        public const int MaxMemoryUsageMB = 100;
        public const int MaxMemoryLeakMB = 5;
        public const int MaxMemoryFragmentationPercentage = 10;
        public const int MaxMemoryGarbageCollectionTimeSeconds = 2;
        public const int MaxMemoryAllocationTimeSeconds = 1;

        public static readonly string[] MemoryTypes = {
            "HeapMemory",
            "StackMemory",
            "NativeMemory",
            "CustomMemory"
        };

        public static readonly string[] MemoryComponents = {
            "MemoryAllocation",
            "MemoryDeallocation",
            "MemoryGarbageCollection",
            "MemoryCustom"
        };

        public static readonly string[] MemoryValidationTypes = {
            "HeapMemoryValidation",
            "StackMemoryValidation",
            "NativeMemoryValidation",
            "CustomMemoryValidation"
        };

        public static readonly string[] MemoryPerformanceMetrics = {
            "MemoryUsage",
            "MemoryLeak",
            "MemoryFragmentation",
            "GarbageCollectionTime",
            "AllocationTime"
        };

        public const int MaxMemoryValidationTimeMinutes = 15;
        public const int MaxMemoryLeakValidationTimeMinutes = 10;
        public const int MaxMemoryFragmentationValidationTimeMinutes = 8;
        public const int MaxMemoryGarbageCollectionValidationTimeMinutes = 6;
        public const int MaxMemoryAllocationValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de batterie
    /// </summary>
    public static class BatteryPerformance
    {
        public const int MaxBatteryDrainPercentage = 5;
        public const int MaxBatteryDrainRatePercentagePerHour = 2;
        public const int MaxBatteryTemperatureCelsius = 40;
        public const int MaxBatteryVoltageVolts = 4.2;
        public const int MaxBatteryCurrentAmps = 2.0;

        public static readonly string[] BatteryTypes = {
            "BatteryUsage",
            "BatteryDrain",
            "BatteryTemperature",
            "CustomBattery"
        };

        public static readonly string[] BatteryComponents = {
            "BatteryMonitoring",
            "BatteryOptimization",
            "BatteryCustom"
        };

        public static readonly string[] BatteryValidationTypes = {
            "BatteryUsageValidation",
            "BatteryDrainValidation",
            "BatteryTemperatureValidation",
            "CustomBatteryValidation"
        };

        public static readonly string[] BatteryPerformanceMetrics = {
            "BatteryDrain",
            "BatteryDrainRate",
            "BatteryTemperature",
            "BatteryVoltage",
            "BatteryCurrent"
        };

        public const int MaxBatteryValidationTimeMinutes = 12;
        public const int MaxBatteryDrainValidationTimeMinutes = 8;
        public const int MaxBatteryDrainRateValidationTimeMinutes = 6;
        public const int MaxBatteryTemperatureValidationTimeMinutes = 4;
        public const int MaxBatteryVoltageValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de réseau
    /// </summary>
    public static class NetworkPerformance
    {
        public const int MaxNetworkUsageMB = 10;
        public const int MaxNetworkLatencySeconds = 2;
        public const int MaxNetworkThroughputMBps = 5;
        public const int MaxNetworkPacketLossPercentage = 1;
        public const int MaxNetworkRetryAttempts = 3;

        public static readonly string[] NetworkTypes = {
            "WiFi",
            "Cellular",
            "Bluetooth",
            "CustomNetwork"
        };

        public static readonly string[] NetworkComponents = {
            "NetworkConnection",
            "NetworkDataTransfer",
            "NetworkCustom"
        };

        public static readonly string[] NetworkValidationTypes = {
            "WiFiValidation",
            "CellularValidation",
            "BluetoothValidation",
            "CustomNetworkValidation"
        };

        public static readonly string[] NetworkPerformanceMetrics = {
            "NetworkUsage",
            "NetworkLatency",
            "NetworkThroughput",
            "PacketLoss",
            "RetryAttempts"
        };

        public const int MaxNetworkValidationTimeMinutes = 18;
        public const int MaxNetworkUsageValidationTimeMinutes = 10;
        public const int MaxNetworkLatencyValidationTimeMinutes = 8;
        public const int MaxNetworkThroughputValidationTimeMinutes = 12;
        public const int MaxNetworkPacketLossValidationTimeMinutes = 6;
    }
}
