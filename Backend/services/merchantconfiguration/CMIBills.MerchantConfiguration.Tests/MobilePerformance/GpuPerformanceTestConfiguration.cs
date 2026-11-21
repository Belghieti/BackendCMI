using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de GPU pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de GPU mobile
/// </summary>
public static class GpuPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile d'utilisation de GPU
    /// </summary>
    public static class GpuUsagePerformance
    {
        public const int MaxGpuUsagePercentage = 30;
        public const int MaxGpuUsageMemoryMB = 40;
        public const int MaxGpuUsageBatteryPercentage = 2.5;
        public const int MaxGpuUsageNetworkMB = 2;
        public const int MaxGpuUsageTemperatureCelsius = 50;

        public static readonly string[] GpuUsageTypes = {
            "AppGpuUsage",
            "AppRenderingGpuUsage",
            "AppComputeGpuUsage",
            "CustomGpuUsage"
        };

        public static readonly string[] GpuUsageComponents = {
            "RenderingGpuUsage",
            "ComputeGpuUsage",
            "CustomGpuUsage"
        };

        public static readonly string[] GpuUsageValidationTypes = {
            "AppGpuUsageValidation",
            "AppRenderingGpuUsageValidation",
            "AppComputeGpuUsageValidation",
            "CustomGpuUsageValidation"
        };

        public static readonly string[] GpuUsagePerformanceMetrics = {
            "GpuUsagePercentage",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage",
            "Temperature"
        };

        public const int MaxGpuUsageValidationTimeMinutes = 12;
        public const int MaxGpuUsageMemoryValidationTimeMinutes = 6;
        public const int MaxGpuUsageBatteryValidationTimeMinutes = 5;
        public const int MaxGpuUsageNetworkValidationTimeMinutes = 4;
        public const int MaxGpuUsageTemperatureValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de rendu GPU
    /// </summary>
    public static class GpuRenderingPerformance
    {
        public const int MaxGpuRenderingTimeSeconds = 2;
        public const int MaxGpuRenderingMemoryMB = 35;
        public const int MaxGpuRenderingCpuPercentage = 20;
        public const int MaxGpuRenderingBatteryPercentage = 2;
        public const int MaxGpuRenderingFrameRate = 60;

        public static readonly string[] GpuRenderingTypes = {
            "AppGpuRendering",
            "App2DRendering",
            "App3DRendering",
            "CustomGpuRendering"
        };

        public static readonly string[] GpuRenderingComponents = {
            "2DRendering",
            "3DRendering",
            "CustomGpuRendering"
        };

        public static readonly string[] GpuRenderingValidationTypes = {
            "AppGpuRenderingValidation",
            "App2DRenderingValidation",
            "App3DRenderingValidation",
            "CustomGpuRenderingValidation"
        };

        public static readonly string[] GpuRenderingPerformanceMetrics = {
            "GpuRenderingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxGpuRenderingValidationTimeMinutes = 10;
        public const int MaxGpuRenderingMemoryValidationTimeMinutes = 5;
        public const int MaxGpuRenderingCpuValidationTimeMinutes = 6;
        public const int MaxGpuRenderingBatteryValidationTimeMinutes = 4;
        public const int MaxGpuRenderingFrameRateValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de calcul GPU
    /// </summary>
    public static class GpuComputePerformance
    {
        public const int MaxGpuComputeTimeSeconds = 3;
        public const int MaxGpuComputeMemoryMB = 45;
        public const int MaxGpuComputeCpuPercentage = 25;
        public const int MaxGpuComputeBatteryPercentage = 2.5;
        public const int MaxGpuComputeNetworkMB = 1.5;

        public static readonly string[] GpuComputeTypes = {
            "AppGpuCompute",
            "AppParallelCompute",
            "AppShaderCompute",
            "CustomGpuCompute"
        };

        public static readonly string[] GpuComputeComponents = {
            "ParallelCompute",
            "ShaderCompute",
            "CustomGpuCompute"
        };

        public static readonly string[] GpuComputeValidationTypes = {
            "AppGpuComputeValidation",
            "AppParallelComputeValidation",
            "AppShaderComputeValidation",
            "CustomGpuComputeValidation"
        };

        public static readonly string[] GpuComputePerformanceMetrics = {
            "GpuComputeTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGpuComputeValidationTimeMinutes = 12;
        public const int MaxGpuComputeMemoryValidationTimeMinutes = 6;
        public const int MaxGpuComputeCpuValidationTimeMinutes = 7;
        public const int MaxGpuComputeBatteryValidationTimeMinutes = 5;
        public const int MaxGpuComputeNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de GPU personnalisé
    /// </summary>
    public static class CustomGpuPerformance
    {
        public const int MaxCustomGpuTimeSeconds = 4;
        public const int MaxCustomGpuMemoryMB = 50;
        public const int MaxCustomGpuCpuPercentage = 30;
        public const int MaxCustomGpuBatteryPercentage = 3;
        public const int MaxCustomGpuNetworkMB = 2.5;

        public static readonly string[] CustomGpuTypes = {
            "AppCustomGpu",
            "AppBusinessLogicGpu",
            "AppAlgorithmGpu",
            "CustomGpu"
        };

        public static readonly string[] CustomGpuComponents = {
            "BusinessLogicGpu",
            "AlgorithmGpu",
            "CustomGpu"
        };

        public static readonly string[] CustomGpuValidationTypes = {
            "AppCustomGpuValidation",
            "AppBusinessLogicGpuValidation",
            "AppAlgorithmGpuValidation",
            "CustomGpuValidation"
        };

        public static readonly string[] CustomGpuPerformanceMetrics = {
            "CustomGpuTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomGpuValidationTimeMinutes = 15;
        public const int MaxCustomGpuMemoryValidationTimeMinutes = 8;
        public const int MaxCustomGpuCpuValidationTimeMinutes = 9;
        public const int MaxCustomGpuBatteryValidationTimeMinutes = 6;
        public const int MaxCustomGpuNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de température de GPU
    /// </summary>
    public static class GpuTemperaturePerformance
    {
        public const int MaxGpuTemperatureCelsius = 55;
        public const int MaxGpuTemperatureRateCelsiusPerMinute = 4;
        public const int MaxGpuTemperatureMemoryMB = 20;
        public const int MaxGpuTemperatureBatteryPercentage = 1.2;
        public const int MaxGpuTemperatureNetworkMB = 1;

        public static readonly string[] GpuTemperatureTypes = {
            "AppGpuTemperature",
            "AppCoreTemperature",
            "AppMemoryTemperature",
            "CustomGpuTemperature"
        };

        public static readonly string[] GpuTemperatureComponents = {
            "CoreTemperature",
            "MemoryTemperature",
            "CustomGpuTemperature"
        };

        public static readonly string[] GpuTemperatureValidationTypes = {
            "AppGpuTemperatureValidation",
            "AppCoreTemperatureValidation",
            "AppMemoryTemperatureValidation",
            "CustomGpuTemperatureValidation"
        };

        public static readonly string[] GpuTemperaturePerformanceMetrics = {
            "GpuTemperature",
            "GpuTemperatureRate",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGpuTemperatureValidationTimeMinutes = 8;
        public const int MaxGpuTemperatureRateValidationTimeMinutes = 5;
        public const int MaxGpuTemperatureMemoryValidationTimeMinutes = 4;
        public const int MaxGpuTemperatureBatteryValidationTimeMinutes = 3;
        public const int MaxGpuTemperatureNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de fréquence de GPU
    /// </summary>
    public static class GpuFrequencyPerformance
    {
        public const int MaxGpuFrequencyMHz = 1500;
        public const int MaxGpuFrequencyRateMHzPerMinute = 150;
        public const int MaxGpuFrequencyMemoryMB = 15;
        public const int MaxGpuFrequencyBatteryPercentage = 1;
        public const int MaxGpuFrequencyNetworkMB = 0.8;

        public static readonly string[] GpuFrequencyTypes = {
            "AppGpuFrequency",
            "AppCoreFrequency",
            "AppMemoryFrequency",
            "CustomGpuFrequency"
        };

        public static readonly string[] GpuFrequencyComponents = {
            "CoreFrequency",
            "MemoryFrequency",
            "CustomGpuFrequency"
        };

        public static readonly string[] GpuFrequencyValidationTypes = {
            "AppGpuFrequencyValidation",
            "AppCoreFrequencyValidation",
            "AppMemoryFrequencyValidation",
            "CustomGpuFrequencyValidation"
        };

        public static readonly string[] GpuFrequencyPerformanceMetrics = {
            "GpuFrequency",
            "GpuFrequencyRate",
            "MemoryUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGpuFrequencyValidationTimeMinutes = 6;
        public const int MaxGpuFrequencyRateValidationTimeMinutes = 4;
        public const int MaxGpuFrequencyMemoryValidationTimeMinutes = 3;
        public const int MaxGpuFrequencyBatteryValidationTimeMinutes = 2;
        public const int MaxGpuFrequencyNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mémoire GPU
    /// </summary>
    public static class GpuMemoryPerformance
    {
        public const int MaxGpuMemoryUsageMB = 60;
        public const int MaxGpuMemoryLeakMB = 3;
        public const int MaxGpuMemoryFragmentationPercentage = 8;
        public const int MaxGpuMemoryAllocationTimeSeconds = 1.5;
        public const int MaxGpuMemoryDeallocationTimeSeconds = 1;

        public static readonly string[] GpuMemoryTypes = {
            "AppGpuMemory",
            "AppTextureMemory",
            "AppBufferMemory",
            "CustomGpuMemory"
        };

        public static readonly string[] GpuMemoryComponents = {
            "TextureMemory",
            "BufferMemory",
            "CustomGpuMemory"
        };

        public static readonly string[] GpuMemoryValidationTypes = {
            "AppGpuMemoryValidation",
            "AppTextureMemoryValidation",
            "AppBufferMemoryValidation",
            "CustomGpuMemoryValidation"
        };

        public static readonly string[] GpuMemoryPerformanceMetrics = {
            "GpuMemoryUsage",
            "GpuMemoryLeak",
            "GpuMemoryFragmentation",
            "AllocationTime",
            "DeallocationTime"
        };

        public const int MaxGpuMemoryValidationTimeMinutes = 12;
        public const int MaxGpuMemoryLeakValidationTimeMinutes = 8;
        public const int MaxGpuMemoryFragmentationValidationTimeMinutes = 6;
        public const int MaxGpuMemoryAllocationValidationTimeMinutes = 4;
        public const int MaxGpuMemoryDeallocationValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de shaders GPU
    /// </summary>
    public static class GpuShadersPerformance
    {
        public const int MaxGpuShadersTimeSeconds = 2.5;
        public const int MaxGpuShadersMemoryMB = 30;
        public const int MaxGpuShadersCpuPercentage = 15;
        public const int MaxGpuShadersBatteryPercentage = 1.8;
        public const int MaxGpuShadersNetworkMB = 1;

        public static readonly string[] GpuShadersTypes = {
            "AppGpuShaders",
            "AppVertexShaders",
            "AppFragmentShaders",
            "CustomGpuShaders"
        };

        public static readonly string[] GpuShadersComponents = {
            "VertexShaders",
            "FragmentShaders",
            "CustomGpuShaders"
        };

        public static readonly string[] GpuShadersValidationTypes = {
            "AppGpuShadersValidation",
            "AppVertexShadersValidation",
            "AppFragmentShadersValidation",
            "CustomGpuShadersValidation"
        };

        public static readonly string[] GpuShadersPerformanceMetrics = {
            "GpuShadersTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGpuShadersValidationTimeMinutes = 10;
        public const int MaxGpuShadersMemoryValidationTimeMinutes = 5;
        public const int MaxGpuShadersCpuValidationTimeMinutes = 6;
        public const int MaxGpuShadersBatteryValidationTimeMinutes = 4;
        public const int MaxGpuShadersNetworkValidationTimeMinutes = 3;
    }
}
