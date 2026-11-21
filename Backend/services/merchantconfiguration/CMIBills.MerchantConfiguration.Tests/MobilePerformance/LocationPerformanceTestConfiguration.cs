using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de localisation pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de localisation mobile
/// </summary>
public static class LocationPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de GPS
    /// </summary>
    public static class GpsPerformance
    {
        public const int MaxGpsTimeSeconds = 3;
        public const int MaxGpsMemoryMB = 15;
        public const int MaxGpsCpuPercentage = 10;
        public const int MaxGpsBatteryPercentage = 1.5;
        public const int MaxGpsNetworkMB = 1;

        public static readonly string[] GpsTypes = {
            "AppGps",
            "AppHighAccuracyGps",
            "AppLowPowerGps",
            "CustomGps"
        };

        public static readonly string[] GpsComponents = {
            "HighAccuracyGps",
            "LowPowerGps",
            "CustomGps"
        };

        public static readonly string[] GpsValidationTypes = {
            "AppGpsValidation",
            "AppHighAccuracyGpsValidation",
            "AppLowPowerGpsValidation",
            "CustomGpsValidation"
        };

        public static readonly string[] GpsPerformanceMetrics = {
            "GpsTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGpsValidationTimeMinutes = 10;
        public const int MaxGpsMemoryValidationTimeMinutes = 5;
        public const int MaxGpsCpuValidationTimeMinutes = 6;
        public const int MaxGpsBatteryValidationTimeMinutes = 4;
        public const int MaxGpsNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de réseau de localisation
    /// </summary>
    public static class NetworkLocationPerformance
    {
        public const int MaxNetworkLocationTimeSeconds = 2;
        public const int MaxNetworkLocationMemoryMB = 10;
        public const int MaxNetworkLocationCpuPercentage = 8;
        public const int MaxNetworkLocationBatteryPercentage = 1;
        public const int MaxNetworkLocationNetworkMB = 2;

        public static readonly string[] NetworkLocationTypes = {
            "AppNetworkLocation",
            "AppCellTowerLocation",
            "AppWiFiLocation",
            "CustomNetworkLocation"
        };

        public static readonly string[] NetworkLocationComponents = {
            "CellTowerLocation",
            "WiFiLocation",
            "CustomNetworkLocation"
        };

        public static readonly string[] NetworkLocationValidationTypes = {
            "AppNetworkLocationValidation",
            "AppCellTowerLocationValidation",
            "AppWiFiLocationValidation",
            "CustomNetworkLocationValidation"
        };

        public static readonly string[] NetworkLocationPerformanceMetrics = {
            "NetworkLocationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkLocationValidationTimeMinutes = 8;
        public const int MaxNetworkLocationMemoryValidationTimeMinutes = 4;
        public const int MaxNetworkLocationCpuValidationTimeMinutes = 5;
        public const int MaxNetworkLocationBatteryValidationTimeMinutes = 3;
        public const int MaxNetworkLocationNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de localisation passive
    /// </summary>
    public static class PassiveLocationPerformance
    {
        public const int MaxPassiveLocationTimeSeconds = 1;
        public const int MaxPassiveLocationMemoryMB = 8;
        public const int MaxPassiveLocationCpuPercentage = 5;
        public const int MaxPassiveLocationBatteryPercentage = 0.5;
        public const int MaxPassiveLocationNetworkMB = 0.5;

        public static readonly string[] PassiveLocationTypes = {
            "AppPassiveLocation",
            "AppBackgroundLocation",
            "AppCachedLocation",
            "CustomPassiveLocation"
        };

        public static readonly string[] PassiveLocationComponents = {
            "BackgroundLocation",
            "CachedLocation",
            "CustomPassiveLocation"
        };

        public static readonly string[] PassiveLocationValidationTypes = {
            "AppPassiveLocationValidation",
            "AppBackgroundLocationValidation",
            "AppCachedLocationValidation",
            "CustomPassiveLocationValidation"
        };

        public static readonly string[] PassiveLocationPerformanceMetrics = {
            "PassiveLocationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxPassiveLocationValidationTimeMinutes = 6;
        public const int MaxPassiveLocationMemoryValidationTimeMinutes = 3;
        public const int MaxPassiveLocationCpuValidationTimeMinutes = 3;
        public const int MaxPassiveLocationBatteryValidationTimeMinutes = 2;
        public const int MaxPassiveLocationNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de localisation personnalisée
    /// </summary>
    public static class CustomLocationPerformance
    {
        public const int MaxCustomLocationTimeSeconds = 2.5;
        public const int MaxCustomLocationMemoryMB = 12;
        public const int MaxCustomLocationCpuPercentage = 9;
        public const int MaxCustomLocationBatteryPercentage = 1.2;
        public const int MaxCustomLocationNetworkMB = 1.5;

        public static readonly string[] CustomLocationTypes = {
            "AppCustomLocation",
            "AppBusinessLogicLocation",
            "AppUserInterfaceLocation",
            "CustomLocation"
        };

        public static readonly string[] CustomLocationComponents = {
            "BusinessLogicLocation",
            "UserInterfaceLocation",
            "CustomLocation"
        };

        public static readonly string[] CustomLocationValidationTypes = {
            "AppCustomLocationValidation",
            "AppBusinessLogicLocationValidation",
            "AppUserInterfaceLocationValidation",
            "CustomLocationValidation"
        };

        public static readonly string[] CustomLocationPerformanceMetrics = {
            "CustomLocationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomLocationValidationTimeMinutes = 9;
        public const int MaxCustomLocationMemoryValidationTimeMinutes = 4;
        public const int MaxCustomLocationCpuValidationTimeMinutes = 5;
        public const int MaxCustomLocationBatteryValidationTimeMinutes = 3;
        public const int MaxCustomLocationNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de précision de localisation
    /// </summary>
    public static class LocationAccuracyPerformance
    {
        public const int MaxLocationAccuracyMeters = 10;
        public const int MaxLocationAccuracyTimeSeconds = 1.5;
        public const int MaxLocationAccuracyMemoryMB = 8;
        public const int MaxLocationAccuracyCpuPercentage = 6;
        public const int MaxLocationAccuracyBatteryPercentage = 0.8;

        public static readonly string[] LocationAccuracyTypes = {
            "AppLocationAccuracy",
            "AppHighAccuracyLocation",
            "AppMediumAccuracyLocation",
            "CustomLocationAccuracy"
        };

        public static readonly string[] LocationAccuracyComponents = {
            "HighAccuracyLocation",
            "MediumAccuracyLocation",
            "CustomLocationAccuracy"
        };

        public static readonly string[] LocationAccuracyValidationTypes = {
            "AppLocationAccuracyValidation",
            "AppHighAccuracyLocationValidation",
            "AppMediumAccuracyLocationValidation",
            "CustomLocationAccuracyValidation"
        };

        public static readonly string[] LocationAccuracyPerformanceMetrics = {
            "LocationAccuracy",
            "LocationAccuracyTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage"
        };

        public const int MaxLocationAccuracyValidationTimeMinutes = 7;
        public const int MaxLocationAccuracyTimeValidationTimeMinutes = 4;
        public const int MaxLocationAccuracyMemoryValidationTimeMinutes = 3;
        public const int MaxLocationAccuracyCpuValidationTimeMinutes = 3;
        public const int MaxLocationAccuracyBatteryValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de mise à jour de localisation
    /// </summary>
    public static class LocationUpdatePerformance
    {
        public const int MaxLocationUpdateTimeSeconds = 2;
        public const int MaxLocationUpdateMemoryMB = 10;
        public const int MaxLocationUpdateCpuPercentage = 7;
        public const int MaxLocationUpdateBatteryPercentage = 1;
        public const int MaxLocationUpdateNetworkMB = 1.2;

        public static readonly string[] LocationUpdateTypes = {
            "AppLocationUpdate",
            "AppPeriodicLocationUpdate",
            "AppOnDemandLocationUpdate",
            "CustomLocationUpdate"
        };

        public static readonly string[] LocationUpdateComponents = {
            "PeriodicLocationUpdate",
            "OnDemandLocationUpdate",
            "CustomLocationUpdate"
        };

        public static readonly string[] LocationUpdateValidationTypes = {
            "AppLocationUpdateValidation",
            "AppPeriodicLocationUpdateValidation",
            "AppOnDemandLocationUpdateValidation",
            "CustomLocationUpdateValidation"
        };

        public static readonly string[] LocationUpdatePerformanceMetrics = {
            "LocationUpdateTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxLocationUpdateValidationTimeMinutes = 8;
        public const int MaxLocationUpdateMemoryValidationTimeMinutes = 4;
        public const int MaxLocationUpdateCpuValidationTimeMinutes = 4;
        public const int MaxLocationUpdateBatteryValidationTimeMinutes = 3;
        public const int MaxLocationUpdateNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de géofencing
    /// </summary>
    public static class GeofencingPerformance
    {
        public const int MaxGeofencingTimeSeconds = 1.5;
        public const int MaxGeofencingMemoryMB = 12;
        public const int MaxGeofencingCpuPercentage = 8;
        public const int MaxGeofencingBatteryPercentage = 0.8;
        public const int MaxGeofencingNetworkMB = 0.8;

        public static readonly string[] GeofencingTypes = {
            "AppGeofencing",
            "AppCircularGeofencing",
            "AppPolygonGeofencing",
            "CustomGeofencing"
        };

        public static readonly string[] GeofencingComponents = {
            "CircularGeofencing",
            "PolygonGeofencing",
            "CustomGeofencing"
        };

        public static readonly string[] GeofencingValidationTypes = {
            "AppGeofencingValidation",
            "AppCircularGeofencingValidation",
            "AppPolygonGeofencingValidation",
            "CustomGeofencingValidation"
        };

        public static readonly string[] GeofencingPerformanceMetrics = {
            "GeofencingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGeofencingValidationTimeMinutes = 7;
        public const int MaxGeofencingMemoryValidationTimeMinutes = 4;
        public const int MaxGeofencingCpuValidationTimeMinutes = 4;
        public const int MaxGeofencingBatteryValidationTimeMinutes = 3;
        public const int MaxGeofencingNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de suivi de localisation
    /// </summary>
    public static class LocationTrackingPerformance
    {
        public const int MaxLocationTrackingTimeSeconds = 2.5;
        public const int MaxLocationTrackingMemoryMB = 15;
        public const int MaxLocationTrackingCpuPercentage = 10;
        public const int MaxLocationTrackingBatteryPercentage = 1.2;
        public const int MaxLocationTrackingNetworkMB = 1.5;

        public static readonly string[] LocationTrackingTypes = {
            "AppLocationTracking",
            "AppContinuousLocationTracking",
            "AppPeriodicLocationTracking",
            "CustomLocationTracking"
        };

        public static readonly string[] LocationTrackingComponents = {
            "ContinuousLocationTracking",
            "PeriodicLocationTracking",
            "CustomLocationTracking"
        };

        public static readonly string[] LocationTrackingValidationTypes = {
            "AppLocationTrackingValidation",
            "AppContinuousLocationTrackingValidation",
            "AppPeriodicLocationTrackingValidation",
            "CustomLocationTrackingValidation"
        };

        public static readonly string[] LocationTrackingPerformanceMetrics = {
            "LocationTrackingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxLocationTrackingValidationTimeMinutes = 10;
        public const int MaxLocationTrackingMemoryValidationTimeMinutes = 5;
        public const int MaxLocationTrackingCpuValidationTimeMinutes = 6;
        public const int MaxLocationTrackingBatteryValidationTimeMinutes = 4;
        public const int MaxLocationTrackingNetworkValidationTimeMinutes = 3;
    }
}
