using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de mémoire pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de mémoire mobile
/// </summary>
public static class MemoryPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de mémoire de tas
    /// </summary>
    public static class HeapMemoryPerformance
    {
        public const int MaxHeapMemoryUsageMB = 80;
        public const int MaxHeapMemoryLeakMB = 3;
        public const int MaxHeapMemoryFragmentationPercentage = 8;
        public const int MaxHeapMemoryGarbageCollectionTimeSeconds = 1.5;
        public const int MaxHeapMemoryAllocationTimeSeconds = 0.8;

        public static readonly string[] HeapMemoryTypes = {
            "AppHeapMemory",
            "AppManagedHeapMemory",
            "AppUnmanagedHeapMemory",
            "CustomHeapMemory"
        };

        public static readonly string[] HeapMemoryComponents = {
            "HeapMemoryAllocation",
            "HeapMemoryDeallocation",
            "HeapMemoryGarbageCollection",
            "Custom"
        };

        public static readonly string[] HeapMemoryValidationTypes = {
            "AppHeapMemoryValidation",
            "AppManagedHeapMemoryValidation",
            "AppUnmanagedHeapMemoryValidation",
            "CustomHeapMemoryValidation"
        };

        public static readonly string[] HeapMemoryPerformanceMetrics = {
            "HeapMemoryUsage",
            "HeapMemoryLeak",
            "HeapMemoryFragmentation",
            "GarbageCollectionTime",
            "AllocationTime"
        };

        public const int MaxHeapMemoryValidationTimeMinutes = 12;
        public const int MaxHeapMemoryLeakValidationTimeMinutes = 8;
        public const int MaxHeapMemoryFragmentationValidationTimeMinutes = 6;
        public const int MaxHeapMemoryGarbageCollectionValidationTimeMinutes = 4;
        public const int MaxHeapMemoryAllocationValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mémoire de pile
    /// </summary>
    public static class StackMemoryPerformance
    {
        public const int MaxStackMemoryUsageMB = 20;
        public const int MaxStackMemoryLeakMB = 1;
        public const int MaxStackMemoryFragmentationPercentage = 5;
        public const int MaxStackMemoryGarbageCollectionTimeSeconds = 0.5;
        public const int MaxStackMemoryAllocationTimeSeconds = 0.3;

        public static readonly string[] StackMemoryTypes = {
            "AppStackMemory",
            "AppCallStackMemory",
            "AppLocalStackMemory",
            "CustomStackMemory"
        };

        public static readonly string[] StackMemoryComponents = {
            "StackMemoryAllocation",
            "StackMemoryDeallocation",
            "StackMemoryGarbageCollection",
            "Custom"
        };

        public static readonly string[] StackMemoryValidationTypes = {
            "AppStackMemoryValidation",
            "AppCallStackMemoryValidation",
            "AppLocalStackMemoryValidation",
            "CustomStackMemoryValidation"
        };

        public static readonly string[] StackMemoryPerformanceMetrics = {
            "StackMemoryUsage",
            "StackMemoryLeak",
            "StackMemoryFragmentation",
            "GarbageCollectionTime",
            "AllocationTime"
        };

        public const int MaxStackMemoryValidationTimeMinutes = 8;
        public const int MaxStackMemoryLeakValidationTimeMinutes = 5;
        public const int MaxStackMemoryFragmentationValidationTimeMinutes = 4;
        public const int MaxStackMemoryGarbageCollectionValidationTimeMinutes = 3;
        public const int MaxStackMemoryAllocationValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mémoire native
    /// </summary>
    public static class NativeMemoryPerformance
    {
        public const int MaxNativeMemoryUsageMB = 60;
        public const int MaxNativeMemoryLeakMB = 2;
        public const int MaxNativeMemoryFragmentationPercentage = 6;
        public const int MaxNativeMemoryGarbageCollectionTimeSeconds = 1;
        public const int MaxNativeMemoryAllocationTimeSeconds = 0.6;

        public static readonly string[] NativeMemoryTypes = {
            "AppNativeMemory",
            "AppPlatformNativeMemory",
            "AppThirdPartyNativeMemory",
            "CustomNativeMemory"
        };

        public static readonly string[] NativeMemoryComponents = {
            "NativeMemoryAllocation",
            "NativeMemoryDeallocation",
            "NativeMemoryGarbageCollection",
            "Custom"
        };

        public static readonly string[] NativeMemoryValidationTypes = {
            "AppNativeMemoryValidation",
            "AppPlatformNativeMemoryValidation",
            "AppThirdPartyNativeMemoryValidation",
            "CustomNativeMemoryValidation"
        };

        public static readonly string[] NativeMemoryPerformanceMetrics = {
            "NativeMemoryUsage",
            "NativeMemoryLeak",
            "NativeMemoryFragmentation",
            "GarbageCollectionTime",
            "AllocationTime"
        };

        public const int MaxNativeMemoryValidationTimeMinutes = 10;
        public const int MaxNativeMemoryLeakValidationTimeMinutes = 6;
        public const int MaxNativeMemoryFragmentationValidationTimeMinutes = 5;
        public const int MaxNativeMemoryGarbageCollectionValidationTimeMinutes = 3;
        public const int MaxNativeMemoryAllocationValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mémoire personnalisée
    /// </summary>
    public static class CustomMemoryPerformance
    {
        public const int MaxCustomMemoryUsageMB = 100;
        public const int MaxCustomMemoryLeakMB = 5;
        public const int MaxCustomMemoryFragmentationPercentage = 10;
        public const int MaxCustomMemoryGarbageCollectionTimeSeconds = 2;
        public const int MaxCustomMemoryAllocationTimeSeconds = 1;

        public static readonly string[] CustomMemoryTypes = {
            "AppCustomMemory",
            "AppBusinessLogicMemory",
            "AppUserInterfaceMemory",
            "CustomMemory"
        };

        public static readonly string[] CustomMemoryComponents = {
            "CustomMemoryAllocation",
            "CustomMemoryDeallocation",
            "CustomMemoryGarbageCollection",
            "Custom"
        };

        public static readonly string[] CustomMemoryValidationTypes = {
            "AppCustomMemoryValidation",
            "AppBusinessLogicMemoryValidation",
            "AppUserInterfaceMemoryValidation",
            "CustomMemoryValidation"
        };

        public static readonly string[] CustomMemoryPerformanceMetrics = {
            "CustomMemoryUsage",
            "CustomMemoryLeak",
            "CustomMemoryFragmentation",
            "GarbageCollectionTime",
            "AllocationTime"
        };

        public const int MaxCustomMemoryValidationTimeMinutes = 15;
        public const int MaxCustomMemoryLeakValidationTimeMinutes = 10;
        public const int MaxCustomMemoryFragmentationValidationTimeMinutes = 8;
        public const int MaxCustomMemoryGarbageCollectionValidationTimeMinutes = 6;
        public const int MaxCustomMemoryAllocationValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'allocation de mémoire
    /// </summary>
    public static class MemoryAllocationPerformance
    {
        public const int MaxMemoryAllocationTimeSeconds = 1;
        public const int MaxMemoryAllocationMemoryMB = 50;
        public const int MaxMemoryAllocationCpuPercentage = 15;
        public const int MaxMemoryAllocationBatteryPercentage = 0.8;
        public const int MaxMemoryAllocationNetworkMB = 2;

        public static readonly string[] MemoryAllocationTypes = {
            "AppMemoryAllocation",
            "AppDynamicMemoryAllocation",
            "AppStaticMemoryAllocation",
            "CustomMemoryAllocation"
        };

        public static readonly string[] MemoryAllocationComponents = {
            "DynamicMemoryAllocation",
            "StaticMemoryAllocation",
            "CustomMemoryAllocation"
        };

        public static readonly string[] MemoryAllocationValidationTypes = {
            "AppMemoryAllocationValidation",
            "AppDynamicMemoryAllocationValidation",
            "AppStaticMemoryAllocationValidation",
            "CustomMemoryAllocationValidation"
        };

        public static readonly string[] MemoryAllocationPerformanceMetrics = {
            "MemoryAllocationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMemoryAllocationValidationTimeMinutes = 8;
        public const int MaxMemoryAllocationMemoryValidationTimeMinutes = 4;
        public const int MaxMemoryAllocationCpuValidationTimeMinutes = 5;
        public const int MaxMemoryAllocationBatteryValidationTimeMinutes = 3;
        public const int MaxMemoryAllocationNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de désallocation de mémoire
    /// </summary>
    public static class MemoryDeallocationPerformance
    {
        public const int MaxMemoryDeallocationTimeSeconds = 0.8;
        public const int MaxMemoryDeallocationMemoryMB = 40;
        public const int MaxMemoryDeallocationCpuPercentage = 12;
        public const int MaxMemoryDeallocationBatteryPercentage = 0.6;
        public const int MaxMemoryDeallocationNetworkMB = 1.5;

        public static readonly string[] MemoryDeallocationTypes = {
            "AppMemoryDeallocation",
            "AppAutomaticMemoryDeallocation",
            "AppManualMemoryDeallocation",
            "CustomMemoryDeallocation"
        };

        public static readonly string[] MemoryDeallocationComponents = {
            "AutomaticMemoryDeallocation",
            "ManualMemoryDeallocation",
            "CustomMemoryDeallocation"
        };

        public static readonly string[] MemoryDeallocationValidationTypes = {
            "AppMemoryDeallocationValidation",
            "AppAutomaticMemoryDeallocationValidation",
            "AppManualMemoryDeallocationValidation",
            "CustomMemoryDeallocationValidation"
        };

        public static readonly string[] MemoryDeallocationPerformanceMetrics = {
            "MemoryDeallocationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMemoryDeallocationValidationTimeMinutes = 6;
        public const int MaxMemoryDeallocationMemoryValidationTimeMinutes = 3;
        public const int MaxMemoryDeallocationCpuValidationTimeMinutes = 4;
        public const int MaxMemoryDeallocationBatteryValidationTimeMinutes = 2;
        public const int MaxMemoryDeallocationNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de garbage collection
    /// </summary>
    public static class GarbageCollectionPerformance
    {
        public const int MaxGarbageCollectionTimeSeconds = 2;
        public const int MaxGarbageCollectionMemoryMB = 30;
        public const int MaxGarbageCollectionCpuPercentage = 20;
        public const int MaxGarbageCollectionBatteryPercentage = 1;
        public const int MaxGarbageCollectionNetworkMB = 1;

        public static readonly string[] GarbageCollectionTypes = {
            "AppGarbageCollection",
            "AppAutomaticGarbageCollection",
            "AppManualGarbageCollection",
            "CustomGarbageCollection"
        };

        public static readonly string[] GarbageCollectionComponents = {
            "AutomaticGarbageCollection",
            "ManualGarbageCollection",
            "CustomGarbageCollection"
        };

        public static readonly string[] GarbageCollectionValidationTypes = {
            "AppGarbageCollectionValidation",
            "AppAutomaticGarbageCollectionValidation",
            "AppManualGarbageCollectionValidation",
            "CustomGarbageCollectionValidation"
        };

        public static readonly string[] GarbageCollectionPerformanceMetrics = {
            "GarbageCollectionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGarbageCollectionValidationTimeMinutes = 10;
        public const int MaxGarbageCollectionMemoryValidationTimeMinutes = 5;
        public const int MaxGarbageCollectionCpuValidationTimeMinutes = 6;
        public const int MaxGarbageCollectionBatteryValidationTimeMinutes = 4;
        public const int MaxGarbageCollectionNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de fuites de mémoire
    /// </summary>
    public static class MemoryLeakPerformance
    {
        public const int MaxMemoryLeakMB = 5;
        public const int MaxMemoryLeakDetectionTimeSeconds = 10;
        public const int MaxMemoryLeakMemoryMB = 25;
        public const int MaxMemoryLeakCpuPercentage = 10;
        public const int MaxMemoryLeakBatteryPercentage = 0.5;

        public static readonly string[] MemoryLeakTypes = {
            "AppMemoryLeak",
            "AppResourceMemoryLeak",
            "AppEventMemoryLeak",
            "CustomMemoryLeak"
        };

        public static readonly string[] MemoryLeakComponents = {
            "ResourceMemoryLeak",
            "EventMemoryLeak",
            "CustomMemoryLeak"
        };

        public static readonly string[] MemoryLeakValidationTypes = {
            "AppMemoryLeakValidation",
            "AppResourceMemoryLeakValidation",
            "AppEventMemoryLeakValidation",
            "CustomMemoryLeakValidation"
        };

        public static readonly string[] MemoryLeakPerformanceMetrics = {
            "MemoryLeakSize",
            "MemoryLeakDetectionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage"
        };

        public const int MaxMemoryLeakValidationTimeMinutes = 12;
        public const int MaxMemoryLeakDetectionValidationTimeMinutes = 8;
        public const int MaxMemoryLeakMemoryValidationTimeMinutes = 6;
        public const int MaxMemoryLeakCpuValidationTimeMinutes = 5;
        public const int MaxMemoryLeakBatteryValidationTimeMinutes = 3;
    }
}
