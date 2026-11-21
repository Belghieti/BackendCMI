using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de capteurs pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de capteurs mobile
/// </summary>
public static class SensorsPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile d'accéléromètre
    /// </summary>
    public static class AccelerometerPerformance
    {
        public const int MaxAccelerometerTimeSeconds = 0.5;
        public const int MaxAccelerometerMemoryMB = 5;
        public const int MaxAccelerometerCpuPercentage = 3;
        public const int MaxAccelerometerBatteryPercentage = 0.2;
        public const int MaxAccelerometerNetworkMB = 0.1;

        public static readonly string[] AccelerometerTypes = {
            "AppAccelerometer",
            "AppLinearAccelerometer",
            "AppGravityAccelerometer",
            "CustomAccelerometer"
        };

        public static readonly string[] AccelerometerComponents = {
            "LinearAccelerometer",
            "GravityAccelerometer",
            "CustomAccelerometer"
        };

        public static readonly string[] AccelerometerValidationTypes = {
            "AppAccelerometerValidation",
            "AppLinearAccelerometerValidation",
            "AppGravityAccelerometerValidation",
            "CustomAccelerometerValidation"
        };

        public static readonly string[] AccelerometerPerformanceMetrics = {
            "AccelerometerTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAccelerometerValidationTimeMinutes = 4;
        public const int MaxAccelerometerMemoryValidationTimeMinutes = 2;
        public const int MaxAccelerometerCpuValidationTimeMinutes = 2;
        public const int MaxAccelerometerBatteryValidationTimeMinutes = 1;
        public const int MaxAccelerometerNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de gyroscope
    /// </summary>
    public static class GyroscopePerformance
    {
        public const int MaxGyroscopeTimeSeconds = 0.6;
        public const int MaxGyroscopeMemoryMB = 6;
        public const int MaxGyroscopeCpuPercentage = 4;
        public const int MaxGyroscopeBatteryPercentage = 0.3;
        public const int MaxGyroscopeNetworkMB = 0.15;

        public static readonly string[] GyroscopeTypes = {
            "AppGyroscope",
            "AppRotationGyroscope",
            "AppAngularVelocityGyroscope",
            "CustomGyroscope"
        };

        public static readonly string[] GyroscopeComponents = {
            "RotationGyroscope",
            "AngularVelocityGyroscope",
            "CustomGyroscope"
        };

        public static readonly string[] GyroscopeValidationTypes = {
            "AppGyroscopeValidation",
            "AppRotationGyroscopeValidation",
            "AppAngularVelocityGyroscopeValidation",
            "CustomGyroscopeValidation"
        };

        public static readonly string[] GyroscopePerformanceMetrics = {
            "GyroscopeTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGyroscopeValidationTimeMinutes = 5;
        public const int MaxGyroscopeMemoryValidationTimeMinutes = 2;
        public const int MaxGyroscopeCpuValidationTimeMinutes = 3;
        public const int MaxGyroscopeBatteryValidationTimeMinutes = 2;
        public const int MaxGyroscopeNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de magnétomètre
    /// </summary>
    public static class MagnetometerPerformance
    {
        public const int MaxMagnetometerTimeSeconds = 0.7;
        public const int MaxMagnetometerMemoryMB = 7;
        public const int MaxMagnetometerCpuPercentage = 5;
        public const int MaxMagnetometerBatteryPercentage = 0.4;
        public const int MaxMagnetometerNetworkMB = 0.2;

        public static readonly string[] MagnetometerTypes = {
            "AppMagnetometer",
            "AppCompassMagnetometer",
            "AppMagneticFieldMagnetometer",
            "CustomMagnetometer"
        };

        public static readonly string[] MagnetometerComponents = {
            "CompassMagnetometer",
            "MagneticFieldMagnetometer",
            "CustomMagnetometer"
        };

        public static readonly string[] MagnetometerValidationTypes = {
            "AppMagnetometerValidation",
            "AppCompassMagnetometerValidation",
            "AppMagneticFieldMagnetometerValidation",
            "CustomMagnetometerValidation"
        };

        public static readonly string[] MagnetometerPerformanceMetrics = {
            "MagnetometerTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxMagnetometerValidationTimeMinutes = 6;
        public const int MaxMagnetometerMemoryValidationTimeMinutes = 3;
        public const int MaxMagnetometerCpuValidationTimeMinutes = 3;
        public const int MaxMagnetometerBatteryValidationTimeMinutes = 2;
        public const int MaxMagnetometerNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capteur de proximité
    /// </summary>
    public static class ProximitySensorPerformance
    {
        public const int MaxProximitySensorTimeSeconds = 0.3;
        public const int MaxProximitySensorMemoryMB = 3;
        public const int MaxProximitySensorCpuPercentage = 2;
        public const int MaxProximitySensorBatteryPercentage = 0.1;
        public const int MaxProximitySensorNetworkMB = 0.05;

        public static readonly string[] ProximitySensorTypes = {
            "AppProximitySensor",
            "AppInfraredProximitySensor",
            "AppUltrasonicProximitySensor",
            "CustomProximitySensor"
        };

        public static readonly string[] ProximitySensorComponents = {
            "InfraredProximitySensor",
            "UltrasonicProximitySensor",
            "CustomProximitySensor"
        };

        public static readonly string[] ProximitySensorValidationTypes = {
            "AppProximitySensorValidation",
            "AppInfraredProximitySensorValidation",
            "AppUltrasonicProximitySensorValidation",
            "CustomProximitySensorValidation"
        };

        public static readonly string[] ProximitySensorPerformanceMetrics = {
            "ProximitySensorTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxProximitySensorValidationTimeMinutes = 3;
        public const int MaxProximitySensorMemoryValidationTimeMinutes = 1;
        public const int MaxProximitySensorCpuValidationTimeMinutes = 1;
        public const int MaxProximitySensorBatteryValidationTimeMinutes = 1;
        public const int MaxProximitySensorNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capteur de lumière
    /// </summary>
    public static class LightSensorPerformance
    {
        public const int MaxLightSensorTimeSeconds = 0.4;
        public const int MaxLightSensorMemoryMB = 4;
        public const int MaxLightSensorCpuPercentage = 2;
        public const int MaxLightSensorBatteryPercentage = 0.15;
        public const int MaxLightSensorNetworkMB = 0.08;

        public static readonly string[] LightSensorTypes = {
            "AppLightSensor",
            "AppAmbientLightSensor",
            "AppBrightnessLightSensor",
            "CustomLightSensor"
        };

        public static readonly string[] LightSensorComponents = {
            "AmbientLightSensor",
            "BrightnessLightSensor",
            "CustomLightSensor"
        };

        public static readonly string[] LightSensorValidationTypes = {
            "AppLightSensorValidation",
            "AppAmbientLightSensorValidation",
            "AppBrightnessLightSensorValidation",
            "CustomLightSensorValidation"
        };

        public static readonly string[] LightSensorPerformanceMetrics = {
            "LightSensorTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxLightSensorValidationTimeMinutes = 3;
        public const int MaxLightSensorMemoryValidationTimeMinutes = 2;
        public const int MaxLightSensorCpuValidationTimeMinutes = 2;
        public const int MaxLightSensorBatteryValidationTimeMinutes = 1;
        public const int MaxLightSensorNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capteur de pression
    /// </summary>
    public static class PressureSensorPerformance
    {
        public const int MaxPressureSensorTimeSeconds = 0.8;
        public const int MaxPressureSensorMemoryMB = 8;
        public const int MaxPressureSensorCpuPercentage = 6;
        public const int MaxPressureSensorBatteryPercentage = 0.5;
        public const int MaxPressureSensorNetworkMB = 0.25;

        public static readonly string[] PressureSensorTypes = {
            "AppPressureSensor",
            "AppBarometricPressureSensor",
            "AppAtmosphericPressureSensor",
            "CustomPressureSensor"
        };

        public static readonly string[] PressureSensorComponents = {
            "BarometricPressureSensor",
            "AtmosphericPressureSensor",
            "CustomPressureSensor"
        };

        public static readonly string[] PressureSensorValidationTypes = {
            "AppPressureSensorValidation",
            "AppBarometricPressureSensorValidation",
            "AppAtmosphericPressureSensorValidation",
            "CustomPressureSensorValidation"
        };

        public static readonly string[] PressureSensorPerformanceMetrics = {
            "PressureSensorTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxPressureSensorValidationTimeMinutes = 7;
        public const int MaxPressureSensorMemoryValidationTimeMinutes = 3;
        public const int MaxPressureSensorCpuValidationTimeMinutes = 4;
        public const int MaxPressureSensorBatteryValidationTimeMinutes = 3;
        public const int MaxPressureSensorNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capteur de température
    /// </summary>
    public static class TemperatureSensorPerformance
    {
        public const int MaxTemperatureSensorTimeSeconds = 0.6;
        public const int MaxTemperatureSensorMemoryMB = 6;
        public const int MaxTemperatureSensorCpuPercentage = 4;
        public const int MaxTemperatureSensorBatteryPercentage = 0.3;
        public const int MaxTemperatureSensorNetworkMB = 0.15;

        public static readonly string[] TemperatureSensorTypes = {
            "AppTemperatureSensor",
            "AppAmbientTemperatureSensor",
            "AppDeviceTemperatureSensor",
            "CustomTemperatureSensor"
        };

        public static readonly string[] TemperatureSensorComponents = {
            "AmbientTemperatureSensor",
            "DeviceTemperatureSensor",
            "CustomTemperatureSensor"
        };

        public static readonly string[] TemperatureSensorValidationTypes = {
            "AppTemperatureSensorValidation",
            "AppAmbientTemperatureSensorValidation",
            "AppDeviceTemperatureSensorValidation",
            "CustomTemperatureSensorValidation"
        };

        public static readonly string[] TemperatureSensorPerformanceMetrics = {
            "TemperatureSensorTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxTemperatureSensorValidationTimeMinutes = 5;
        public const int MaxTemperatureSensorMemoryValidationTimeMinutes = 2;
        public const int MaxTemperatureSensorCpuValidationTimeMinutes = 3;
        public const int MaxTemperatureSensorBatteryValidationTimeMinutes = 2;
        public const int MaxTemperatureSensorNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capteur d'humidité
    /// </summary>
    public static class HumiditySensorPerformance
    {
        public const int MaxHumiditySensorTimeSeconds = 0.7;
        public const int MaxHumiditySensorMemoryMB = 7;
        public const int MaxHumiditySensorCpuPercentage = 5;
        public const int MaxHumiditySensorBatteryPercentage = 0.4;
        public const int MaxHumiditySensorNetworkMB = 0.2;

        public static readonly string[] HumiditySensorTypes = {
            "AppHumiditySensor",
            "AppRelativeHumiditySensor",
            "AppAbsoluteHumiditySensor",
            "CustomHumiditySensor"
        };

        public static readonly string[] HumiditySensorComponents = {
            "RelativeHumiditySensor",
            "AbsoluteHumiditySensor",
            "CustomHumiditySensor"
        };

        public static readonly string[] HumiditySensorValidationTypes = {
            "AppHumiditySensorValidation",
            "AppRelativeHumiditySensorValidation",
            "AppAbsoluteHumiditySensorValidation",
            "CustomHumiditySensorValidation"
        };

        public static readonly string[] HumiditySensorPerformanceMetrics = {
            "HumiditySensorTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxHumiditySensorValidationTimeMinutes = 6;
        public const int MaxHumiditySensorMemoryValidationTimeMinutes = 3;
        public const int MaxHumiditySensorCpuValidationTimeMinutes = 3;
        public const int MaxHumiditySensorBatteryValidationTimeMinutes = 2;
        public const int MaxHumiditySensorNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de capteurs personnalisés
    /// </summary>
    public static class CustomSensorsPerformance
    {
        public const int MaxCustomSensorsTimeSeconds = 1;
        public const int MaxCustomSensorsMemoryMB = 10;
        public const int MaxCustomSensorsCpuPercentage = 8;
        public const int MaxCustomSensorsBatteryPercentage = 0.6;
        public const int MaxCustomSensorsNetworkMB = 0.3;

        public static readonly string[] CustomSensorsTypes = {
            "AppCustomSensors",
            "AppBusinessLogicSensors",
            "AppUserInterfaceSensors",
            "CustomSensors"
        };

        public static readonly string[] CustomSensorsComponents = {
            "BusinessLogicSensors",
            "UserInterfaceSensors",
            "CustomSensors"
        };

        public static readonly string[] CustomSensorsValidationTypes = {
            "AppCustomSensorsValidation",
            "AppBusinessLogicSensorsValidation",
            "AppUserInterfaceSensorsValidation",
            "CustomSensorsValidation"
        };

        public static readonly string[] CustomSensorsPerformanceMetrics = {
            "CustomSensorsTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomSensorsValidationTimeMinutes = 8;
        public const int MaxCustomSensorsMemoryValidationTimeMinutes = 4;
        public const int MaxCustomSensorsCpuValidationTimeMinutes = 5;
        public const int MaxCustomSensorsBatteryValidationTimeMinutes = 3;
        public const int MaxCustomSensorsNetworkValidationTimeMinutes = 2;
    }
}
