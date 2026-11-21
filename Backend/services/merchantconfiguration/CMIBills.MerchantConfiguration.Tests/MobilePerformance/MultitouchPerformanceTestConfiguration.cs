using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de multitouch pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de multitouch mobile
/// </summary>
public static class MultitouchPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de gestes multitouch
    /// </summary>
    public static class MultitouchGesturesPerformance
    {
        public const int MaxMultitouchGesturesTimeSeconds = 1;
        public const int MaxMultitouchGesturesMemoryMB = 8;
        public const int MaxMultitouchGesturesCpuPercentage = 6;
        public const int MaxMultitouchGesturesBatteryPercentage = 0.3;
        public const int MaxMultitouchGesturesNetworkMB = 0.1;

        public static readonly string[] MultitouchGesturesTypes = {
            "AppMultitouchGestures",
            "AppPinchGestures",
            "AppRotateGestures",
            "CustomMultitouchGestures"
        };

        public static readonly string[] MultitouchGesturesComponents = {
            "PinchGestures",
            "RotateGestures",
            "CustomMultitouchGestures"
        };

        public static readonly string[] MultitouchGesturesValidationTypes = {
            "AppMultitouchGesturesValidation",
            "AppPinchGesturesValidation",
            "AppRotateGesturesValidation",
            "CustomMultitouchGesturesValidation"
        };

        public static readonly string[] MultitouchGesturesPerformanceMetrics = {
            "MultitouchGesturesTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMultitouchGesturesValidationTimeMinutes = 4;
        public const int MaxMultitouchGesturesMemoryValidationTimeMinutes = 2;
        public const int MaxMultitouchGesturesCpuValidationTimeMinutes = 3;
        public const int MaxMultitouchGesturesBatteryValidationTimeMinutes = 2;
        public const int MaxMultitouchGesturesNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de gestes de pincement
    /// </summary>
    public static class PinchGesturesPerformance
    {
        public const int MaxPinchGesturesTimeSeconds = 0.8;
        public const int MaxPinchGesturesMemoryMB = 6;
        public const int MaxPinchGesturesCpuPercentage = 5;
        public const int MaxPinchGesturesBatteryPercentage = 0.25;
        public const int MaxPinchGesturesNetworkMB = 0.08;

        public static readonly string[] PinchGesturesTypes = {
            "AppPinchGestures",
            "AppPinchZoomGestures",
            "AppPinchScaleGestures",
            "CustomPinchGestures"
        };

        public static readonly string[] PinchGesturesComponents = {
            "PinchZoomGestures",
            "PinchScaleGestures",
            "CustomPinchGestures"
        };

        public static readonly string[] PinchGesturesValidationTypes = {
            "AppPinchGesturesValidation",
            "AppPinchZoomGesturesValidation",
            "AppPinchScaleGesturesValidation",
            "CustomPinchGesturesValidation"
        };

        public static readonly string[] PinchGesturesPerformanceMetrics = {
            "PinchGesturesTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxPinchGesturesValidationTimeMinutes = 3;
        public const int MaxPinchGesturesMemoryValidationTimeMinutes = 2;
        public const int MaxPinchGesturesCpuValidationTimeMinutes = 2;
        public const int MaxPinchGesturesBatteryValidationTimeMinutes = 1;
        public const int MaxPinchGesturesNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de gestes de rotation
    /// </summary>
    public static class RotateGesturesPerformance
    {
        public const int MaxRotateGesturesTimeSeconds = 0.9;
        public const int MaxRotateGesturesMemoryMB = 7;
        public const int MaxRotateGesturesCpuPercentage = 5;
        public const int MaxRotateGesturesBatteryPercentage = 0.28;
        public const int MaxRotateGesturesNetworkMB = 0.09;

        public static readonly string[] RotateGesturesTypes = {
            "AppRotateGestures",
            "AppRotationGestures",
            "AppTwistGestures",
            "CustomRotateGestures"
        };

        public static readonly string[] RotateGesturesComponents = {
            "RotationGestures",
            "TwistGestures",
            "CustomRotateGestures"
        };

        public static readonly string[] RotateGesturesValidationTypes = {
            "AppRotateGesturesValidation",
            "AppRotationGesturesValidation",
            "AppTwistGesturesValidation",
            "CustomRotateGesturesValidation"
        };

        public static readonly string[] RotateGesturesPerformanceMetrics = {
            "RotateGesturesTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxRotateGesturesValidationTimeMinutes = 3;
        public const int MaxRotateGesturesMemoryValidationTimeMinutes = 2;
        public const int MaxRotateGesturesCpuValidationTimeMinutes = 2;
        public const int MaxRotateGesturesBatteryValidationTimeMinutes = 1;
        public const int MaxRotateGesturesNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de gestes multitouch personnalisés
    /// </summary>
    public static class CustomMultitouchGesturesPerformance
    {
        public const int MaxCustomMultitouchGesturesTimeSeconds = 1.2;
        public const int MaxCustomMultitouchGesturesMemoryMB = 10;
        public const int MaxCustomMultitouchGesturesCpuPercentage = 8;
        public const int MaxCustomMultitouchGesturesBatteryPercentage = 0.4;
        public const int MaxCustomMultitouchGesturesNetworkMB = 0.15;

        public static readonly string[] CustomMultitouchGesturesTypes = {
            "AppCustomMultitouchGestures",
            "AppBusinessLogicMultitouchGestures",
            "AppUserInterfaceMultitouchGestures",
            "CustomMultitouchGestures"
        };

        public static readonly string[] CustomMultitouchGesturesComponents = {
            "BusinessLogicMultitouchGestures",
            "UserInterfaceMultitouchGestures",
            "CustomMultitouchGestures"
        };

        public static readonly string[] CustomMultitouchGesturesValidationTypes = {
            "AppCustomMultitouchGesturesValidation",
            "AppBusinessLogicMultitouchGesturesValidation",
            "AppUserInterfaceMultitouchGesturesValidation",
            "CustomMultitouchGesturesValidation"
        };

        public static readonly string[] CustomMultitouchGesturesPerformanceMetrics = {
            "CustomMultitouchGesturesTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomMultitouchGesturesValidationTimeMinutes = 5;
        public const int MaxCustomMultitouchGesturesMemoryValidationTimeMinutes = 3;
        public const int MaxCustomMultitouchGesturesCpuValidationTimeMinutes = 3;
        public const int MaxCustomMultitouchGesturesBatteryValidationTimeMinutes = 2;
        public const int MaxCustomMultitouchGesturesNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de détection multitouch
    /// </summary>
    public static class MultitouchDetectionPerformance
    {
        public const int MaxMultitouchDetectionTimeSeconds = 0.5;
        public const int MaxMultitouchDetectionMemoryMB = 5;
        public const int MaxMultitouchDetectionCpuPercentage = 4;
        public const int MaxMultitouchDetectionBatteryPercentage = 0.2;
        public const int MaxMultitouchDetectionNetworkMB = 0.05;

        public static readonly string[] MultitouchDetectionTypes = {
            "AppMultitouchDetection",
            "AppTouchPointDetection",
            "AppGestureDetection",
            "CustomMultitouchDetection"
        };

        public static readonly string[] MultitouchDetectionComponents = {
            "TouchPointDetection",
            "GestureDetection",
            "CustomMultitouchDetection"
        };

        public static readonly string[] MultitouchDetectionValidationTypes = {
            "AppMultitouchDetectionValidation",
            "AppTouchPointDetectionValidation",
            "AppGestureDetectionValidation",
            "CustomMultitouchDetectionValidation"
        };

        public static readonly string[] MultitouchDetectionPerformanceMetrics = {
            "MultitouchDetectionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMultitouchDetectionValidationTimeMinutes = 2;
        public const int MaxMultitouchDetectionMemoryValidationTimeMinutes = 1;
        public const int MaxMultitouchDetectionCpuValidationTimeMinutes = 2;
        public const int MaxMultitouchDetectionBatteryValidationTimeMinutes = 1;
        public const int MaxMultitouchDetectionNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement multitouch
    /// </summary>
    public static class MultitouchProcessingPerformance
    {
        public const int MaxMultitouchProcessingTimeSeconds = 0.7;
        public const int MaxMultitouchProcessingMemoryMB = 6;
        public const int MaxMultitouchProcessingCpuPercentage = 5;
        public const int MaxMultitouchProcessingBatteryPercentage = 0.25;
        public const int MaxMultitouchProcessingNetworkMB = 0.08;

        public static readonly string[] MultitouchProcessingTypes = {
            "AppMultitouchProcessing",
            "AppTouchEventProcessing",
            "AppGestureProcessing",
            "CustomMultitouchProcessing"
        };

        public static readonly string[] MultitouchProcessingComponents = {
            "TouchEventProcessing",
            "GestureProcessing",
            "CustomMultitouchProcessing"
        };

        public static readonly string[] MultitouchProcessingValidationTypes = {
            "AppMultitouchProcessingValidation",
            "AppTouchEventProcessingValidation",
            "AppGestureProcessingValidation",
            "CustomMultitouchProcessingValidation"
        };

        public static readonly string[] MultitouchProcessingPerformanceMetrics = {
            "MultitouchProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMultitouchProcessingValidationTimeMinutes = 3;
        public const int MaxMultitouchProcessingMemoryValidationTimeMinutes = 2;
        public const int MaxMultitouchProcessingCpuValidationTimeMinutes = 2;
        public const int MaxMultitouchProcessingBatteryValidationTimeMinutes = 1;
        public const int MaxMultitouchProcessingNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de réponse multitouch
    /// </summary>
    public static class MultitouchResponsePerformance
    {
        public const int MaxMultitouchResponseTimeSeconds = 0.3;
        public const int MaxMultitouchResponseMemoryMB = 4;
        public const int MaxMultitouchResponseCpuPercentage = 3;
        public const int MaxMultitouchResponseBatteryPercentage = 0.15;
        public const int MaxMultitouchResponseNetworkMB = 0.05;

        public static readonly string[] MultitouchResponseTypes = {
            "AppMultitouchResponse",
            "AppTouchResponse",
            "AppGestureResponse",
            "CustomMultitouchResponse"
        };

        public static readonly string[] MultitouchResponseComponents = {
            "TouchResponse",
            "GestureResponse",
            "CustomMultitouchResponse"
        };

        public static readonly string[] MultitouchResponseValidationTypes = {
            "AppMultitouchResponseValidation",
            "AppTouchResponseValidation",
            "AppGestureResponseValidation",
            "CustomMultitouchResponseValidation"
        };

        public static readonly string[] MultitouchResponsePerformanceMetrics = {
            "MultitouchResponseTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMultitouchResponseValidationTimeMinutes = 2;
        public const int MaxMultitouchResponseMemoryValidationTimeMinutes = 1;
        public const int MaxMultitouchResponseCpuValidationTimeMinutes = 1;
        public const int MaxMultitouchResponseBatteryValidationTimeMinutes = 1;
        public const int MaxMultitouchResponseNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de précision multitouch
    /// </summary>
    public static class MultitouchAccuracyPerformance
    {
        public const int MaxMultitouchAccuracyPixels = 5;
        public const int MaxMultitouchAccuracyTimeSeconds = 0.4;
        public const int MaxMultitouchAccuracyMemoryMB = 3;
        public const int MaxMultitouchAccuracyCpuPercentage = 2;
        public const int MaxMultitouchAccuracyBatteryPercentage = 0.1;

        public static readonly string[] MultitouchAccuracyTypes = {
            "AppMultitouchAccuracy",
            "AppTouchAccuracy",
            "AppGestureAccuracy",
            "CustomMultitouchAccuracy"
        };

        public static readonly string[] MultitouchAccuracyComponents = {
            "TouchAccuracy",
            "GestureAccuracy",
            "CustomMultitouchAccuracy"
        };

        public static readonly string[] MultitouchAccuracyValidationTypes = {
            "AppMultitouchAccuracyValidation",
            "AppTouchAccuracyValidation",
            "AppGestureAccuracyValidation",
            "CustomMultitouchAccuracyValidation"
        };

        public static readonly string[] MultitouchAccuracyPerformanceMetrics = {
            "MultitouchAccuracy",
            "MultitouchAccuracyTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage"
        };

        public const int MaxMultitouchAccuracyValidationTimeMinutes = 2;
        public const int MaxMultitouchAccuracyTimeValidationTimeMinutes = 1;
        public const int MaxMultitouchAccuracyMemoryValidationTimeMinutes = 1;
        public const int MaxMultitouchAccuracyCpuValidationTimeMinutes = 1;
        public const int MaxMultitouchAccuracyBatteryValidationTimeMinutes = 1;
    }
}
