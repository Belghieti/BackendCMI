using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de CPU pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de CPU mobile
/// </summary>
public static class CpuPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile d'utilisation de CPU
    /// </summary>
    public static class CpuUsagePerformance
    {
        public const int MaxCpuUsagePercentage = 25;
        public const int MaxCpuUsageMemoryMB = 30;
        public const int MaxCpuUsageBatteryPercentage = 2;
        public const int MaxCpuUsageNetworkMB = 2;
        public const int MaxCpuUsageTemperatureCelsius = 45;

        public static readonly string[] CpuUsageTypes = {
            "AppCpuUsage",
            "AppForegroundCpuUsage",
            "AppBackgroundCpuUsage",
            "CustomCpuUsage"
        };

        public static readonly string[] CpuUsageComponents = {
            "ForegroundCpuUsage",
            "BackgroundCpuUsage",
            "CustomCpuUsage"
        };

        public static readonly string[] CpuUsageValidationTypes = {
            "AppCpuUsageValidation",
            "AppForegroundCpuUsageValidation",
            "AppBackgroundCpuUsageValidation",
            "CustomCpuUsageValidation"
        };

        public static readonly string[] CpuUsagePerformanceMetrics = {
            "CpuUsagePercentage",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage",
            "Temperature"
        };

        public const int MaxCpuUsageValidationTimeMinutes = 10;
        public const int MaxCpuUsageMemoryValidationTimeMinutes = 5;
        public const int MaxCpuUsageBatteryValidationTimeMinutes = 4;
        public const int MaxCpuUsageNetworkValidationTimeMinutes = 3;
        public const int MaxCpuUsageTemperatureValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de CPU en arrière-plan
    /// </summary>
    public static class BackgroundCpuUsagePerformance
    {
        public const int MaxBackgroundCpuUsagePercentage = 15;
        public const int MaxBackgroundCpuUsageMemoryMB = 20;
        public const int MaxBackgroundCpuUsageBatteryPercentage = 1.5;
        public const int MaxBackgroundCpuUsageNetworkMB = 1;
        public const int MaxBackgroundCpuUsageTemperatureCelsius = 40;

        public static readonly string[] BackgroundCpuUsageTypes = {
            "AppBackgroundCpuUsage",
            "AppServiceCpuUsage",
            "AppWorkerCpuUsage",
            "CustomBackgroundCpuUsage"
        };

        public static readonly string[] BackgroundCpuUsageComponents = {
            "ServiceCpuUsage",
            "WorkerCpuUsage",
            "CustomBackgroundCpuUsage"
        };

        public static readonly string[] BackgroundCpuUsageValidationTypes = {
            "AppBackgroundCpuUsageValidation",
            "AppServiceCpuUsageValidation",
            "AppWorkerCpuUsageValidation",
            "CustomBackgroundCpuUsageValidation"
        };

        public static readonly string[] BackgroundCpuUsagePerformanceMetrics = {
            "BackgroundCpuUsagePercentage",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage",
            "Temperature"
        };

        public const int MaxBackgroundCpuUsageValidationTimeMinutes = 8;
        public const int MaxBackgroundCpuUsageMemoryValidationTimeMinutes = 4;
        public const int MaxBackgroundCpuUsageBatteryValidationTimeMinutes = 3;
        public const int MaxBackgroundCpuUsageNetworkValidationTimeMinutes = 2;
        public const int MaxBackgroundCpuUsageTemperatureValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de CPU au premier plan
    /// </summary>
    public static class ForegroundCpuUsagePerformance
    {
        public const int MaxForegroundCpuUsagePercentage = 30;
        public const int MaxForegroundCpuUsageMemoryMB = 40;
        public const int MaxForegroundCpuUsageBatteryPercentage = 2.5;
        public const int MaxForegroundCpuUsageNetworkMB = 3;
        public const int MaxForegroundCpuUsageTemperatureCelsius = 50;

        public static readonly string[] ForegroundCpuUsageTypes = {
            "AppForegroundCpuUsage",
            "AppUICpuUsage",
            "AppProcessingCpuUsage",
            "CustomForegroundCpuUsage"
        };

        public static readonly string[] ForegroundCpuUsageComponents = {
            "UICpuUsage",
            "ProcessingCpuUsage",
            "CustomForegroundCpuUsage"
        };

        public static readonly string[] ForegroundCpuUsageValidationTypes = {
            "AppForegroundCpuUsageValidation",
            "AppUICpuUsageValidation",
            "AppProcessingCpuUsageValidation",
            "CustomForegroundCpuUsageValidation"
        };

        public static readonly string[] ForegroundCpuUsagePerformanceMetrics = {
            "ForegroundCpuUsagePercentage",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage",
            "Temperature"
        };

        public const int MaxForegroundCpuUsageValidationTimeMinutes = 12;
        public const int MaxForegroundCpuUsageMemoryValidationTimeMinutes = 6;
        public const int MaxForegroundCpuUsageBatteryValidationTimeMinutes = 5;
        public const int MaxForegroundCpuUsageNetworkValidationTimeMinutes = 4;
        public const int MaxForegroundCpuUsageTemperatureValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de CPU personnalisé
    /// </summary>
    public static class CustomCpuUsagePerformance
    {
        public const int MaxCustomCpuUsagePercentage = 35;
        public const int MaxCustomCpuUsageMemoryMB = 50;
        public const int MaxCustomCpuUsageBatteryPercentage = 3;
        public const int MaxCustomCpuUsageNetworkMB = 4;
        public const int MaxCustomCpuUsageTemperatureCelsius = 55;

        public static readonly string[] CustomCpuUsageTypes = {
            "AppCustomCpuUsage",
            "AppBusinessLogicCpuUsage",
            "AppAlgorithmCpuUsage",
            "CustomCpuUsage"
        };

        public static readonly string[] CustomCpuUsageComponents = {
            "BusinessLogicCpuUsage",
            "AlgorithmCpuUsage",
            "CustomCpuUsage"
        };

        public static readonly string[] CustomCpuUsageValidationTypes = {
            "AppCustomCpuUsageValidation",
            "AppBusinessLogicCpuUsageValidation",
            "AppAlgorithmCpuUsageValidation",
            "CustomCpuUsageValidation"
        };

        public static readonly string[] CustomCpuUsagePerformanceMetrics = {
            "CustomCpuUsagePercentage",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage",
            "Temperature"
        };

        public const int MaxCustomCpuUsageValidationTimeMinutes = 15;
        public const int MaxCustomCpuUsageMemoryValidationTimeMinutes = 8;
        public const int MaxCustomCpuUsageBatteryValidationTimeMinutes = 6;
        public const int MaxCustomCpuUsageNetworkValidationTimeMinutes = 5;
        public const int MaxCustomCpuUsageTemperatureValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de température de CPU
    /// </summary>
    public static class CpuTemperaturePerformance
    {
        public const int MaxCpuTemperatureCelsius = 50;
        public const int MaxCpuTemperatureRateCelsiusPerMinute = 3;
        public const int MaxCpuTemperatureMemoryMB = 15;
        public const int MaxCpuTemperatureBatteryPercentage = 1;
        public const int MaxCpuTemperatureNetworkMB = 1;

        public static readonly string[] CpuTemperatureTypes = {
            "AppCpuTemperature",
            "AppCoreTemperature",
            "AppPackageTemperature",
            "CustomCpuTemperature"
        };

        public static readonly string[] CpuTemperatureComponents = {
            "CoreTemperature",
            "PackageTemperature",
            "CustomCpuTemperature"
        };

        public static readonly string[] CpuTemperatureValidationTypes = {
            "AppCpuTemperatureValidation",
            "AppCoreTemperatureValidation",
            "AppPackageTemperatureValidation",
            "CustomCpuTemperatureValidation"
        };

        public static readonly string[] CpuTemperaturePerformanceMetrics = {
            "CpuTemperature",
            "CpuTemperatureRate",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCpuTemperatureValidationTimeMinutes = 6;
        public const int MaxCpuTemperatureRateValidationTimeMinutes = 4;
        public const int MaxCpuTemperatureMemoryValidationTimeMinutes = 3;
        public const int MaxCpuTemperatureBatteryValidationTimeMinutes = 2;
        public const int MaxCpuTemperatureNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de fréquence de CPU
    /// </summary>
    public static class CpuFrequencyPerformance
    {
        public const int MaxCpuFrequencyMHz = 2000;
        public const int MaxCpuFrequencyRateMHzPerMinute = 100;
        public const int MaxCpuFrequencyMemoryMB = 10;
        public const int MaxCpuFrequencyBatteryPercentage = 0.8;
        public const int MaxCpuFrequencyNetworkMB = 0.5;

        public static readonly string[] CpuFrequencyTypes = {
            "AppCpuFrequency",
            "AppCoreFrequency",
            "AppPackageFrequency",
            "CustomCpuFrequency"
        };

        public static readonly string[] CpuFrequencyComponents = {
            "CoreFrequency",
            "PackageFrequency",
            "CustomCpuFrequency"
        };

        public static readonly string[] CpuFrequencyValidationTypes = {
            "AppCpuFrequencyValidation",
            "AppCoreFrequencyValidation",
            "AppPackageFrequencyValidation",
            "CustomCpuFrequencyValidation"
        };

        public static readonly string[] CpuFrequencyPerformanceMetrics = {
            "CpuFrequency",
            "CpuFrequencyRate",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCpuFrequencyValidationTimeMinutes = 5;
        public const int MaxCpuFrequencyRateValidationTimeMinutes = 3;
        public const int MaxCpuFrequencyMemoryValidationTimeMinutes = 2;
        public const int MaxCpuFrequencyBatteryValidationTimeMinutes = 2;
        public const int MaxCpuFrequencyNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de charge de CPU
    /// </summary>
    public static class CpuLoadPerformance
    {
        public const int MaxCpuLoadPercentage = 80;
        public const int MaxCpuLoadRatePercentagePerMinute = 10;
        public const int MaxCpuLoadMemoryMB = 25;
        public const int MaxCpuLoadBatteryPercentage = 1.5;
        public const int MaxCpuLoadNetworkMB = 1.5;

        public static readonly string[] CpuLoadTypes = {
            "AppCpuLoad",
            "AppSystemCpuLoad",
            "AppUserCpuLoad",
            "CustomCpuLoad"
        };

        public static readonly string[] CpuLoadComponents = {
            "SystemCpuLoad",
            "UserCpuLoad",
            "CustomCpuLoad"
        };

        public static readonly string[] CpuLoadValidationTypes = {
            "AppCpuLoadValidation",
            "AppSystemCpuLoadValidation",
            "AppUserCpuLoadValidation",
            "CustomCpuLoadValidation"
        };

        public static readonly string[] CpuLoadPerformanceMetrics = {
            "CpuLoadPercentage",
            "CpuLoadRate",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCpuLoadValidationTimeMinutes = 8;
        public const int MaxCpuLoadRateValidationTimeMinutes = 5;
        public const int MaxCpuLoadMemoryValidationTimeMinutes = 4;
        public const int MaxCpuLoadBatteryValidationTimeMinutes = 3;
        public const int MaxCpuLoadNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de threads de CPU
    /// </summary>
    public static class CpuThreadsPerformance
    {
        public const int MaxCpuThreadsCount = 8;
        public const int MaxCpuThreadsRateCountPerMinute = 2;
        public const int MaxCpuThreadsMemoryMB = 20;
        public const int MaxCpuThreadsBatteryPercentage = 1.2;
        public const int MaxCpuThreadsNetworkMB = 1;

        public static readonly string[] CpuThreadsTypes = {
            "AppCpuThreads",
            "AppMainThreads",
            "AppWorkerThreads",
            "CustomCpuThreads"
        };

        public static readonly string[] CpuThreadsComponents = {
            "MainThreads",
            "WorkerThreads",
            "CustomCpuThreads"
        };

        public static readonly string[] CpuThreadsValidationTypes = {
            "AppCpuThreadsValidation",
            "AppMainThreadsValidation",
            "AppWorkerThreadsValidation",
            "CustomCpuThreadsValidation"
        };

        public static readonly string[] CpuThreadsPerformanceMetrics = {
            "CpuThreadsCount",
            "CpuThreadsRate",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCpuThreadsValidationTimeMinutes = 7;
        public const int MaxCpuThreadsRateValidationTimeMinutes = 4;
        public const int MaxCpuThreadsMemoryValidationTimeMinutes = 3;
        public const int MaxCpuThreadsBatteryValidationTimeMinutes = 3;
        public const int MaxCpuThreadsNetworkValidationTimeMinutes = 2;
    }
}
