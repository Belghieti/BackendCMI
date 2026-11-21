using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de batterie pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de batterie mobile
/// </summary>
public static class BatteryPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile d'utilisation de batterie
    /// </summary>
    public static class BatteryUsagePerformance
    {
        public const int MaxBatteryUsagePercentage = 5;
        public const int MaxBatteryUsageRatePercentagePerHour = 2;
        public const int MaxBatteryUsageMemoryMB = 20;
        public const int MaxBatteryUsageCpuPercentage = 15;
        public const int MaxBatteryUsageNetworkMB = 3;

        public static readonly string[] BatteryUsageTypes = {
            "AppBatteryUsage",
            "AppScreenBatteryUsage",
            "AppProcessingBatteryUsage",
            "CustomBatteryUsage"
        };

        public static readonly string[] BatteryUsageComponents = {
            "ScreenBatteryUsage",
            "ProcessingBatteryUsage",
            "CustomBatteryUsage"
        };

        public static readonly string[] BatteryUsageValidationTypes = {
            "AppBatteryUsageValidation",
            "AppScreenBatteryUsageValidation",
            "AppProcessingBatteryUsageValidation",
            "CustomBatteryUsageValidation"
        };

        public static readonly string[] BatteryUsagePerformanceMetrics = {
            "BatteryUsagePercentage",
            "BatteryUsageRate",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryUsageValidationTimeMinutes = 10;
        public const int MaxBatteryUsageRateValidationTimeMinutes = 6;
        public const int MaxBatteryUsageMemoryValidationTimeMinutes = 5;
        public const int MaxBatteryUsageCpuValidationTimeMinutes = 4;
        public const int MaxBatteryUsageNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de décharge de batterie
    /// </summary>
    public static class BatteryDrainPerformance
    {
        public const int MaxBatteryDrainPercentage = 3;
        public const int MaxBatteryDrainRatePercentagePerHour = 1.5;
        public const int MaxBatteryDrainMemoryMB = 15;
        public const int MaxBatteryDrainCpuPercentage = 12;
        public const int MaxBatteryDrainNetworkMB = 2;

        public static readonly string[] BatteryDrainTypes = {
            "AppBatteryDrain",
            "AppBackgroundBatteryDrain",
            "AppForegroundBatteryDrain",
            "CustomBatteryDrain"
        };

        public static readonly string[] BatteryDrainComponents = {
            "BackgroundBatteryDrain",
            "ForegroundBatteryDrain",
            "CustomBatteryDrain"
        };

        public static readonly string[] BatteryDrainValidationTypes = {
            "AppBatteryDrainValidation",
            "AppBackgroundBatteryDrainValidation",
            "AppForegroundBatteryDrainValidation",
            "CustomBatteryDrainValidation"
        };

        public static readonly string[] BatteryDrainPerformanceMetrics = {
            "BatteryDrainPercentage",
            "BatteryDrainRate",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryDrainValidationTimeMinutes = 8;
        public const int MaxBatteryDrainRateValidationTimeMinutes = 5;
        public const int MaxBatteryDrainMemoryValidationTimeMinutes = 4;
        public const int MaxBatteryDrainCpuValidationTimeMinutes = 3;
        public const int MaxBatteryDrainNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de température de batterie
    /// </summary>
    public static class BatteryTemperaturePerformance
    {
        public const int MaxBatteryTemperatureCelsius = 40;
        public const int MaxBatteryTemperatureRateCelsiusPerMinute = 2;
        public const int MaxBatteryTemperatureMemoryMB = 10;
        public const int MaxBatteryTemperatureCpuPercentage = 8;
        public const int MaxBatteryTemperatureNetworkMB = 1;

        public static readonly string[] BatteryTemperatureTypes = {
            "AppBatteryTemperature",
            "AppChargingBatteryTemperature",
            "AppDischargingBatteryTemperature",
            "CustomBatteryTemperature"
        };

        public static readonly string[] BatteryTemperatureComponents = {
            "ChargingBatteryTemperature",
            "DischargingBatteryTemperature",
            "CustomBatteryTemperature"
        };

        public static readonly string[] BatteryTemperatureValidationTypes = {
            "AppBatteryTemperatureValidation",
            "AppChargingBatteryTemperatureValidation",
            "AppDischargingBatteryTemperatureValidation",
            "CustomBatteryTemperatureValidation"
        };

        public static readonly string[] BatteryTemperaturePerformanceMetrics = {
            "BatteryTemperature",
            "BatteryTemperatureRate",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryTemperatureValidationTimeMinutes = 6;
        public const int MaxBatteryTemperatureRateValidationTimeMinutes = 4;
        public const int MaxBatteryTemperatureMemoryValidationTimeMinutes = 3;
        public const int MaxBatteryTemperatureCpuValidationTimeMinutes = 2;
        public const int MaxBatteryTemperatureNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de tension de batterie
    /// </summary>
    public static class BatteryVoltagePerformance
    {
        public const int MaxBatteryVoltageVolts = 4.2;
        public const int MaxBatteryVoltageRateVoltsPerMinute = 0.1;
        public const int MaxBatteryVoltageMemoryMB = 8;
        public const int MaxBatteryVoltageCpuPercentage = 6;
        public const int MaxBatteryVoltageNetworkMB = 0.5;

        public static readonly string[] BatteryVoltageTypes = {
            "AppBatteryVoltage",
            "AppChargingBatteryVoltage",
            "AppDischargingBatteryVoltage",
            "CustomBatteryVoltage"
        };

        public static readonly string[] BatteryVoltageComponents = {
            "ChargingBatteryVoltage",
            "DischargingBatteryVoltage",
            "CustomBatteryVoltage"
        };

        public static readonly string[] BatteryVoltageValidationTypes = {
            "AppBatteryVoltageValidation",
            "AppChargingBatteryVoltageValidation",
            "AppDischargingBatteryVoltageValidation",
            "CustomBatteryVoltageValidation"
        };

        public static readonly string[] BatteryVoltagePerformanceMetrics = {
            "BatteryVoltage",
            "BatteryVoltageRate",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryVoltageValidationTimeMinutes = 5;
        public const int MaxBatteryVoltageRateValidationTimeMinutes = 3;
        public const int MaxBatteryVoltageMemoryValidationTimeMinutes = 2;
        public const int MaxBatteryVoltageCpuValidationTimeMinutes = 2;
        public const int MaxBatteryVoltageNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de courant de batterie
    /// </summary>
    public static class BatteryCurrentPerformance
    {
        public const int MaxBatteryCurrentAmps = 2.0;
        public const int MaxBatteryCurrentRateAmpsPerMinute = 0.2;
        public const int MaxBatteryCurrentMemoryMB = 6;
        public const int MaxBatteryCurrentCpuPercentage = 5;
        public const int MaxBatteryCurrentNetworkMB = 0.3;

        public static readonly string[] BatteryCurrentTypes = {
            "AppBatteryCurrent",
            "AppChargingBatteryCurrent",
            "AppDischargingBatteryCurrent",
            "CustomBatteryCurrent"
        };

        public static readonly string[] BatteryCurrentComponents = {
            "ChargingBatteryCurrent",
            "DischargingBatteryCurrent",
            "CustomBatteryCurrent"
        };

        public static readonly string[] BatteryCurrentValidationTypes = {
            "AppBatteryCurrentValidation",
            "AppChargingBatteryCurrentValidation",
            "AppDischargingBatteryCurrentValidation",
            "CustomBatteryCurrentValidation"
        };

        public static readonly string[] BatteryCurrentPerformanceMetrics = {
            "BatteryCurrent",
            "BatteryCurrentRate",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryCurrentValidationTimeMinutes = 4;
        public const int MaxBatteryCurrentRateValidationTimeMinutes = 2;
        public const int MaxBatteryCurrentMemoryValidationTimeMinutes = 2;
        public const int MaxBatteryCurrentCpuValidationTimeMinutes = 2;
        public const int MaxBatteryCurrentNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de cycle de batterie
    /// </summary>
    public static class BatteryCyclePerformance
    {
        public const int MaxBatteryCycleCount = 1000;
        public const int MaxBatteryCycleRateCountPerDay = 2;
        public const int MaxBatteryCycleMemoryMB = 5;
        public const int MaxBatteryCycleCpuPercentage = 4;
        public const int MaxBatteryCycleNetworkMB = 0.2;

        public static readonly string[] BatteryCycleTypes = {
            "AppBatteryCycle",
            "AppChargingCycle",
            "AppDischargingCycle",
            "CustomBatteryCycle"
        };

        public static readonly string[] BatteryCycleComponents = {
            "ChargingCycle",
            "DischargingCycle",
            "CustomBatteryCycle"
        };

        public static readonly string[] BatteryCycleValidationTypes = {
            "AppBatteryCycleValidation",
            "AppChargingCycleValidation",
            "AppDischargingCycleValidation",
            "CustomBatteryCycleValidation"
        };

        public static readonly string[] BatteryCyclePerformanceMetrics = {
            "BatteryCycleCount",
            "BatteryCycleRate",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryCycleValidationTimeMinutes = 3;
        public const int MaxBatteryCycleRateValidationTimeMinutes = 2;
        public const int MaxBatteryCycleMemoryValidationTimeMinutes = 1;
        public const int MaxBatteryCycleCpuValidationTimeMinutes = 1;
        public const int MaxBatteryCycleNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de santé de batterie
    /// </summary>
    public static class BatteryHealthPerformance
    {
        public const int MaxBatteryHealthPercentage = 100;
        public const int MaxBatteryHealthDegradationPercentagePerMonth = 2;
        public const int MaxBatteryHealthMemoryMB = 4;
        public const int MaxBatteryHealthCpuPercentage = 3;
        public const int MaxBatteryHealthNetworkMB = 0.1;

        public static readonly string[] BatteryHealthTypes = {
            "AppBatteryHealth",
            "AppBatteryCapacity",
            "AppBatteryWear",
            "CustomBatteryHealth"
        };

        public static readonly string[] BatteryHealthComponents = {
            "BatteryCapacity",
            "BatteryWear",
            "CustomBatteryHealth"
        };

        public static readonly string[] BatteryHealthValidationTypes = {
            "AppBatteryHealthValidation",
            "AppBatteryCapacityValidation",
            "AppBatteryWearValidation",
            "CustomBatteryHealthValidation"
        };

        public static readonly string[] BatteryHealthPerformanceMetrics = {
            "BatteryHealthPercentage",
            "BatteryHealthDegradation",
            "MemoryUsage",
            "CpuUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryHealthValidationTimeMinutes = 2;
        public const int MaxBatteryHealthDegradationValidationTimeMinutes = 1;
        public const int MaxBatteryHealthMemoryValidationTimeMinutes = 1;
        public const int MaxBatteryHealthCpuValidationTimeMinutes = 1;
        public const int MaxBatteryHealthNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'optimisation de batterie
    /// </summary>
    public static class BatteryOptimizationPerformance
    {
        public const int MaxBatteryOptimizationTimeSeconds = 5;
        public const int MaxBatteryOptimizationMemoryMB = 12;
        public const int MaxBatteryOptimizationCpuPercentage = 10;
        public const int MaxBatteryOptimizationBatteryPercentage = 0.5;
        public const int MaxBatteryOptimizationNetworkMB = 1;

        public static readonly string[] BatteryOptimizationTypes = {
            "AppBatteryOptimization",
            "AppPowerSavingMode",
            "AppBatterySaverMode",
            "CustomBatteryOptimization"
        };

        public static readonly string[] BatteryOptimizationComponents = {
            "PowerSavingMode",
            "BatterySaverMode",
            "CustomBatteryOptimization"
        };

        public static readonly string[] BatteryOptimizationValidationTypes = {
            "AppBatteryOptimizationValidation",
            "AppPowerSavingModeValidation",
            "AppBatterySaverModeValidation",
            "CustomBatteryOptimizationValidation"
        };

        public static readonly string[] BatteryOptimizationPerformanceMetrics = {
            "BatteryOptimizationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxBatteryOptimizationValidationTimeMinutes = 6;
        public const int MaxBatteryOptimizationMemoryValidationTimeMinutes = 3;
        public const int MaxBatteryOptimizationCpuValidationTimeMinutes = 4;
        public const int MaxBatteryOptimizationBatteryValidationTimeMinutes = 2;
        public const int MaxBatteryOptimizationNetworkValidationTimeMinutes = 2;
    }
}
