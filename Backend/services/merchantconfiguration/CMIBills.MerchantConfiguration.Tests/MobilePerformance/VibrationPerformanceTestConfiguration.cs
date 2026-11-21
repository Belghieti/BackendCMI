using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de vibration pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de vibration mobile
/// </summary>
public static class VibrationPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de vibration simple
    /// </summary>
    public static class SimpleVibrationPerformance
    {
        public const int MaxSimpleVibrationTimeSeconds = 0.5;
        public const int MaxSimpleVibrationMemoryMB = 3;
        public const int MaxSimpleVibrationCpuPercentage = 2;
        public const int MaxSimpleVibrationBatteryPercentage = 0.1;
        public const int MaxSimpleVibrationNetworkMB = 0.05;

        public static readonly string[] SimpleVibrationTypes = {
            "AppSimpleVibration",
            "AppShortVibration",
            "AppSingleVibration",
            "CustomSimpleVibration"
        };

        public static readonly string[] SimpleVibrationComponents = {
            "ShortVibration",
            "SingleVibration",
            "CustomSimpleVibration"
        };

        public static readonly string[] SimpleVibrationValidationTypes = {
            "AppSimpleVibrationValidation",
            "AppShortVibrationValidation",
            "AppSingleVibrationValidation",
            "CustomSimpleVibrationValidation"
        };

        public static readonly string[] SimpleVibrationPerformanceMetrics = {
            "SimpleVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxSimpleVibrationValidationTimeMinutes = 2;
        public const int MaxSimpleVibrationMemoryValidationTimeMinutes = 1;
        public const int MaxSimpleVibrationCpuValidationTimeMinutes = 1;
        public const int MaxSimpleVibrationBatteryValidationTimeMinutes = 1;
        public const int MaxSimpleVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration complexe
    /// </summary>
    public static class ComplexVibrationPerformance
    {
        public const int MaxComplexVibrationTimeSeconds = 1;
        public const int MaxComplexVibrationMemoryMB = 5;
        public const int MaxComplexVibrationCpuPercentage = 3;
        public const int MaxComplexVibrationBatteryPercentage = 0.2;
        public const int MaxComplexVibrationNetworkMB = 0.1;

        public static readonly string[] ComplexVibrationTypes = {
            "AppComplexVibration",
            "AppPatternVibration",
            "AppSequenceVibration",
            "CustomComplexVibration"
        };

        public static readonly string[] ComplexVibrationComponents = {
            "PatternVibration",
            "SequenceVibration",
            "CustomComplexVibration"
        };

        public static readonly string[] ComplexVibrationValidationTypes = {
            "AppComplexVibrationValidation",
            "AppPatternVibrationValidation",
            "AppSequenceVibrationValidation",
            "CustomComplexVibrationValidation"
        };

        public static readonly string[] ComplexVibrationPerformanceMetrics = {
            "ComplexVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxComplexVibrationValidationTimeMinutes = 3;
        public const int MaxComplexVibrationMemoryValidationTimeMinutes = 2;
        public const int MaxComplexVibrationCpuValidationTimeMinutes = 2;
        public const int MaxComplexVibrationBatteryValidationTimeMinutes = 1;
        public const int MaxComplexVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration personnalisée
    /// </summary>
    public static class CustomVibrationPerformance
    {
        public const int MaxCustomVibrationTimeSeconds = 1.5;
        public const int MaxCustomVibrationMemoryMB = 8;
        public const int MaxCustomVibrationCpuPercentage = 5;
        public const int MaxCustomVibrationBatteryPercentage = 0.3;
        public const int MaxCustomVibrationNetworkMB = 0.15;

        public static readonly string[] CustomVibrationTypes = {
            "AppCustomVibration",
            "AppBusinessLogicVibration",
            "AppUserInterfaceVibration",
            "CustomVibration"
        };

        public static readonly string[] CustomVibrationComponents = {
            "BusinessLogicVibration",
            "UserInterfaceVibration",
            "CustomVibration"
        };

        public static readonly string[] CustomVibrationValidationTypes = {
            "AppCustomVibrationValidation",
            "AppBusinessLogicVibrationValidation",
            "AppUserInterfaceVibrationValidation",
            "CustomVibrationValidation"
        };

        public static readonly string[] CustomVibrationPerformanceMetrics = {
            "CustomVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomVibrationValidationTimeMinutes = 4;
        public const int MaxCustomVibrationMemoryValidationTimeMinutes = 2;
        public const int MaxCustomVibrationCpuValidationTimeMinutes = 3;
        public const int MaxCustomVibrationBatteryValidationTimeMinutes = 2;
        public const int MaxCustomVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration de notification
    /// </summary>
    public static class NotificationVibrationPerformance
    {
        public const int MaxNotificationVibrationTimeSeconds = 0.8;
        public const int MaxNotificationVibrationMemoryMB = 4;
        public const int MaxNotificationVibrationCpuPercentage = 2;
        public const int MaxNotificationVibrationBatteryPercentage = 0.15;
        public const int MaxNotificationVibrationNetworkMB = 0.08;

        public static readonly string[] NotificationVibrationTypes = {
            "AppNotificationVibration",
            "AppPushNotificationVibration",
            "AppLocalNotificationVibration",
            "CustomNotificationVibration"
        };

        public static readonly string[] NotificationVibrationComponents = {
            "PushNotificationVibration",
            "LocalNotificationVibration",
            "CustomNotificationVibration"
        };

        public static readonly string[] NotificationVibrationValidationTypes = {
            "AppNotificationVibrationValidation",
            "AppPushNotificationVibrationValidation",
            "AppLocalNotificationVibrationValidation",
            "CustomNotificationVibrationValidation"
        };

        public static readonly string[] NotificationVibrationPerformanceMetrics = {
            "NotificationVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNotificationVibrationValidationTimeMinutes = 3;
        public const int MaxNotificationVibrationMemoryValidationTimeMinutes = 2;
        public const int MaxNotificationVibrationCpuValidationTimeMinutes = 2;
        public const int MaxNotificationVibrationBatteryValidationTimeMinutes = 1;
        public const int MaxNotificationVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration d'alerte
    /// </summary>
    public static class AlertVibrationPerformance
    {
        public const int MaxAlertVibrationTimeSeconds = 1.2;
        public const int MaxAlertVibrationMemoryMB = 6;
        public const int MaxAlertVibrationCpuPercentage = 4;
        public const int MaxAlertVibrationBatteryPercentage = 0.25;
        public const int MaxAlertVibrationNetworkMB = 0.12;

        public static readonly string[] AlertVibrationTypes = {
            "AppAlertVibration",
            "AppEmergencyAlertVibration",
            "AppWarningAlertVibration",
            "CustomAlertVibration"
        };

        public static readonly string[] AlertVibrationComponents = {
            "EmergencyAlertVibration",
            "WarningAlertVibration",
            "CustomAlertVibration"
        };

        public static readonly string[] AlertVibrationValidationTypes = {
            "AppAlertVibrationValidation",
            "AppEmergencyAlertVibrationValidation",
            "AppWarningAlertVibrationValidation",
            "CustomAlertVibrationValidation"
        };

        public static readonly string[] AlertVibrationPerformanceMetrics = {
            "AlertVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAlertVibrationValidationTimeMinutes = 4;
        public const int MaxAlertVibrationMemoryValidationTimeMinutes = 2;
        public const int MaxAlertVibrationCpuValidationTimeMinutes = 3;
        public const int MaxAlertVibrationBatteryValidationTimeMinutes = 2;
        public const int MaxAlertVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration de feedback
    /// </summary>
    public static class FeedbackVibrationPerformance
    {
        public const int MaxFeedbackVibrationTimeSeconds = 0.6;
        public const int MaxFeedbackVibrationMemoryMB = 3;
        public const int MaxFeedbackVibrationCpuPercentage = 2;
        public const int MaxFeedbackVibrationBatteryPercentage = 0.1;
        public const int MaxFeedbackVibrationNetworkMB = 0.05;

        public static readonly string[] FeedbackVibrationTypes = {
            "AppFeedbackVibration",
            "AppTouchFeedbackVibration",
            "AppButtonFeedbackVibration",
            "CustomFeedbackVibration"
        };

        public static readonly string[] FeedbackVibrationComponents = {
            "TouchFeedbackVibration",
            "ButtonFeedbackVibration",
            "CustomFeedbackVibration"
        };

        public static readonly string[] FeedbackVibrationValidationTypes = {
            "AppFeedbackVibrationValidation",
            "AppTouchFeedbackVibrationValidation",
            "AppButtonFeedbackVibrationValidation",
            "CustomFeedbackVibrationValidation"
        };

        public static readonly string[] FeedbackVibrationPerformanceMetrics = {
            "FeedbackVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxFeedbackVibrationValidationTimeMinutes = 2;
        public const int MaxFeedbackVibrationMemoryValidationTimeMinutes = 1;
        public const int MaxFeedbackVibrationCpuValidationTimeMinutes = 1;
        public const int MaxFeedbackVibrationBatteryValidationTimeMinutes = 1;
        public const int MaxFeedbackVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration de jeu
    /// </summary>
    public static class GameVibrationPerformance
    {
        public const int MaxGameVibrationTimeSeconds = 1.5;
        public const int MaxGameVibrationMemoryMB = 7;
        public const int MaxGameVibrationCpuPercentage = 5;
        public const int MaxGameVibrationBatteryPercentage = 0.3;
        public const int MaxGameVibrationNetworkMB = 0.15;

        public static readonly string[] GameVibrationTypes = {
            "AppGameVibration",
            "AppActionGameVibration",
            "AppEventGameVibration",
            "CustomGameVibration"
        };

        public static readonly string[] GameVibrationComponents = {
            "ActionGameVibration",
            "EventGameVibration",
            "CustomGameVibration"
        };

        public static readonly string[] GameVibrationValidationTypes = {
            "AppGameVibrationValidation",
            "AppActionGameVibrationValidation",
            "AppEventGameVibrationValidation",
            "CustomGameVibrationValidation"
        };

        public static readonly string[] GameVibrationPerformanceMetrics = {
            "GameVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxGameVibrationValidationTimeMinutes = 4;
        public const int MaxGameVibrationMemoryValidationTimeMinutes = 2;
        public const int MaxGameVibrationCpuValidationTimeMinutes = 3;
        public const int MaxGameVibrationBatteryValidationTimeMinutes = 2;
        public const int MaxGameVibrationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de vibration de système
    /// </summary>
    public static class SystemVibrationPerformance
    {
        public const int MaxSystemVibrationTimeSeconds = 0.4;
        public const int MaxSystemVibrationMemoryMB = 2;
        public const int MaxSystemVibrationCpuPercentage = 1;
        public const int MaxSystemVibrationBatteryPercentage = 0.05;
        public const int MaxSystemVibrationNetworkMB = 0.02;

        public static readonly string[] SystemVibrationTypes = {
            "AppSystemVibration",
            "AppSystemEventVibration",
            "AppSystemAlertVibration",
            "CustomSystemVibration"
        };

        public static readonly string[] SystemVibrationComponents = {
            "SystemEventVibration",
            "SystemAlertVibration",
            "CustomSystemVibration"
        };

        public static readonly string[] SystemVibrationValidationTypes = {
            "AppSystemVibrationValidation",
            "AppSystemEventVibrationValidation",
            "AppSystemAlertVibrationValidation",
            "CustomSystemVibrationValidation"
        };

        public static readonly string[] SystemVibrationPerformanceMetrics = {
            "SystemVibrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxSystemVibrationValidationTimeMinutes = 1;
        public const int MaxSystemVibrationMemoryValidationTimeMinutes = 1;
        public const int MaxSystemVibrationCpuValidationTimeMinutes = 1;
        public const int MaxSystemVibrationBatteryValidationTimeMinutes = 1;
        public const int MaxSystemVibrationNetworkValidationTimeMinutes = 1;
    }
}
