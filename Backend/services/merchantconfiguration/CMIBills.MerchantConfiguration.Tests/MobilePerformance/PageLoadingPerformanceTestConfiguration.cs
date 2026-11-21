using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de chargement de page pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de chargement de page mobile
/// </summary>
public static class PageLoadingPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de chargement de page initial
    /// </summary>
    public static class InitialPageLoadPerformance
    {
        public const int MaxInitialPageLoadTimeSeconds = 3;
        public const int MaxInitialPageLoadMemoryMB = 30;
        public const int MaxInitialPageLoadCpuPercentage = 20;
        public const int MaxInitialPageLoadBatteryPercentage = 1;
        public const int MaxInitialPageLoadNetworkMB = 2;

        public static readonly string[] InitialPageLoadTypes = {
            "AppFirstPageLoad",
            "AppAfterInstallation",
            "AppAfterUpdate",
            "CustomInitialPageLoad"
        };

        public static readonly string[] InitialPageLoadComponents = {
            "HTMLParsing",
            "CSSLoading",
            "JavaScriptLoading",
            "ImageLoading",
            "Custom"
        };

        public static readonly string[] InitialPageLoadValidationTypes = {
            "AppFirstPageLoadValidation",
            "AppAfterInstallationValidation",
            "AppAfterUpdateValidation",
            "CustomInitialPageLoadValidation"
        };

        public static readonly string[] InitialPageLoadPerformanceMetrics = {
            "InitialPageLoadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxInitialPageLoadValidationTimeMinutes = 10;
        public const int MaxInitialPageLoadMemoryValidationTimeMinutes = 6;
        public const int MaxInitialPageLoadCpuValidationTimeMinutes = 8;
        public const int MaxInitialPageLoadBatteryValidationTimeMinutes = 4;
        public const int MaxInitialPageLoadNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de chargement de page subséquent
    /// </summary>
    public static class SubsequentPageLoadPerformance
    {
        public const int MaxSubsequentPageLoadTimeSeconds = 2;
        public const int MaxSubsequentPageLoadMemoryMB = 20;
        public const int MaxSubsequentPageLoadCpuPercentage = 15;
        public const int MaxSubsequentPageLoadBatteryPercentage = 0.5;
        public const int MaxSubsequentPageLoadNetworkMB = 1;

        public static readonly string[] SubsequentPageLoadTypes = {
            "AppPageNavigation",
            "AppPageRefresh",
            "AppPageBackNavigation",
            "CustomSubsequentPageLoad"
        };

        public static readonly string[] SubsequentPageLoadComponents = {
            "PageNavigation",
            "PageRefresh",
            "PageBackNavigation",
            "Custom"
        };

        public static readonly string[] SubsequentPageLoadValidationTypes = {
            "AppPageNavigationValidation",
            "AppPageRefreshValidation",
            "AppPageBackNavigationValidation",
            "CustomSubsequentPageLoadValidation"
        };

        public static readonly string[] SubsequentPageLoadPerformanceMetrics = {
            "SubsequentPageLoadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxSubsequentPageLoadValidationTimeMinutes = 8;
        public const int MaxSubsequentPageLoadMemoryValidationTimeMinutes = 4;
        public const int MaxSubsequentPageLoadCpuValidationTimeMinutes = 6;
        public const int MaxSubsequentPageLoadBatteryValidationTimeMinutes = 3;
        public const int MaxSubsequentPageLoadNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de chargement de page en cache
    /// </summary>
    public static class CachedPageLoadPerformance
    {
        public const int MaxCachedPageLoadTimeSeconds = 1;
        public const int MaxCachedPageLoadMemoryMB = 15;
        public const int MaxCachedPageLoadCpuPercentage = 10;
        public const int MaxCachedPageLoadBatteryPercentage = 0.3;
        public const int MaxCachedPageLoadNetworkMB = 0.5;

        public static readonly string[] CachedPageLoadTypes = {
            "AppCachedPageLoad",
            "AppOfflinePageLoad",
            "AppCachedResourceLoad",
            "CustomCachedPageLoad"
        };

        public static readonly string[] CachedPageLoadComponents = {
            "CachedPageData",
            "CachedPageResources",
            "CachedPageCustom"
        };

        public static readonly string[] CachedPageLoadValidationTypes = {
            "AppCachedPageLoadValidation",
            "AppOfflinePageLoadValidation",
            "AppCachedResourceLoadValidation",
            "CustomCachedPageLoadValidation"
        };

        public static readonly string[] CachedPageLoadPerformanceMetrics = {
            "CachedPageLoadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCachedPageLoadValidationTimeMinutes = 6;
        public const int MaxCachedPageLoadMemoryValidationTimeMinutes = 3;
        public const int MaxCachedPageLoadCpuValidationTimeMinutes = 4;
        public const int MaxCachedPageLoadBatteryValidationTimeMinutes = 2;
        public const int MaxCachedPageLoadNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de chargement de page personnalisé
    /// </summary>
    public static class CustomPageLoadPerformance
    {
        public const int MaxCustomPageLoadTimeSeconds = 2.5;
        public const int MaxCustomPageLoadMemoryMB = 25;
        public const int MaxCustomPageLoadCpuPercentage = 18;
        public const int MaxCustomPageLoadBatteryPercentage = 0.8;
        public const int MaxCustomPageLoadNetworkMB = 1.5;

        public static readonly string[] CustomPageLoadTypes = {
            "AppCustomPageLoad",
            "AppDynamicPageLoad",
            "AppLazyPageLoad",
            "CustomPageLoad"
        };

        public static readonly string[] CustomPageLoadComponents = {
            "CustomPageData",
            "DynamicPageData",
            "LazyPageData",
            "Custom"
        };

        public static readonly string[] CustomPageLoadValidationTypes = {
            "AppCustomPageLoadValidation",
            "AppDynamicPageLoadValidation",
            "AppLazyPageLoadValidation",
            "CustomPageLoadValidation"
        };

        public static readonly string[] CustomPageLoadPerformanceMetrics = {
            "CustomPageLoadTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomPageLoadValidationTimeMinutes = 9;
        public const int MaxCustomPageLoadMemoryValidationTimeMinutes = 5;
        public const int MaxCustomPageLoadCpuValidationTimeMinutes = 7;
        public const int MaxCustomPageLoadBatteryValidationTimeMinutes = 3;
        public const int MaxCustomPageLoadNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de premier contenu peint
    /// </summary>
    public static class FirstContentfulPaintPerformance
    {
        public const int MaxFirstContentfulPaintTimeSeconds = 2;
        public const int MaxFirstContentfulPaintMemoryMB = 20;
        public const int MaxFirstContentfulPaintCpuPercentage = 15;
        public const int MaxFirstContentfulPaintBatteryPercentage = 0.5;
        public const int MaxFirstContentfulPaintNetworkMB = 1;

        public static readonly string[] FirstContentfulPaintTypes = {
            "AppFirstContentfulPaint",
            "AppTextContentfulPaint",
            "AppImageContentfulPaint",
            "CustomFirstContentfulPaint"
        };

        public static readonly string[] FirstContentfulPaintComponents = {
            "TextContent",
            "ImageContent",
            "CustomContent"
        };

        public static readonly string[] FirstContentfulPaintValidationTypes = {
            "AppFirstContentfulPaintValidation",
            "AppTextContentfulPaintValidation",
            "AppImageContentfulPaintValidation",
            "CustomFirstContentfulPaintValidation"
        };

        public static readonly string[] FirstContentfulPaintPerformanceMetrics = {
            "FirstContentfulPaintTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFirstContentfulPaintValidationTimeMinutes = 8;
        public const int MaxFirstContentfulPaintMemoryValidationTimeMinutes = 4;
        public const int MaxFirstContentfulPaintCpuValidationTimeMinutes = 6;
        public const int MaxFirstContentfulPaintBatteryValidationTimeMinutes = 3;
        public const int MaxFirstContentfulPaintNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de plus grand contenu peint
    /// </summary>
    public static class LargestContentfulPaintPerformance
    {
        public const int MaxLargestContentfulPaintTimeSeconds = 2.5;
        public const int MaxLargestContentfulPaintMemoryMB = 25;
        public const int MaxLargestContentfulPaintCpuPercentage = 18;
        public const int MaxLargestContentfulPaintBatteryPercentage = 0.8;
        public const int MaxLargestContentfulPaintNetworkMB = 1.5;

        public static readonly string[] LargestContentfulPaintTypes = {
            "AppLargestContentfulPaint",
            "AppLargestTextPaint",
            "AppLargestImagePaint",
            "CustomLargestContentfulPaint"
        };

        public static readonly string[] LargestContentfulPaintComponents = {
            "LargestTextContent",
            "LargestImageContent",
            "LargestCustomContent"
        };

        public static readonly string[] LargestContentfulPaintValidationTypes = {
            "AppLargestContentfulPaintValidation",
            "AppLargestTextPaintValidation",
            "AppLargestImagePaintValidation",
            "CustomLargestContentfulPaintValidation"
        };

        public static readonly string[] LargestContentfulPaintPerformanceMetrics = {
            "LargestContentfulPaintTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxLargestContentfulPaintValidationTimeMinutes = 10;
        public const int MaxLargestContentfulPaintMemoryValidationTimeMinutes = 5;
        public const int MaxLargestContentfulPaintCpuValidationTimeMinutes = 7;
        public const int MaxLargestContentfulPaintBatteryValidationTimeMinutes = 4;
        public const int MaxLargestContentfulPaintNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de premier délai d'entrée
    /// </summary>
    public static class FirstInputDelayPerformance
    {
        public const int MaxFirstInputDelayTimeSeconds = 0.1;
        public const int MaxFirstInputDelayMemoryMB = 10;
        public const int MaxFirstInputDelayCpuPercentage = 5;
        public const int MaxFirstInputDelayBatteryPercentage = 0.2;
        public const int MaxFirstInputDelayNetworkMB = 0.2;

        public static readonly string[] FirstInputDelayTypes = {
            "AppFirstInputDelay",
            "AppTouchInputDelay",
            "AppKeyboardInputDelay",
            "CustomFirstInputDelay"
        };

        public static readonly string[] FirstInputDelayComponents = {
            "TouchInput",
            "KeyboardInput",
            "CustomInput"
        };

        public static readonly string[] FirstInputDelayValidationTypes = {
            "AppFirstInputDelayValidation",
            "AppTouchInputDelayValidation",
            "AppKeyboardInputDelayValidation",
            "CustomFirstInputDelayValidation"
        };

        public static readonly string[] FirstInputDelayPerformanceMetrics = {
            "FirstInputDelayTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFirstInputDelayValidationTimeMinutes = 6;
        public const int MaxFirstInputDelayMemoryValidationTimeMinutes = 3;
        public const int MaxFirstInputDelayCpuValidationTimeMinutes = 4;
        public const int MaxFirstInputDelayBatteryValidationTimeMinutes = 2;
        public const int MaxFirstInputDelayNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de décalage cumulatif de mise en page
    /// </summary>
    public static class CumulativeLayoutShiftPerformance
    {
        public const int MaxCumulativeLayoutShift = 0.1;
        public const int MaxCumulativeLayoutShiftMemoryMB = 15;
        public const int MaxCumulativeLayoutShiftCpuPercentage = 12;
        public const int MaxCumulativeLayoutShiftBatteryPercentage = 0.3;
        public const int MaxCumulativeLayoutShiftNetworkMB = 0.5;

        public static readonly string[] CumulativeLayoutShiftTypes = {
            "AppCumulativeLayoutShift",
            "AppImageLayoutShift",
            "AppFontLayoutShift",
            "CustomCumulativeLayoutShift"
        };

        public static readonly string[] CumulativeLayoutShiftComponents = {
            "ImageLayoutShift",
            "FontLayoutShift",
            "CustomLayoutShift"
        };

        public static readonly string[] CumulativeLayoutShiftValidationTypes = {
            "AppCumulativeLayoutShiftValidation",
            "AppImageLayoutShiftValidation",
            "AppFontLayoutShiftValidation",
            "CustomCumulativeLayoutShiftValidation"
        };

        public static readonly string[] CumulativeLayoutShiftPerformanceMetrics = {
            "CumulativeLayoutShift",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCumulativeLayoutShiftValidationTimeMinutes = 7;
        public const int MaxCumulativeLayoutShiftMemoryValidationTimeMinutes = 4;
        public const int MaxCumulativeLayoutShiftCpuValidationTimeMinutes = 5;
        public const int MaxCumulativeLayoutShiftBatteryValidationTimeMinutes = 2;
        public const int MaxCumulativeLayoutShiftNetworkValidationTimeMinutes = 3;
    }
}
