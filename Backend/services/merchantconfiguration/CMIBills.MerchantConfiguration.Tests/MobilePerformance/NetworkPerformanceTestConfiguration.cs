using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de réseau pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de réseau mobile
/// </summary>
public static class NetworkPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de connexion réseau
    /// </summary>
    public static class NetworkConnectionPerformance
    {
        public const int MaxNetworkConnectionTimeSeconds = 3;
        public const int MaxNetworkConnectionMemoryMB = 15;
        public const int MaxNetworkConnectionCpuPercentage = 10;
        public const int MaxNetworkConnectionBatteryPercentage = 0.8;
        public const int MaxNetworkConnectionNetworkMB = 1;

        public static readonly string[] NetworkConnectionTypes = {
            "AppNetworkConnection",
            "AppWiFiConnection",
            "AppCellularConnection",
            "CustomNetworkConnection"
        };

        public static readonly string[] NetworkConnectionComponents = {
            "WiFiConnection",
            "CellularConnection",
            "CustomNetworkConnection"
        };

        public static readonly string[] NetworkConnectionValidationTypes = {
            "AppNetworkConnectionValidation",
            "AppWiFiConnectionValidation",
            "AppCellularConnectionValidation",
            "CustomNetworkConnectionValidation"
        };

        public static readonly string[] NetworkConnectionPerformanceMetrics = {
            "NetworkConnectionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkConnectionValidationTimeMinutes = 10;
        public const int MaxNetworkConnectionMemoryValidationTimeMinutes = 5;
        public const int MaxNetworkConnectionCpuValidationTimeMinutes = 6;
        public const int MaxNetworkConnectionBatteryValidationTimeMinutes = 4;
        public const int MaxNetworkConnectionNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transfert de données
    /// </summary>
    public static class DataTransferPerformance
    {
        public const int MaxDataTransferTimeSeconds = 5;
        public const int MaxDataTransferMemoryMB = 20;
        public const int MaxDataTransferCpuPercentage = 12;
        public const int MaxDataTransferBatteryPercentage = 1;
        public const int MaxDataTransferNetworkMB = 2;

        public static readonly string[] DataTransferTypes = {
            "AppDataTransfer",
            "AppUploadTransfer",
            "AppDownloadTransfer",
            "CustomDataTransfer"
        };

        public static readonly string[] DataTransferComponents = {
            "UploadTransfer",
            "DownloadTransfer",
            "CustomDataTransfer"
        };

        public static readonly string[] DataTransferValidationTypes = {
            "AppDataTransferValidation",
            "AppUploadTransferValidation",
            "AppDownloadTransferValidation",
            "CustomDataTransferValidation"
        };

        public static readonly string[] DataTransferPerformanceMetrics = {
            "DataTransferTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataTransferValidationTimeMinutes = 12;
        public const int MaxDataTransferMemoryValidationTimeMinutes = 6;
        public const int MaxDataTransferCpuValidationTimeMinutes = 7;
        public const int MaxDataTransferBatteryValidationTimeMinutes = 5;
        public const int MaxDataTransferNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de latence réseau
    /// </summary>
    public static class NetworkLatencyPerformance
    {
        public const int MaxNetworkLatencySeconds = 2;
        public const int MaxNetworkLatencyMemoryMB = 8;
        public const int MaxNetworkLatencyCpuPercentage = 6;
        public const int MaxNetworkLatencyBatteryPercentage = 0.4;
        public const int MaxNetworkLatencyNetworkMB = 0.5;

        public static readonly string[] NetworkLatencyTypes = {
            "AppNetworkLatency",
            "AppPingLatency",
            "AppRoundTripLatency",
            "CustomNetworkLatency"
        };

        public static readonly string[] NetworkLatencyComponents = {
            "PingLatency",
            "RoundTripLatency",
            "CustomNetworkLatency"
        };

        public static readonly string[] NetworkLatencyValidationTypes = {
            "AppNetworkLatencyValidation",
            "AppPingLatencyValidation",
            "AppRoundTripLatencyValidation",
            "CustomNetworkLatencyValidation"
        };

        public static readonly string[] NetworkLatencyPerformanceMetrics = {
            "NetworkLatency",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkLatencyValidationTimeMinutes = 8;
        public const int MaxNetworkLatencyMemoryValidationTimeMinutes = 4;
        public const int MaxNetworkLatencyCpuValidationTimeMinutes = 4;
        public const int MaxNetworkLatencyBatteryValidationTimeMinutes = 3;
        public const int MaxNetworkLatencyNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de débit réseau
    /// </summary>
    public static class NetworkThroughputPerformance
    {
        public const int MaxNetworkThroughputMBps = 5;
        public const int MaxNetworkThroughputMemoryMB = 12;
        public const int MaxNetworkThroughputCpuPercentage = 8;
        public const int MaxNetworkThroughputBatteryPercentage = 0.6;
        public const int MaxNetworkThroughputNetworkMB = 1;

        public static readonly string[] NetworkThroughputTypes = {
            "AppNetworkThroughput",
            "AppUploadThroughput",
            "AppDownloadThroughput",
            "CustomNetworkThroughput"
        };

        public static readonly string[] NetworkThroughputComponents = {
            "UploadThroughput",
            "DownloadThroughput",
            "CustomNetworkThroughput"
        };

        public static readonly string[] NetworkThroughputValidationTypes = {
            "AppNetworkThroughputValidation",
            "AppUploadThroughputValidation",
            "AppDownloadThroughputValidation",
            "CustomNetworkThroughputValidation"
        };

        public static readonly string[] NetworkThroughputPerformanceMetrics = {
            "NetworkThroughput",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkThroughputValidationTimeMinutes = 10;
        public const int MaxNetworkThroughputMemoryValidationTimeMinutes = 5;
        public const int MaxNetworkThroughputCpuValidationTimeMinutes = 6;
        public const int MaxNetworkThroughputBatteryValidationTimeMinutes = 4;
        public const int MaxNetworkThroughputNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de réseau personnalisé
    /// </summary>
    public static class CustomNetworkPerformance
    {
        public const int MaxCustomNetworkTimeSeconds = 4;
        public const int MaxCustomNetworkMemoryMB = 18;
        public const int MaxCustomNetworkCpuPercentage = 14;
        public const int MaxCustomNetworkBatteryPercentage = 1.2;
        public const int MaxCustomNetworkNetworkMB = 1.8;

        public static readonly string[] CustomNetworkTypes = {
            "AppCustomNetwork",
            "AppBusinessLogicNetwork",
            "AppUserInterfaceNetwork",
            "CustomNetwork"
        };

        public static readonly string[] CustomNetworkComponents = {
            "BusinessLogicNetwork",
            "UserInterfaceNetwork",
            "CustomNetwork"
        };

        public static readonly string[] CustomNetworkValidationTypes = {
            "AppCustomNetworkValidation",
            "AppBusinessLogicNetworkValidation",
            "AppUserInterfaceNetworkValidation",
            "CustomNetworkValidation"
        };

        public static readonly string[] CustomNetworkPerformanceMetrics = {
            "CustomNetworkTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomNetworkValidationTimeMinutes = 14;
        public const int MaxCustomNetworkMemoryValidationTimeMinutes = 7;
        public const int MaxCustomNetworkCpuValidationTimeMinutes = 8;
        public const int MaxCustomNetworkBatteryValidationTimeMinutes = 6;
        public const int MaxCustomNetworkNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de perte de paquets
    /// </summary>
    public static class PacketLossPerformance
    {
        public const int MaxPacketLossPercentage = 1;
        public const int MaxPacketLossTimeSeconds = 1;
        public const int MaxPacketLossMemoryMB = 5;
        public const int MaxPacketLossCpuPercentage = 4;
        public const int MaxPacketLossBatteryPercentage = 0.3;

        public static readonly string[] PacketLossTypes = {
            "AppPacketLoss",
            "AppNetworkPacketLoss",
            "AppDataPacketLoss",
            "CustomPacketLoss"
        };

        public static readonly string[] PacketLossComponents = {
            "NetworkPacketLoss",
            "DataPacketLoss",
            "CustomPacketLoss"
        };

        public static readonly string[] PacketLossValidationTypes = {
            "AppPacketLossValidation",
            "AppNetworkPacketLossValidation",
            "AppDataPacketLossValidation",
            "CustomPacketLossValidation"
        };

        public static readonly string[] PacketLossPerformanceMetrics = {
            "PacketLossPercentage",
            "PacketLossTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage"
        };

        public const int MaxPacketLossValidationTimeMinutes = 4;
        public const int MaxPacketLossTimeValidationTimeMinutes = 2;
        public const int MaxPacketLossMemoryValidationTimeMinutes = 2;
        public const int MaxPacketLossCpuValidationTimeMinutes = 2;
        public const int MaxPacketLossBatteryValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de retry réseau
    /// </summary>
    public static class NetworkRetryPerformance
    {
        public const int MaxNetworkRetryAttempts = 3;
        public const int MaxNetworkRetryTimeSeconds = 2;
        public const int MaxNetworkRetryMemoryMB = 8;
        public const int MaxNetworkRetryCpuPercentage = 6;
        public const int MaxNetworkRetryBatteryPercentage = 0.5;

        public static readonly string[] NetworkRetryTypes = {
            "AppNetworkRetry",
            "AppConnectionRetry",
            "AppDataRetry",
            "CustomNetworkRetry"
        };

        public static readonly string[] NetworkRetryComponents = {
            "ConnectionRetry",
            "DataRetry",
            "CustomNetworkRetry"
        };

        public static readonly string[] NetworkRetryValidationTypes = {
            "AppNetworkRetryValidation",
            "AppConnectionRetryValidation",
            "AppDataRetryValidation",
            "CustomNetworkRetryValidation"
        };

        public static readonly string[] NetworkRetryPerformanceMetrics = {
            "NetworkRetryAttempts",
            "NetworkRetryTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage"
        };

        public const int MaxNetworkRetryValidationTimeMinutes = 6;
        public const int MaxNetworkRetryTimeValidationTimeMinutes = 3;
        public const int MaxNetworkRetryMemoryValidationTimeMinutes = 3;
        public const int MaxNetworkRetryCpuValidationTimeMinutes = 3;
        public const int MaxNetworkRetryBatteryValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de qualité de service réseau
    /// </summary>
    public static class NetworkQoSPerformance
    {
        public const int MaxNetworkQoSTimeSeconds = 1.5;
        public const int MaxNetworkQoSMemoryMB = 10;
        public const int MaxNetworkQoSCpuPercentage = 7;
        public const int MaxNetworkQoSBatteryPercentage = 0.5;
        public const int MaxNetworkQoSNetworkMB = 0.8;

        public static readonly string[] NetworkQoSTypes = {
            "AppNetworkQoS",
            "AppBandwidthQoS",
            "AppLatencyQoS",
            "CustomNetworkQoS"
        };

        public static readonly string[] NetworkQoSComponents = {
            "BandwidthQoS",
            "LatencyQoS",
            "CustomNetworkQoS"
        };

        public static readonly string[] NetworkQoSValidationTypes = {
            "AppNetworkQoSValidation",
            "AppBandwidthQoSValidation",
            "AppLatencyQoSValidation",
            "CustomNetworkQoSValidation"
        };

        public static readonly string[] NetworkQoSPerformanceMetrics = {
            "NetworkQoSTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkQoSValidationTimeMinutes = 6;
        public const int MaxNetworkQoSMemoryValidationTimeMinutes = 3;
        public const int MaxNetworkQoSCpuValidationTimeMinutes = 4;
        public const int MaxNetworkQoSBatteryValidationTimeMinutes = 2;
        public const int MaxNetworkQoSNetworkValidationTimeMinutes = 3;
    }
}