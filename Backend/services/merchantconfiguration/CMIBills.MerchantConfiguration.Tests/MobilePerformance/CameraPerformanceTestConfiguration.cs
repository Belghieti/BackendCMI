using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de caméra pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de caméra mobile
/// </summary>
public static class CameraPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de caméra principale
    /// </summary>
    public static class MainCameraPerformance
    {
        public const int MaxMainCameraTimeSeconds = 3;
        public const int MaxMainCameraMemoryMB = 50;
        public const int MaxMainCameraCpuPercentage = 25;
        public const int MaxMainCameraBatteryPercentage = 2;
        public const int MaxMainCameraNetworkMB = 2;

        public static readonly string[] MainCameraTypes = {
            "AppMainCamera",
            "AppRearCamera",
            "AppPrimaryCamera",
            "CustomMainCamera"
        };

        public static readonly string[] MainCameraComponents = {
            "RearCamera",
            "PrimaryCamera",
            "CustomMainCamera"
        };

        public static readonly string[] MainCameraValidationTypes = {
            "AppMainCameraValidation",
            "AppRearCameraValidation",
            "AppPrimaryCameraValidation",
            "CustomMainCameraValidation"
        };

        public static readonly string[] MainCameraPerformanceMetrics = {
            "MainCameraTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMainCameraValidationTimeMinutes = 15;
        public const int MaxMainCameraMemoryValidationTimeMinutes = 8;
        public const int MaxMainCameraCpuValidationTimeMinutes = 10;
        public const int MaxMainCameraBatteryValidationTimeMinutes = 6;
        public const int MaxMainCameraNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de caméra frontale
    /// </summary>
    public static class FrontCameraPerformance
    {
        public const int MaxFrontCameraTimeSeconds = 2.5;
        public const int MaxFrontCameraMemoryMB = 40;
        public const int MaxFrontCameraCpuPercentage = 20;
        public const int MaxFrontCameraBatteryPercentage = 1.5;
        public const int MaxFrontCameraNetworkMB = 1.5;

        public static readonly string[] FrontCameraTypes = {
            "AppFrontCamera",
            "AppSelfieCamera",
            "AppSecondaryCamera",
            "CustomFrontCamera"
        };

        public static readonly string[] FrontCameraComponents = {
            "SelfieCamera",
            "SecondaryCamera",
            "CustomFrontCamera"
        };

        public static readonly string[] FrontCameraValidationTypes = {
            "AppFrontCameraValidation",
            "AppSelfieCameraValidation",
            "AppSecondaryCameraValidation",
            "CustomFrontCameraValidation"
        };

        public static readonly string[] FrontCameraPerformanceMetrics = {
            "FrontCameraTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFrontCameraValidationTimeMinutes = 12;
        public const int MaxFrontCameraMemoryValidationTimeMinutes = 6;
        public const int MaxFrontCameraCpuValidationTimeMinutes = 8;
        public const int MaxFrontCameraBatteryValidationTimeMinutes = 5;
        public const int MaxFrontCameraNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de caméra personnalisée
    /// </summary>
    public static class CustomCameraPerformance
    {
        public const int MaxCustomCameraTimeSeconds = 3.5;
        public const int MaxCustomCameraMemoryMB = 60;
        public const int MaxCustomCameraCpuPercentage = 30;
        public const int MaxCustomCameraBatteryPercentage = 2.5;
        public const int MaxCustomCameraNetworkMB = 2.5;

        public static readonly string[] CustomCameraTypes = {
            "AppCustomCamera",
            "AppBusinessLogicCamera",
            "AppUserInterfaceCamera",
            "CustomCamera"
        };

        public static readonly string[] CustomCameraComponents = {
            "BusinessLogicCamera",
            "UserInterfaceCamera",
            "CustomCamera"
        };

        public static readonly string[] CustomCameraValidationTypes = {
            "AppCustomCameraValidation",
            "AppBusinessLogicCameraValidation",
            "AppUserInterfaceCameraValidation",
            "CustomCameraValidation"
        };

        public static readonly string[] CustomCameraPerformanceMetrics = {
            "CustomCameraTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomCameraValidationTimeMinutes = 18;
        public const int MaxCustomCameraMemoryValidationTimeMinutes = 10;
        public const int MaxCustomCameraCpuValidationTimeMinutes = 12;
        public const int MaxCustomCameraBatteryValidationTimeMinutes = 8;
        public const int MaxCustomCameraNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capture d'image
    /// </summary>
    public static class ImageCapturePerformance
    {
        public const int MaxImageCaptureTimeSeconds = 2;
        public const int MaxImageCaptureMemoryMB = 35;
        public const int MaxImageCaptureCpuPercentage = 18;
        public const int MaxImageCaptureBatteryPercentage = 1.2;
        public const int MaxImageCaptureNetworkMB = 1.5;

        public static readonly string[] ImageCaptureTypes = {
            "AppImageCapture",
            "AppPhotoCapture",
            "AppSnapshotCapture",
            "CustomImageCapture"
        };

        public static readonly string[] ImageCaptureComponents = {
            "PhotoCapture",
            "SnapshotCapture",
            "CustomImageCapture"
        };

        public static readonly string[] ImageCaptureValidationTypes = {
            "AppImageCaptureValidation",
            "AppPhotoCaptureValidation",
            "AppSnapshotCaptureValidation",
            "CustomImageCaptureValidation"
        };

        public static readonly string[] ImageCapturePerformanceMetrics = {
            "ImageCaptureTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxImageCaptureValidationTimeMinutes = 10;
        public const int MaxImageCaptureMemoryValidationTimeMinutes = 5;
        public const int MaxImageCaptureCpuValidationTimeMinutes = 6;
        public const int MaxImageCaptureBatteryValidationTimeMinutes = 4;
        public const int MaxImageCaptureNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'enregistrement vidéo
    /// </summary>
    public static class VideoRecordingPerformance
    {
        public const int MaxVideoRecordingTimeSeconds = 5;
        public const int MaxVideoRecordingMemoryMB = 80;
        public const int MaxVideoRecordingCpuPercentage = 35;
        public const int MaxVideoRecordingBatteryPercentage = 3;
        public const int MaxVideoRecordingNetworkMB = 5;

        public static readonly string[] VideoRecordingTypes = {
            "AppVideoRecording",
            "AppHighQualityVideoRecording",
            "AppLowQualityVideoRecording",
            "CustomVideoRecording"
        };

        public static readonly string[] VideoRecordingComponents = {
            "HighQualityVideoRecording",
            "LowQualityVideoRecording",
            "CustomVideoRecording"
        };

        public static readonly string[] VideoRecordingValidationTypes = {
            "AppVideoRecordingValidation",
            "AppHighQualityVideoRecordingValidation",
            "AppLowQualityVideoRecordingValidation",
            "CustomVideoRecordingValidation"
        };

        public static readonly string[] VideoRecordingPerformanceMetrics = {
            "VideoRecordingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxVideoRecordingValidationTimeMinutes = 20;
        public const int MaxVideoRecordingMemoryValidationTimeMinutes = 12;
        public const int MaxVideoRecordingCpuValidationTimeMinutes = 15;
        public const int MaxVideoRecordingBatteryValidationTimeMinutes = 10;
        public const int MaxVideoRecordingNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de prévisualisation de caméra
    /// </summary>
    public static class CameraPreviewPerformance
    {
        public const int MaxCameraPreviewTimeSeconds = 1;
        public const int MaxCameraPreviewMemoryMB = 25;
        public const int MaxCameraPreviewCpuPercentage = 15;
        public const int MaxCameraPreviewBatteryPercentage = 0.8;
        public const int MaxCameraPreviewNetworkMB = 0.5;

        public static readonly string[] CameraPreviewTypes = {
            "AppCameraPreview",
            "AppLivePreview",
            "AppRealTimePreview",
            "CustomCameraPreview"
        };

        public static readonly string[] CameraPreviewComponents = {
            "LivePreview",
            "RealTimePreview",
            "CustomCameraPreview"
        };

        public static readonly string[] CameraPreviewValidationTypes = {
            "AppCameraPreviewValidation",
            "AppLivePreviewValidation",
            "AppRealTimePreviewValidation",
            "CustomCameraPreviewValidation"
        };

        public static readonly string[] CameraPreviewPerformanceMetrics = {
            "CameraPreviewTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCameraPreviewValidationTimeMinutes = 6;
        public const int MaxCameraPreviewMemoryValidationTimeMinutes = 3;
        public const int MaxCameraPreviewCpuValidationTimeMinutes = 4;
        public const int MaxCameraPreviewBatteryValidationTimeMinutes = 2;
        public const int MaxCameraPreviewNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement d'image
    /// </summary>
    public static class ImageProcessingPerformance
    {
        public const int MaxImageProcessingTimeSeconds = 3;
        public const int MaxImageProcessingMemoryMB = 45;
        public const int MaxImageProcessingCpuPercentage = 28;
        public const int MaxImageProcessingBatteryPercentage = 2.2;
        public const int MaxImageProcessingNetworkMB = 2;

        public static readonly string[] ImageProcessingTypes = {
            "AppImageProcessing",
            "AppRealTimeImageProcessing",
            "AppBatchImageProcessing",
            "CustomImageProcessing"
        };

        public static readonly string[] ImageProcessingComponents = {
            "RealTimeImageProcessing",
            "BatchImageProcessing",
            "CustomImageProcessing"
        };

        public static readonly string[] ImageProcessingValidationTypes = {
            "AppImageProcessingValidation",
            "AppRealTimeImageProcessingValidation",
            "AppBatchImageProcessingValidation",
            "CustomImageProcessingValidation"
        };

        public static readonly string[] ImageProcessingPerformanceMetrics = {
            "ImageProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxImageProcessingValidationTimeMinutes = 15;
        public const int MaxImageProcessingMemoryValidationTimeMinutes = 8;
        public const int MaxImageProcessingCpuValidationTimeMinutes = 10;
        public const int MaxImageProcessingBatteryValidationTimeMinutes = 6;
        public const int MaxImageProcessingNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de compression d'image
    /// </summary>
    public static class ImageCompressionPerformance
    {
        public const int MaxImageCompressionTimeSeconds = 2.5;
        public const int MaxImageCompressionMemoryMB = 30;
        public const int MaxImageCompressionCpuPercentage = 20;
        public const int MaxImageCompressionBatteryPercentage = 1.5;
        public const int MaxImageCompressionNetworkMB = 1.5;

        public static readonly string[] ImageCompressionTypes = {
            "AppImageCompression",
            "AppJPEGCompression",
            "AppPNGCompression",
            "CustomImageCompression"
        };

        public static readonly string[] ImageCompressionComponents = {
            "JPEGCompression",
            "PNGCompression",
            "CustomImageCompression"
        };

        public static readonly string[] ImageCompressionValidationTypes = {
            "AppImageCompressionValidation",
            "AppJPEGCompressionValidation",
            "AppPNGCompressionValidation",
            "CustomImageCompressionValidation"
        };

        public static readonly string[] ImageCompressionPerformanceMetrics = {
            "ImageCompressionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxImageCompressionValidationTimeMinutes = 12;
        public const int MaxImageCompressionMemoryValidationTimeMinutes = 6;
        public const int MaxImageCompressionCpuValidationTimeMinutes = 8;
        public const int MaxImageCompressionBatteryValidationTimeMinutes = 5;
        public const int MaxImageCompressionNetworkValidationTimeMinutes = 4;
    }
}
