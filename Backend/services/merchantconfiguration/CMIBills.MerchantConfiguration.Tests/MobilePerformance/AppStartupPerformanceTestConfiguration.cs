using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de démarrage d'application pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de démarrage d'application mobile
/// </summary>
public static class AppStartupPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de démarrage à froid
    /// </summary>
    public static class ColdStartPerformance
    {
        public const int MaxColdStartTimeSeconds = 8;
        public const int MaxColdStartMemoryMB = 50;
        public const int MaxColdStartCpuPercentage = 30;
        public const int MaxColdStartBatteryPercentage = 2;
        public const int MaxColdStartNetworkMB = 2;

        public static readonly string[] ColdStartTypes = {
            "AppInstallation",
            "AppFirstLaunch",
            "AppAfterReboot",
            "CustomColdStart"
        };

        public static readonly string[] ColdStartComponents = {
            "AppInitialization",
            "ResourceLoading",
            "DataLoading",
            "UI Rendering",
            "Custom"
        };

        public static readonly string[] ColdStartValidationTypes = {
            "AppInstallationValidation",
            "AppFirstLaunchValidation",
            "AppAfterRebootValidation",
            "CustomColdStartValidation"
        };

        public static readonly string[] ColdStartPerformanceMetrics = {
            "ColdStartTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxColdStartValidationTimeMinutes = 10;
        public const int MaxColdStartMemoryValidationTimeMinutes = 6;
        public const int MaxColdStartCpuValidationTimeMinutes = 8;
        public const int MaxColdStartBatteryValidationTimeMinutes = 4;
        public const int MaxColdStartNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de démarrage à chaud
    /// </summary>
    public static class WarmStartPerformance
    {
        public const int MaxWarmStartTimeSeconds = 3;
        public const int MaxWarmStartMemoryMB = 30;
        public const int MaxWarmStartCpuPercentage = 20;
        public const int MaxWarmStartBatteryPercentage = 1;
        public const int MaxWarmStartNetworkMB = 1;

        public static readonly string[] WarmStartTypes = {
            "AppResume",
            "AppAfterBackground",
            "AppAfterSuspension",
            "CustomWarmStart"
        };

        public static readonly string[] WarmStartComponents = {
            "AppResume",
            "ResourceRestore",
            "DataRestore",
            "UI Restore",
            "Custom"
        };

        public static readonly string[] WarmStartValidationTypes = {
            "AppResumeValidation",
            "AppAfterBackgroundValidation",
            "AppAfterSuspensionValidation",
            "CustomWarmStartValidation"
        };

        public static readonly string[] WarmStartPerformanceMetrics = {
            "WarmStartTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxWarmStartValidationTimeMinutes = 8;
        public const int MaxWarmStartMemoryValidationTimeMinutes = 4;
        public const int MaxWarmStartCpuValidationTimeMinutes = 5;
        public const int MaxWarmStartBatteryValidationTimeMinutes = 3;
        public const int MaxWarmStartNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de démarrage à chaud
    /// </summary>
    public static class HotStartPerformance
    {
        public const int MaxHotStartTimeSeconds = 1;
        public const int MaxHotStartMemoryMB = 20;
        public const int MaxHotStartCpuPercentage = 10;
        public const int MaxHotStartBatteryPercentage = 0.5;
        public const int MaxHotStartNetworkMB = 0.5;

        public static readonly string[] HotStartTypes = {
            "AppForeground",
            "AppAfterMinimization",
            "AppAfterQuickSwitch",
            "CustomHotStart"
        };

        public static readonly string[] HotStartComponents = {
            "AppForeground",
            "ResourceRestore",
            "DataRestore",
            "UI Restore",
            "Custom"
        };

        public static readonly string[] HotStartValidationTypes = {
            "AppForegroundValidation",
            "AppAfterMinimizationValidation",
            "AppAfterQuickSwitchValidation",
            "CustomHotStartValidation"
        };

        public static readonly string[] HotStartPerformanceMetrics = {
            "HotStartTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxHotStartValidationTimeMinutes = 6;
        public const int MaxHotStartMemoryValidationTimeMinutes = 3;
        public const int MaxHotStartCpuValidationTimeMinutes = 4;
        public const int MaxHotStartBatteryValidationTimeMinutes = 2;
        public const int MaxHotStartNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de démarrage personnalisé
    /// </summary>
    public static class CustomStartPerformance
    {
        public const int MaxCustomStartTimeSeconds = 5;
        public const int MaxCustomStartMemoryMB = 40;
        public const int MaxCustomStartCpuPercentage = 25;
        public const int MaxCustomStartBatteryPercentage = 1.5;
        public const int MaxCustomStartNetworkMB = 1.5;

        public static readonly string[] CustomStartTypes = {
            "AppWithCustomConfig",
            "AppWithCustomData",
            "AppWithCustomUI",
            "CustomStart"
        };

        public static readonly string[] CustomStartComponents = {
            "CustomInitialization",
            "CustomResourceLoading",
            "CustomDataLoading",
            "CustomUI Rendering",
            "Custom"
        };

        public static readonly string[] CustomStartValidationTypes = {
            "AppWithCustomConfigValidation",
            "AppWithCustomDataValidation",
            "AppWithCustomUIValidation",
            "CustomStartValidation"
        };

        public static readonly string[] CustomStartPerformanceMetrics = {
            "CustomStartTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomStartValidationTimeMinutes = 9;
        public const int MaxCustomStartMemoryValidationTimeMinutes = 5;
        public const int MaxCustomStartCpuValidationTimeMinutes = 6;
        public const int MaxCustomStartBatteryValidationTimeMinutes = 3;
        public const int MaxCustomStartNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'initialisation d'application
    /// </summary>
    public static class AppInitializationPerformance
    {
        public const int MaxAppInitializationTimeSeconds = 3;
        public const int MaxAppInitializationMemoryMB = 25;
        public const int MaxAppInitializationCpuPercentage = 15;
        public const int MaxAppInitializationBatteryPercentage = 1;
        public const int MaxAppInitializationNetworkMB = 1;

        public static readonly string[] AppInitializationTypes = {
            "AppConfigInitialization",
            "AppDataInitialization",
            "AppUIInitialization",
            "CustomAppInitialization"
        };

        public static readonly string[] AppInitializationComponents = {
            "ConfigLoading",
            "DataLoading",
            "UI Loading",
            "Custom"
        };

        public static readonly string[] AppInitializationValidationTypes = {
            "AppConfigInitializationValidation",
            "AppDataInitializationValidation",
            "AppUIInitializationValidation",
            "CustomAppInitializationValidation"
        };

        public static readonly string[] AppInitializationPerformanceMetrics = {
            "InitializationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAppInitializationValidationTimeMinutes = 7;
        public const int MaxAppInitializationMemoryValidationTimeMinutes = 4;
        public const int MaxAppInitializationCpuValidationTimeMinutes = 5;
        public const int MaxAppInitializationBatteryValidationTimeMinutes = 2;
        public const int MaxAppInitializationNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de chargement de ressources
    /// </summary>
    public static class ResourceLoadingPerformance
    {
        public const int MaxResourceLoadingTimeSeconds = 2;
        public const int MaxResourceLoadingMemoryMB = 20;
        public const int MaxResourceLoadingCpuPercentage = 10;
        public const int MaxResourceLoadingBatteryPercentage = 0.5;
        public const int MaxResourceLoadingNetworkMB = 2;

        public static readonly string[] ResourceLoadingTypes = {
            "ImageLoading",
            "FontLoading",
            "AudioLoading",
            "CustomResourceLoading"
        };

        public static readonly string[] ResourceLoadingComponents = {
            "ImageResources",
            "FontResources",
            "AudioResources",
            "Custom"
        };

        public static readonly string[] ResourceLoadingValidationTypes = {
            "ImageLoadingValidation",
            "FontLoadingValidation",
            "AudioLoadingValidation",
            "CustomResourceLoadingValidation"
        };

        public static readonly string[] ResourceLoadingPerformanceMetrics = {
            "ResourceLoadingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxResourceLoadingValidationTimeMinutes = 6;
        public const int MaxResourceLoadingMemoryValidationTimeMinutes = 3;
        public const int MaxResourceLoadingCpuValidationTimeMinutes = 4;
        public const int MaxResourceLoadingBatteryValidationTimeMinutes = 2;
        public const int MaxResourceLoadingNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de chargement de données
    /// </summary>
    public static class DataLoadingPerformance
    {
        public const int MaxDataLoadingTimeSeconds = 4;
        public const int MaxDataLoadingMemoryMB = 30;
        public const int MaxDataLoadingCpuPercentage = 20;
        public const int MaxDataLoadingBatteryPercentage = 1;
        public const int MaxDataLoadingNetworkMB = 3;

        public static readonly string[] DataLoadingTypes = {
            "InitialDataLoading",
            "CachedDataLoading",
            "RemoteDataLoading",
            "CustomDataLoading"
        };

        public static readonly string[] DataLoadingComponents = {
            "LocalData",
            "CachedData",
            "RemoteData",
            "Custom"
        };

        public static readonly string[] DataLoadingValidationTypes = {
            "InitialDataLoadingValidation",
            "CachedDataLoadingValidation",
            "RemoteDataLoadingValidation",
            "CustomDataLoadingValidation"
        };

        public static readonly string[] DataLoadingPerformanceMetrics = {
            "DataLoadingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataLoadingValidationTimeMinutes = 8;
        public const int MaxDataLoadingMemoryValidationTimeMinutes = 5;
        public const int MaxDataLoadingCpuValidationTimeMinutes = 6;
        public const int MaxDataLoadingBatteryValidationTimeMinutes = 3;
        public const int MaxDataLoadingNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de rendu d'interface utilisateur
    /// </summary>
    public static class UIRenderingPerformance
    {
        public const int MaxUIRenderingTimeSeconds = 1;
        public const int MaxUIRenderingMemoryMB = 15;
        public const int MaxUIRenderingCpuPercentage = 25;
        public const int MaxUIRenderingBatteryPercentage = 0.5;
        public const int MaxUIRenderingFrameRate = 60;

        public static readonly string[] UIRenderingTypes = {
            "InitialUIRendering",
            "SubsequentUIRendering",
            "AnimatedUIRendering",
            "CustomUIRendering"
        };

        public static readonly string[] UIRenderingComponents = {
            "UI Components",
            "UI Animations",
            "UI Transitions",
            "Custom"
        };

        public static readonly string[] UIRenderingValidationTypes = {
            "InitialUIRenderingValidation",
            "SubsequentUIRenderingValidation",
            "AnimatedUIRenderingValidation",
            "CustomUIRenderingValidation"
        };

        public static readonly string[] UIRenderingPerformanceMetrics = {
            "UIRenderingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxUIRenderingValidationTimeMinutes = 5;
        public const int MaxUIRenderingMemoryValidationTimeMinutes = 3;
        public const int MaxUIRenderingCpuValidationTimeMinutes = 4;
        public const int MaxUIRenderingBatteryValidationTimeMinutes = 2;
        public const int MaxUIRenderingFrameRateValidationTimeMinutes = 3;
    }
}
