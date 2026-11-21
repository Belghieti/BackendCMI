using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de transitions pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de transitions mobile
/// </summary>
public static class TransitionPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de transitions de page
    /// </summary>
    public static class PageTransitionPerformance
    {
        public const int MaxPageTransitionTimeSeconds = 0.8;
        public const int MaxPageTransitionMemoryMB = 12;
        public const int MaxPageTransitionCpuPercentage = 18;
        public const int MaxPageTransitionBatteryPercentage = 0.4;
        public const int MaxPageTransitionFrameRate = 60;

        public static readonly string[] PageTransitionTypes = {
            "AppPageTransition",
            "AppSlideTransition",
            "AppFadeTransition",
            "CustomPageTransition"
        };

        public static readonly string[] PageTransitionComponents = {
            "SlideTransition",
            "FadeTransition",
            "CustomTransition"
        };

        public static readonly string[] PageTransitionValidationTypes = {
            "AppPageTransitionValidation",
            "AppSlideTransitionValidation",
            "AppFadeTransitionValidation",
            "CustomPageTransitionValidation"
        };

        public static readonly string[] PageTransitionPerformanceMetrics = {
            "PageTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxPageTransitionValidationTimeMinutes = 6;
        public const int MaxPageTransitionMemoryValidationTimeMinutes = 3;
        public const int MaxPageTransitionCpuValidationTimeMinutes = 4;
        public const int MaxPageTransitionBatteryValidationTimeMinutes = 2;
        public const int MaxPageTransitionFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions modales
    /// </summary>
    public static class ModalTransitionPerformance
    {
        public const int MaxModalTransitionTimeSeconds = 0.6;
        public const int MaxModalTransitionMemoryMB = 10;
        public const int MaxModalTransitionCpuPercentage = 15;
        public const int MaxModalTransitionBatteryPercentage = 0.3;
        public const int MaxModalTransitionFrameRate = 60;

        public static readonly string[] ModalTransitionTypes = {
            "AppModalTransition",
            "AppPopupTransition",
            "AppOverlayTransition",
            "CustomModalTransition"
        };

        public static readonly string[] ModalTransitionComponents = {
            "PopupTransition",
            "OverlayTransition",
            "CustomModalTransition"
        };

        public static readonly string[] ModalTransitionValidationTypes = {
            "AppModalTransitionValidation",
            "AppPopupTransitionValidation",
            "AppOverlayTransitionValidation",
            "CustomModalTransitionValidation"
        };

        public static readonly string[] ModalTransitionPerformanceMetrics = {
            "ModalTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxModalTransitionValidationTimeMinutes = 5;
        public const int MaxModalTransitionMemoryValidationTimeMinutes = 2;
        public const int MaxModalTransitionCpuValidationTimeMinutes = 3;
        public const int MaxModalTransitionBatteryValidationTimeMinutes = 2;
        public const int MaxModalTransitionFrameRateValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions d'onglets
    /// </summary>
    public static class TabTransitionPerformance
    {
        public const int MaxTabTransitionTimeSeconds = 0.4;
        public const int MaxTabTransitionMemoryMB = 8;
        public const int MaxTabTransitionCpuPercentage = 12;
        public const int MaxTabTransitionBatteryPercentage = 0.2;
        public const int MaxTabTransitionFrameRate = 60;

        public static readonly string[] TabTransitionTypes = {
            "AppTabTransition",
            "AppTabSwitchTransition",
            "AppTabSlideTransition",
            "CustomTabTransition"
        };

        public static readonly string[] TabTransitionComponents = {
            "TabSwitchTransition",
            "TabSlideTransition",
            "CustomTabTransition"
        };

        public static readonly string[] TabTransitionValidationTypes = {
            "AppTabTransitionValidation",
            "AppTabSwitchTransitionValidation",
            "AppTabSlideTransitionValidation",
            "CustomTabTransitionValidation"
        };

        public static readonly string[] TabTransitionPerformanceMetrics = {
            "TabTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxTabTransitionValidationTimeMinutes = 4;
        public const int MaxTabTransitionMemoryValidationTimeMinutes = 2;
        public const int MaxTabTransitionCpuValidationTimeMinutes = 2;
        public const int MaxTabTransitionBatteryValidationTimeMinutes = 1;
        public const int MaxTabTransitionFrameRateValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions personnalisées
    /// </summary>
    public static class CustomTransitionPerformance
    {
        public const int MaxCustomTransitionTimeSeconds = 1;
        public const int MaxCustomTransitionMemoryMB = 15;
        public const int MaxCustomTransitionCpuPercentage = 20;
        public const int MaxCustomTransitionBatteryPercentage = 0.5;
        public const int MaxCustomTransitionFrameRate = 60;

        public static readonly string[] CustomTransitionTypes = {
            "AppCustomTransition",
            "AppComplexTransition",
            "AppMultiLayerTransition",
            "CustomTransition"
        };

        public static readonly string[] CustomTransitionComponents = {
            "CustomTransition",
            "ComplexTransition",
            "MultiLayerTransition",
            "Custom"
        };

        public static readonly string[] CustomTransitionValidationTypes = {
            "AppCustomTransitionValidation",
            "AppComplexTransitionValidation",
            "AppMultiLayerTransitionValidation",
            "CustomTransitionValidation"
        };

        public static readonly string[] CustomTransitionPerformanceMetrics = {
            "CustomTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxCustomTransitionValidationTimeMinutes = 7;
        public const int MaxCustomTransitionMemoryValidationTimeMinutes = 3;
        public const int MaxCustomTransitionCpuValidationTimeMinutes = 5;
        public const int MaxCustomTransitionBatteryValidationTimeMinutes = 3;
        public const int MaxCustomTransitionFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions de glissement
    /// </summary>
    public static class SlideTransitionPerformance
    {
        public const int MaxSlideTransitionTimeSeconds = 0.7;
        public const int MaxSlideTransitionMemoryMB = 11;
        public const int MaxSlideTransitionCpuPercentage = 16;
        public const int MaxSlideTransitionBatteryPercentage = 0.35;
        public const int MaxSlideTransitionFrameRate = 60;

        public static readonly string[] SlideTransitionTypes = {
            "AppSlideTransition",
            "AppHorizontalSlideTransition",
            "AppVerticalSlideTransition",
            "CustomSlideTransition"
        };

        public static readonly string[] SlideTransitionComponents = {
            "HorizontalSlideTransition",
            "VerticalSlideTransition",
            "CustomSlideTransition"
        };

        public static readonly string[] SlideTransitionValidationTypes = {
            "AppSlideTransitionValidation",
            "AppHorizontalSlideTransitionValidation",
            "AppVerticalSlideTransitionValidation",
            "CustomSlideTransitionValidation"
        };

        public static readonly string[] SlideTransitionPerformanceMetrics = {
            "SlideTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxSlideTransitionValidationTimeMinutes = 5;
        public const int MaxSlideTransitionMemoryValidationTimeMinutes = 3;
        public const int MaxSlideTransitionCpuValidationTimeMinutes = 3;
        public const int MaxSlideTransitionBatteryValidationTimeMinutes = 2;
        public const int MaxSlideTransitionFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions de fondu
    /// </summary>
    public static class FadeTransitionPerformance
    {
        public const int MaxFadeTransitionTimeSeconds = 0.5;
        public const int MaxFadeTransitionMemoryMB = 9;
        public const int MaxFadeTransitionCpuPercentage = 14;
        public const int MaxFadeTransitionBatteryPercentage = 0.25;
        public const int MaxFadeTransitionFrameRate = 60;

        public static readonly string[] FadeTransitionTypes = {
            "AppFadeTransition",
            "AppFadeInTransition",
            "AppFadeOutTransition",
            "CustomFadeTransition"
        };

        public static readonly string[] FadeTransitionComponents = {
            "FadeInTransition",
            "FadeOutTransition",
            "CustomFadeTransition"
        };

        public static readonly string[] FadeTransitionValidationTypes = {
            "AppFadeTransitionValidation",
            "AppFadeInTransitionValidation",
            "AppFadeOutTransitionValidation",
            "CustomFadeTransitionValidation"
        };

        public static readonly string[] FadeTransitionPerformanceMetrics = {
            "FadeTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxFadeTransitionValidationTimeMinutes = 4;
        public const int MaxFadeTransitionMemoryValidationTimeMinutes = 2;
        public const int MaxFadeTransitionCpuValidationTimeMinutes = 3;
        public const int MaxFadeTransitionBatteryValidationTimeMinutes = 2;
        public const int MaxFadeTransitionFrameRateValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions de rotation
    /// </summary>
    public static class RotationTransitionPerformance
    {
        public const int MaxRotationTransitionTimeSeconds = 0.9;
        public const int MaxRotationTransitionMemoryMB = 13;
        public const int MaxRotationTransitionCpuPercentage = 19;
        public const int MaxRotationTransitionBatteryPercentage = 0.45;
        public const int MaxRotationTransitionFrameRate = 60;

        public static readonly string[] RotationTransitionTypes = {
            "AppRotationTransition",
            "App90DegreeRotationTransition",
            "App180DegreeRotationTransition",
            "CustomRotationTransition"
        };

        public static readonly string[] RotationTransitionComponents = {
            "90DegreeRotationTransition",
            "180DegreeRotationTransition",
            "CustomRotationTransition"
        };

        public static readonly string[] RotationTransitionValidationTypes = {
            "AppRotationTransitionValidation",
            "App90DegreeRotationTransitionValidation",
            "App180DegreeRotationTransitionValidation",
            "CustomRotationTransitionValidation"
        };

        public static readonly string[] RotationTransitionPerformanceMetrics = {
            "RotationTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxRotationTransitionValidationTimeMinutes = 6;
        public const int MaxRotationTransitionMemoryValidationTimeMinutes = 3;
        public const int MaxRotationTransitionCpuValidationTimeMinutes = 4;
        public const int MaxRotationTransitionBatteryValidationTimeMinutes = 3;
        public const int MaxRotationTransitionFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transitions de zoom
    /// </summary>
    public static class ZoomTransitionPerformance
    {
        public const int MaxZoomTransitionTimeSeconds = 0.6;
        public const int MaxZoomTransitionMemoryMB = 10;
        public const int MaxZoomTransitionCpuPercentage = 15;
        public const int MaxZoomTransitionBatteryPercentage = 0.3;
        public const int MaxZoomTransitionFrameRate = 60;

        public static readonly string[] ZoomTransitionTypes = {
            "AppZoomTransition",
            "AppZoomInTransition",
            "AppZoomOutTransition",
            "CustomZoomTransition"
        };

        public static readonly string[] ZoomTransitionComponents = {
            "ZoomInTransition",
            "ZoomOutTransition",
            "CustomZoomTransition"
        };

        public static readonly string[] ZoomTransitionValidationTypes = {
            "AppZoomTransitionValidation",
            "AppZoomInTransitionValidation",
            "AppZoomOutTransitionValidation",
            "CustomZoomTransitionValidation"
        };

        public static readonly string[] ZoomTransitionPerformanceMetrics = {
            "ZoomTransitionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxZoomTransitionValidationTimeMinutes = 5;
        public const int MaxZoomTransitionMemoryValidationTimeMinutes = 2;
        public const int MaxZoomTransitionCpuValidationTimeMinutes = 3;
        public const int MaxZoomTransitionBatteryValidationTimeMinutes = 2;
        public const int MaxZoomTransitionFrameRateValidationTimeMinutes = 2;
    }
}
