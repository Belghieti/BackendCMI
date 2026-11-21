using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile d'audio pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance d'audio mobile
/// </summary>
public static class AudioPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de lecture audio
    /// </summary>
    public static class AudioPlaybackPerformance
    {
        public const int MaxAudioPlaybackTimeSeconds = 2;
        public const int MaxAudioPlaybackMemoryMB = 20;
        public const int MaxAudioPlaybackCpuPercentage = 12;
        public const int MaxAudioPlaybackBatteryPercentage = 1;
        public const int MaxAudioPlaybackNetworkMB = 1;

        public static readonly string[] AudioPlaybackTypes = {
            "AppAudioPlayback",
            "AppMusicPlayback",
            "AppSoundPlayback",
            "CustomAudioPlayback"
        };

        public static readonly string[] AudioPlaybackComponents = {
            "MusicPlayback",
            "SoundPlayback",
            "CustomAudioPlayback"
        };

        public static readonly string[] AudioPlaybackValidationTypes = {
            "AppAudioPlaybackValidation",
            "AppMusicPlaybackValidation",
            "AppSoundPlaybackValidation",
            "CustomAudioPlaybackValidation"
        };

        public static readonly string[] AudioPlaybackPerformanceMetrics = {
            "AudioPlaybackTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioPlaybackValidationTimeMinutes = 8;
        public const int MaxAudioPlaybackMemoryValidationTimeMinutes = 4;
        public const int MaxAudioPlaybackCpuValidationTimeMinutes = 5;
        public const int MaxAudioPlaybackBatteryValidationTimeMinutes = 3;
        public const int MaxAudioPlaybackNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'enregistrement audio
    /// </summary>
    public static class AudioRecordingPerformance
    {
        public const int MaxAudioRecordingTimeSeconds = 3;
        public const int MaxAudioRecordingMemoryMB = 25;
        public const int MaxAudioRecordingCpuPercentage = 15;
        public const int MaxAudioRecordingBatteryPercentage = 1.5;
        public const int MaxAudioRecordingNetworkMB = 1.5;

        public static readonly string[] AudioRecordingTypes = {
            "AppAudioRecording",
            "AppVoiceRecording",
            "AppMusicRecording",
            "CustomAudioRecording"
        };

        public static readonly string[] AudioRecordingComponents = {
            "VoiceRecording",
            "MusicRecording",
            "CustomAudioRecording"
        };

        public static readonly string[] AudioRecordingValidationTypes = {
            "AppAudioRecordingValidation",
            "AppVoiceRecordingValidation",
            "AppMusicRecordingValidation",
            "CustomAudioRecordingValidation"
        };

        public static readonly string[] AudioRecordingPerformanceMetrics = {
            "AudioRecordingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioRecordingValidationTimeMinutes = 10;
        public const int MaxAudioRecordingMemoryValidationTimeMinutes = 5;
        public const int MaxAudioRecordingCpuValidationTimeMinutes = 6;
        public const int MaxAudioRecordingBatteryValidationTimeMinutes = 4;
        public const int MaxAudioRecordingNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement audio
    /// </summary>
    public static class AudioProcessingPerformance
    {
        public const int MaxAudioProcessingTimeSeconds = 2.5;
        public const int MaxAudioProcessingMemoryMB = 30;
        public const int MaxAudioProcessingCpuPercentage = 18;
        public const int MaxAudioProcessingBatteryPercentage = 1.2;
        public const int MaxAudioProcessingNetworkMB = 1.2;

        public static readonly string[] AudioProcessingTypes = {
            "AppAudioProcessing",
            "AppRealTimeAudioProcessing",
            "AppBatchAudioProcessing",
            "CustomAudioProcessing"
        };

        public static readonly string[] AudioProcessingComponents = {
            "RealTimeAudioProcessing",
            "BatchAudioProcessing",
            "CustomAudioProcessing"
        };

        public static readonly string[] AudioProcessingValidationTypes = {
            "AppAudioProcessingValidation",
            "AppRealTimeAudioProcessingValidation",
            "AppBatchAudioProcessingValidation",
            "CustomAudioProcessingValidation"
        };

        public static readonly string[] AudioProcessingPerformanceMetrics = {
            "AudioProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioProcessingValidationTimeMinutes = 12;
        public const int MaxAudioProcessingMemoryValidationTimeMinutes = 6;
        public const int MaxAudioProcessingCpuValidationTimeMinutes = 7;
        public const int MaxAudioProcessingBatteryValidationTimeMinutes = 4;
        public const int MaxAudioProcessingNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'audio personnalisé
    /// </summary>
    public static class CustomAudioPerformance
    {
        public const int MaxCustomAudioTimeSeconds = 3.5;
        public const int MaxCustomAudioMemoryMB = 35;
        public const int MaxCustomAudioCpuPercentage = 22;
        public const int MaxCustomAudioBatteryPercentage = 1.8;
        public const int MaxCustomAudioNetworkMB = 1.8;

        public static readonly string[] CustomAudioTypes = {
            "AppCustomAudio",
            "AppBusinessLogicAudio",
            "AppUserInterfaceAudio",
            "CustomAudio"
        };

        public static readonly string[] CustomAudioComponents = {
            "BusinessLogicAudio",
            "UserInterfaceAudio",
            "CustomAudio"
        };

        public static readonly string[] CustomAudioValidationTypes = {
            "AppCustomAudioValidation",
            "AppBusinessLogicAudioValidation",
            "AppUserInterfaceAudioValidation",
            "CustomAudioValidation"
        };

        public static readonly string[] CustomAudioPerformanceMetrics = {
            "CustomAudioTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomAudioValidationTimeMinutes = 15;
        public const int MaxCustomAudioMemoryValidationTimeMinutes = 8;
        public const int MaxCustomAudioCpuValidationTimeMinutes = 9;
        public const int MaxCustomAudioBatteryValidationTimeMinutes = 6;
        public const int MaxCustomAudioNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de compression audio
    /// </summary>
    public static class AudioCompressionPerformance
    {
        public const int MaxAudioCompressionTimeSeconds = 2;
        public const int MaxAudioCompressionMemoryMB = 20;
        public const int MaxAudioCompressionCpuPercentage = 15;
        public const int MaxAudioCompressionBatteryPercentage = 1;
        public const int MaxAudioCompressionNetworkMB = 1;

        public static readonly string[] AudioCompressionTypes = {
            "AppAudioCompression",
            "AppMP3Compression",
            "AppAACCompression",
            "CustomAudioCompression"
        };

        public static readonly string[] AudioCompressionComponents = {
            "MP3Compression",
            "AACCompression",
            "CustomAudioCompression"
        };

        public static readonly string[] AudioCompressionValidationTypes = {
            "AppAudioCompressionValidation",
            "AppMP3CompressionValidation",
            "AppAACCompressionValidation",
            "CustomAudioCompressionValidation"
        };

        public static readonly string[] AudioCompressionPerformanceMetrics = {
            "AudioCompressionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioCompressionValidationTimeMinutes = 8;
        public const int MaxAudioCompressionMemoryValidationTimeMinutes = 4;
        public const int MaxAudioCompressionCpuValidationTimeMinutes = 5;
        public const int MaxAudioCompressionBatteryValidationTimeMinutes = 3;
        public const int MaxAudioCompressionNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de décompression audio
    /// </summary>
    public static class AudioDecompressionPerformance
    {
        public const int MaxAudioDecompressionTimeSeconds = 1.5;
        public const int MaxAudioDecompressionMemoryMB = 15;
        public const int MaxAudioDecompressionCpuPercentage = 10;
        public const int MaxAudioDecompressionBatteryPercentage = 0.8;
        public const int MaxAudioDecompressionNetworkMB = 0.8;

        public static readonly string[] AudioDecompressionTypes = {
            "AppAudioDecompression",
            "AppMP3Decompression",
            "AppAACDecompression",
            "CustomAudioDecompression"
        };

        public static readonly string[] AudioDecompressionComponents = {
            "MP3Decompression",
            "AACDecompression",
            "CustomAudioDecompression"
        };

        public static readonly string[] AudioDecompressionValidationTypes = {
            "AppAudioDecompressionValidation",
            "AppMP3DecompressionValidation",
            "AppAACDecompressionValidation",
            "CustomAudioDecompressionValidation"
        };

        public static readonly string[] AudioDecompressionPerformanceMetrics = {
            "AudioDecompressionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioDecompressionValidationTimeMinutes = 6;
        public const int MaxAudioDecompressionMemoryValidationTimeMinutes = 3;
        public const int MaxAudioDecompressionCpuValidationTimeMinutes = 4;
        public const int MaxAudioDecompressionBatteryValidationTimeMinutes = 2;
        public const int MaxAudioDecompressionNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de streaming audio
    /// </summary>
    public static class AudioStreamingPerformance
    {
        public const int MaxAudioStreamingTimeSeconds = 4;
        public const int MaxAudioStreamingMemoryMB = 40;
        public const int MaxAudioStreamingCpuPercentage = 20;
        public const int MaxAudioStreamingBatteryPercentage = 2;
        public const int MaxAudioStreamingNetworkMB = 3;

        public static readonly string[] AudioStreamingTypes = {
            "AppAudioStreaming",
            "AppLiveAudioStreaming",
            "AppOnDemandAudioStreaming",
            "CustomAudioStreaming"
        };

        public static readonly string[] AudioStreamingComponents = {
            "LiveAudioStreaming",
            "OnDemandAudioStreaming",
            "CustomAudioStreaming"
        };

        public static readonly string[] AudioStreamingValidationTypes = {
            "AppAudioStreamingValidation",
            "AppLiveAudioStreamingValidation",
            "AppOnDemandAudioStreamingValidation",
            "CustomAudioStreamingValidation"
        };

        public static readonly string[] AudioStreamingPerformanceMetrics = {
            "AudioStreamingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioStreamingValidationTimeMinutes = 16;
        public const int MaxAudioStreamingMemoryValidationTimeMinutes = 8;
        public const int MaxAudioStreamingCpuValidationTimeMinutes = 10;
        public const int MaxAudioStreamingBatteryValidationTimeMinutes = 6;
        public const int MaxAudioStreamingNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de qualité audio
    /// </summary>
    public static class AudioQualityPerformance
    {
        public const int MaxAudioQualityTimeSeconds = 1;
        public const int MaxAudioQualityMemoryMB = 10;
        public const int MaxAudioQualityCpuPercentage = 8;
        public const int MaxAudioQualityBatteryPercentage = 0.5;
        public const int MaxAudioQualityNetworkMB = 0.5;

        public static readonly string[] AudioQualityTypes = {
            "AppAudioQuality",
            "AppHighQualityAudio",
            "AppLowQualityAudio",
            "CustomAudioQuality"
        };

        public static readonly string[] AudioQualityComponents = {
            "HighQualityAudio",
            "LowQualityAudio",
            "CustomAudioQuality"
        };

        public static readonly string[] AudioQualityValidationTypes = {
            "AppAudioQualityValidation",
            "AppHighQualityAudioValidation",
            "AppLowQualityAudioValidation",
            "CustomAudioQualityValidation"
        };

        public static readonly string[] AudioQualityPerformanceMetrics = {
            "AudioQualityTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAudioQualityValidationTimeMinutes = 4;
        public const int MaxAudioQualityMemoryValidationTimeMinutes = 2;
        public const int MaxAudioQualityCpuValidationTimeMinutes = 3;
        public const int MaxAudioQualityBatteryValidationTimeMinutes = 2;
        public const int MaxAudioQualityNetworkValidationTimeMinutes = 2;
    }
}
