using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de tâches en arrière-plan pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de tâches en arrière-plan mobile
/// </summary>
public static class BackgroundTaskPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de données en arrière-plan
    /// </summary>
    public static class DataSyncBackgroundTaskPerformance
    {
        public const int MaxDataSyncBackgroundTaskTimeSeconds = 30;
        public const int MaxDataSyncBackgroundTaskMemoryMB = 40;
        public const int MaxDataSyncBackgroundTaskCpuPercentage = 15;
        public const int MaxDataSyncBackgroundTaskBatteryPercentage = 2;
        public const int MaxDataSyncBackgroundTaskNetworkMB = 5;

        public static readonly string[] DataSyncBackgroundTaskTypes = {
            "AppDataSyncBackgroundTask",
            "AppPeriodicDataSyncBackgroundTask",
            "AppScheduledDataSyncBackgroundTask",
            "CustomDataSyncBackgroundTask"
        };

        public static readonly string[] DataSyncBackgroundTaskComponents = {
            "DataSyncExecution",
            "DataSyncScheduling",
            "DataSyncCustom"
        };

        public static readonly string[] DataSyncBackgroundTaskValidationTypes = {
            "AppDataSyncBackgroundTaskValidation",
            "AppPeriodicDataSyncBackgroundTaskValidation",
            "AppScheduledDataSyncBackgroundTaskValidation",
            "CustomDataSyncBackgroundTaskValidation"
        };

        public static readonly string[] DataSyncBackgroundTaskPerformanceMetrics = {
            "DataSyncBackgroundTaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataSyncBackgroundTaskValidationTimeMinutes = 25;
        public const int MaxDataSyncBackgroundTaskMemoryValidationTimeMinutes = 15;
        public const int MaxDataSyncBackgroundTaskCpuValidationTimeMinutes = 12;
        public const int MaxDataSyncBackgroundTaskBatteryValidationTimeMinutes = 10;
        public const int MaxDataSyncBackgroundTaskNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement de notifications en arrière-plan
    /// </summary>
    public static class NotificationProcessingBackgroundTaskPerformance
    {
        public const int MaxNotificationProcessingBackgroundTaskTimeSeconds = 20;
        public const int MaxNotificationProcessingBackgroundTaskMemoryMB = 30;
        public const int MaxNotificationProcessingBackgroundTaskCpuPercentage = 12;
        public const int MaxNotificationProcessingBackgroundTaskBatteryPercentage = 1.5;
        public const int MaxNotificationProcessingBackgroundTaskNetworkMB = 3;

        public static readonly string[] NotificationProcessingBackgroundTaskTypes = {
            "AppNotificationProcessingBackgroundTask",
            "AppPushNotificationProcessingBackgroundTask",
            "AppLocalNotificationProcessingBackgroundTask",
            "CustomNotificationProcessingBackgroundTask"
        };

        public static readonly string[] NotificationProcessingBackgroundTaskComponents = {
            "NotificationProcessingExecution",
            "NotificationProcessingScheduling",
            "NotificationProcessingCustom"
        };

        public static readonly string[] NotificationProcessingBackgroundTaskValidationTypes = {
            "AppNotificationProcessingBackgroundTaskValidation",
            "AppPushNotificationProcessingBackgroundTaskValidation",
            "AppLocalNotificationProcessingBackgroundTaskValidation",
            "CustomNotificationProcessingBackgroundTaskValidation"
        };

        public static readonly string[] NotificationProcessingBackgroundTaskPerformanceMetrics = {
            "NotificationProcessingBackgroundTaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNotificationProcessingBackgroundTaskValidationTimeMinutes = 20;
        public const int MaxNotificationProcessingBackgroundTaskMemoryValidationTimeMinutes = 12;
        public const int MaxNotificationProcessingBackgroundTaskCpuValidationTimeMinutes = 10;
        public const int MaxNotificationProcessingBackgroundTaskBatteryValidationTimeMinutes = 8;
        public const int MaxNotificationProcessingBackgroundTaskNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mise à jour de cache en arrière-plan
    /// </summary>
    public static class CacheUpdateBackgroundTaskPerformance
    {
        public const int MaxCacheUpdateBackgroundTaskTimeSeconds = 15;
        public const int MaxCacheUpdateBackgroundTaskMemoryMB = 25;
        public const int MaxCacheUpdateBackgroundTaskCpuPercentage = 10;
        public const int MaxCacheUpdateBackgroundTaskBatteryPercentage = 1;
        public const int MaxCacheUpdateBackgroundTaskNetworkMB = 2;

        public static readonly string[] CacheUpdateBackgroundTaskTypes = {
            "AppCacheUpdateBackgroundTask",
            "AppPeriodicCacheUpdateBackgroundTask",
            "AppScheduledCacheUpdateBackgroundTask",
            "CustomCacheUpdateBackgroundTask"
        };

        public static readonly string[] CacheUpdateBackgroundTaskComponents = {
            "CacheUpdateExecution",
            "CacheUpdateScheduling",
            "CacheUpdateCustom"
        };

        public static readonly string[] CacheUpdateBackgroundTaskValidationTypes = {
            "AppCacheUpdateBackgroundTaskValidation",
            "AppPeriodicCacheUpdateBackgroundTaskValidation",
            "AppScheduledCacheUpdateBackgroundTaskValidation",
            "CustomCacheUpdateBackgroundTaskValidation"
        };

        public static readonly string[] CacheUpdateBackgroundTaskPerformanceMetrics = {
            "CacheUpdateBackgroundTaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCacheUpdateBackgroundTaskValidationTimeMinutes = 15;
        public const int MaxCacheUpdateBackgroundTaskMemoryValidationTimeMinutes = 8;
        public const int MaxCacheUpdateBackgroundTaskCpuValidationTimeMinutes = 8;
        public const int MaxCacheUpdateBackgroundTaskBatteryValidationTimeMinutes = 6;
        public const int MaxCacheUpdateBackgroundTaskNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de tâches en arrière-plan personnalisées
    /// </summary>
    public static class CustomBackgroundTaskPerformance
    {
        public const int MaxCustomBackgroundTaskTimeSeconds = 25;
        public const int MaxCustomBackgroundTaskMemoryMB = 35;
        public const int MaxCustomBackgroundTaskCpuPercentage = 18;
        public const int MaxCustomBackgroundTaskBatteryPercentage = 2.5;
        public const int MaxCustomBackgroundTaskNetworkMB = 4;

        public static readonly string[] CustomBackgroundTaskTypes = {
            "AppCustomBackgroundTask",
            "AppComplexBackgroundTask",
            "AppMultiStepBackgroundTask",
            "CustomBackgroundTask"
        };

        public static readonly string[] CustomBackgroundTaskComponents = {
            "CustomBackgroundTaskExecution",
            "CustomBackgroundTaskScheduling",
            "CustomBackgroundTaskCustom"
        };

        public static readonly string[] CustomBackgroundTaskValidationTypes = {
            "AppCustomBackgroundTaskValidation",
            "AppComplexBackgroundTaskValidation",
            "AppMultiStepBackgroundTaskValidation",
            "CustomBackgroundTaskValidation"
        };

        public static readonly string[] CustomBackgroundTaskPerformanceMetrics = {
            "CustomBackgroundTaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomBackgroundTaskValidationTimeMinutes = 22;
        public const int MaxCustomBackgroundTaskMemoryValidationTimeMinutes = 12;
        public const int MaxCustomBackgroundTaskCpuValidationTimeMinutes = 15;
        public const int MaxCustomBackgroundTaskBatteryValidationTimeMinutes = 10;
        public const int MaxCustomBackgroundTaskNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'exécution de tâches en arrière-plan
    /// </summary>
    public static class BackgroundTaskExecutionPerformance
    {
        public const int MaxBackgroundTaskExecutionTimeSeconds = 20;
        public const int MaxBackgroundTaskExecutionMemoryMB = 30;
        public const int MaxBackgroundTaskExecutionCpuPercentage = 15;
        public const int MaxBackgroundTaskExecutionBatteryPercentage = 1.5;
        public const int MaxBackgroundTaskExecutionNetworkMB = 3;

        public static readonly string[] BackgroundTaskExecutionTypes = {
            "AppBackgroundTaskExecution",
            "AppPeriodicTaskExecution",
            "AppScheduledTaskExecution",
            "CustomBackgroundTaskExecution"
        };

        public static readonly string[] BackgroundTaskExecutionComponents = {
            "TaskExecution",
            "TaskScheduling",
            "TaskCustom"
        };

        public static readonly string[] BackgroundTaskExecutionValidationTypes = {
            "AppBackgroundTaskExecutionValidation",
            "AppPeriodicTaskExecutionValidation",
            "AppScheduledTaskExecutionValidation",
            "CustomBackgroundTaskExecutionValidation"
        };

        public static readonly string[] BackgroundTaskExecutionPerformanceMetrics = {
            "BackgroundTaskExecutionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxBackgroundTaskExecutionValidationTimeMinutes = 18;
        public const int MaxBackgroundTaskExecutionMemoryValidationTimeMinutes = 10;
        public const int MaxBackgroundTaskExecutionCpuValidationTimeMinutes = 12;
        public const int MaxBackgroundTaskExecutionBatteryValidationTimeMinutes = 8;
        public const int MaxBackgroundTaskExecutionNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de planification de tâches en arrière-plan
    /// </summary>
    public static class BackgroundTaskSchedulingPerformance
    {
        public const int MaxBackgroundTaskSchedulingTimeSeconds = 5;
        public const int MaxBackgroundTaskSchedulingMemoryMB = 15;
        public const int MaxBackgroundTaskSchedulingCpuPercentage = 8;
        public const int MaxBackgroundTaskSchedulingBatteryPercentage = 0.5;
        public const int MaxBackgroundTaskSchedulingNetworkMB = 1;

        public static readonly string[] BackgroundTaskSchedulingTypes = {
            "AppBackgroundTaskScheduling",
            "AppPeriodicTaskScheduling",
            "AppScheduledTaskScheduling",
            "CustomBackgroundTaskScheduling"
        };

        public static readonly string[] BackgroundTaskSchedulingComponents = {
            "TaskScheduling",
            "TaskCustom"
        };

        public static readonly string[] BackgroundTaskSchedulingValidationTypes = {
            "AppBackgroundTaskSchedulingValidation",
            "AppPeriodicTaskSchedulingValidation",
            "AppScheduledTaskSchedulingValidation",
            "CustomBackgroundTaskSchedulingValidation"
        };

        public static readonly string[] BackgroundTaskSchedulingPerformanceMetrics = {
            "BackgroundTaskSchedulingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxBackgroundTaskSchedulingValidationTimeMinutes = 8;
        public const int MaxBackgroundTaskSchedulingMemoryValidationTimeMinutes = 4;
        public const int MaxBackgroundTaskSchedulingCpuValidationTimeMinutes = 5;
        public const int MaxBackgroundTaskSchedulingBatteryValidationTimeMinutes = 3;
        public const int MaxBackgroundTaskSchedulingNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de tâches périodiques en arrière-plan
    /// </summary>
    public static class PeriodicBackgroundTaskPerformance
    {
        public const int MaxPeriodicBackgroundTaskTimeSeconds = 25;
        public const int MaxPeriodicBackgroundTaskMemoryMB = 35;
        public const int MaxPeriodicBackgroundTaskCpuPercentage = 12;
        public const int MaxPeriodicBackgroundTaskBatteryPercentage = 1.8;
        public const int MaxPeriodicBackgroundTaskNetworkMB = 4;

        public static readonly string[] PeriodicBackgroundTaskTypes = {
            "AppPeriodicBackgroundTask",
            "AppDailyPeriodicBackgroundTask",
            "AppHourlyPeriodicBackgroundTask",
            "CustomPeriodicBackgroundTask"
        };

        public static readonly string[] PeriodicBackgroundTaskComponents = {
            "PeriodicTaskExecution",
            "PeriodicTaskScheduling",
            "PeriodicTaskCustom"
        };

        public static readonly string[] PeriodicBackgroundTaskValidationTypes = {
            "AppPeriodicBackgroundTaskValidation",
            "AppDailyPeriodicBackgroundTaskValidation",
            "AppHourlyPeriodicBackgroundTaskValidation",
            "CustomPeriodicBackgroundTaskValidation"
        };

        public static readonly string[] PeriodicBackgroundTaskPerformanceMetrics = {
            "PeriodicBackgroundTaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxPeriodicBackgroundTaskValidationTimeMinutes = 20;
        public const int MaxPeriodicBackgroundTaskMemoryValidationTimeMinutes = 12;
        public const int MaxPeriodicBackgroundTaskCpuValidationTimeMinutes = 10;
        public const int MaxPeriodicBackgroundTaskBatteryValidationTimeMinutes = 8;
        public const int MaxPeriodicBackgroundTaskNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de tâches planifiées en arrière-plan
    /// </summary>
    public static class ScheduledBackgroundTaskPerformance
    {
        public const int MaxScheduledBackgroundTaskTimeSeconds = 22;
        public const int MaxScheduledBackgroundTaskMemoryMB = 32;
        public const int MaxScheduledBackgroundTaskCpuPercentage = 14;
        public const int MaxScheduledBackgroundTaskBatteryPercentage = 1.6;
        public const int MaxScheduledBackgroundTaskNetworkMB = 3.5;

        public static readonly string[] ScheduledBackgroundTaskTypes = {
            "AppScheduledBackgroundTask",
            "AppTimeBasedScheduledBackgroundTask",
            "AppEventBasedScheduledBackgroundTask",
            "CustomScheduledBackgroundTask"
        };

        public static readonly string[] ScheduledBackgroundTaskComponents = {
            "ScheduledTaskExecution",
            "ScheduledTaskScheduling",
            "ScheduledTaskCustom"
        };

        public static readonly string[] ScheduledBackgroundTaskValidationTypes = {
            "AppScheduledBackgroundTaskValidation",
            "AppTimeBasedScheduledBackgroundTaskValidation",
            "AppEventBasedScheduledBackgroundTaskValidation",
            "CustomScheduledBackgroundTaskValidation"
        };

        public static readonly string[] ScheduledBackgroundTaskPerformanceMetrics = {
            "ScheduledBackgroundTaskTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxScheduledBackgroundTaskValidationTimeMinutes = 18;
        public const int MaxScheduledBackgroundTaskMemoryValidationTimeMinutes = 10;
        public const int MaxScheduledBackgroundTaskCpuValidationTimeMinutes = 11;
        public const int MaxScheduledBackgroundTaskBatteryValidationTimeMinutes = 7;
        public const int MaxScheduledBackgroundTaskNetworkValidationTimeMinutes = 6;
    }
}
