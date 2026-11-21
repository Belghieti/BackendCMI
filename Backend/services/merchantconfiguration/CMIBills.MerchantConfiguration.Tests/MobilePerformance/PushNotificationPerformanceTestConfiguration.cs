using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de notifications push pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de notifications push mobile
/// </summary>
public static class PushNotificationPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de notifications push textuelles
    /// </summary>
    public static class TextNotificationPerformance
    {
        public const int MaxTextNotificationTimeSeconds = 1;
        public const int MaxTextNotificationMemoryMB = 8;
        public const int MaxTextNotificationCpuPercentage = 5;
        public const int MaxTextNotificationBatteryPercentage = 0.3;
        public const int MaxTextNotificationNetworkMB = 0.5;

        public static readonly string[] TextNotificationTypes = {
            "AppTextNotification",
            "AppSimpleTextNotification",
            "AppRichTextNotification",
            "CustomTextNotification"
        };

        public static readonly string[] TextNotificationComponents = {
            "NotificationDelivery",
            "NotificationDisplay",
            "NotificationAction",
            "Custom"
        };

        public static readonly string[] TextNotificationValidationTypes = {
            "AppTextNotificationValidation",
            "AppSimpleTextNotificationValidation",
            "AppRichTextNotificationValidation",
            "CustomTextNotificationValidation"
        };

        public static readonly string[] TextNotificationPerformanceMetrics = {
            "TextNotificationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxTextNotificationValidationTimeMinutes = 6;
        public const int MaxTextNotificationMemoryValidationTimeMinutes = 3;
        public const int MaxTextNotificationCpuValidationTimeMinutes = 4;
        public const int MaxTextNotificationBatteryValidationTimeMinutes = 2;
        public const int MaxTextNotificationNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de notifications push avec images
    /// </summary>
    public static class ImageNotificationPerformance
    {
        public const int MaxImageNotificationTimeSeconds = 2;
        public const int MaxImageNotificationMemoryMB = 15;
        public const int MaxImageNotificationCpuPercentage = 8;
        public const int MaxImageNotificationBatteryPercentage = 0.5;
        public const int MaxImageNotificationNetworkMB = 1;

        public static readonly string[] ImageNotificationTypes = {
            "AppImageNotification",
            "AppThumbnailNotification",
            "AppFullImageNotification",
            "CustomImageNotification"
        };

        public static readonly string[] ImageNotificationComponents = {
            "ImageDownload",
            "ImageDisplay",
            "ImageProcessing",
            "Custom"
        };

        public static readonly string[] ImageNotificationValidationTypes = {
            "AppImageNotificationValidation",
            "AppThumbnailNotificationValidation",
            "AppFullImageNotificationValidation",
            "CustomImageNotificationValidation"
        };

        public static readonly string[] ImageNotificationPerformanceMetrics = {
            "ImageNotificationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxImageNotificationValidationTimeMinutes = 8;
        public const int MaxImageNotificationMemoryValidationTimeMinutes = 4;
        public const int MaxImageNotificationCpuValidationTimeMinutes = 5;
        public const int MaxImageNotificationBatteryValidationTimeMinutes = 3;
        public const int MaxImageNotificationNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de notifications push avec actions
    /// </summary>
    public static class ActionNotificationPerformance
    {
        public const int MaxActionNotificationTimeSeconds = 1.5;
        public const int MaxActionNotificationMemoryMB = 12;
        public const int MaxActionNotificationCpuPercentage = 6;
        public const int MaxActionNotificationBatteryPercentage = 0.4;
        public const int MaxActionNotificationNetworkMB = 0.8;

        public static readonly string[] ActionNotificationTypes = {
            "AppActionNotification",
            "AppInteractiveNotification",
            "AppButtonNotification",
            "CustomActionNotification"
        };

        public static readonly string[] ActionNotificationComponents = {
            "ActionProcessing",
            "ActionExecution",
            "ActionCustom"
        };

        public static readonly string[] ActionNotificationValidationTypes = {
            "AppActionNotificationValidation",
            "AppInteractiveNotificationValidation",
            "AppButtonNotificationValidation",
            "CustomActionNotificationValidation"
        };

        public static readonly string[] ActionNotificationPerformanceMetrics = {
            "ActionNotificationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxActionNotificationValidationTimeMinutes = 7;
        public const int MaxActionNotificationMemoryValidationTimeMinutes = 3;
        public const int MaxActionNotificationCpuValidationTimeMinutes = 4;
        public const int MaxActionNotificationBatteryValidationTimeMinutes = 2;
        public const int MaxActionNotificationNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de notifications push personnalisées
    /// </summary>
    public static class CustomNotificationPerformance
    {
        public const int MaxCustomNotificationTimeSeconds = 2.5;
        public const int MaxCustomNotificationMemoryMB = 18;
        public const int MaxCustomNotificationCpuPercentage = 10;
        public const int MaxCustomNotificationBatteryPercentage = 0.6;
        public const int MaxCustomNotificationNetworkMB = 1.2;

        public static readonly string[] CustomNotificationTypes = {
            "AppCustomNotification",
            "AppRichNotification",
            "AppComplexNotification",
            "CustomNotification"
        };

        public static readonly string[] CustomNotificationComponents = {
            "CustomNotificationDelivery",
            "CustomNotificationDisplay",
            "CustomNotificationAction",
            "Custom"
        };

        public static readonly string[] CustomNotificationValidationTypes = {
            "AppCustomNotificationValidation",
            "AppRichNotificationValidation",
            "AppComplexNotificationValidation",
            "CustomNotificationValidation"
        };

        public static readonly string[] CustomNotificationPerformanceMetrics = {
            "CustomNotificationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxCustomNotificationValidationTimeMinutes = 9;
        public const int MaxCustomNotificationMemoryValidationTimeMinutes = 5;
        public const int MaxCustomNotificationCpuValidationTimeMinutes = 6;
        public const int MaxCustomNotificationBatteryValidationTimeMinutes = 3;
        public const int MaxCustomNotificationNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de livraison de notifications
    /// </summary>
    public static class NotificationDeliveryPerformance
    {
        public const int MaxNotificationDeliveryTimeSeconds = 3;
        public const int MaxNotificationDeliveryMemoryMB = 10;
        public const int MaxNotificationDeliveryCpuPercentage = 5;
        public const int MaxNotificationDeliveryBatteryPercentage = 0.3;
        public const int MaxNotificationDeliveryNetworkMB = 0.5;

        public static readonly string[] NotificationDeliveryTypes = {
            "AppNotificationDelivery",
            "AppPushDelivery",
            "AppLocalDelivery",
            "CustomNotificationDelivery"
        };

        public static readonly string[] NotificationDeliveryComponents = {
            "PushDelivery",
            "LocalDelivery",
            "CustomDelivery"
        };

        public static readonly string[] NotificationDeliveryValidationTypes = {
            "AppNotificationDeliveryValidation",
            "AppPushDeliveryValidation",
            "AppLocalDeliveryValidation",
            "CustomNotificationDeliveryValidation"
        };

        public static readonly string[] NotificationDeliveryPerformanceMetrics = {
            "NotificationDeliveryTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNotificationDeliveryValidationTimeMinutes = 6;
        public const int MaxNotificationDeliveryMemoryValidationTimeMinutes = 3;
        public const int MaxNotificationDeliveryCpuValidationTimeMinutes = 4;
        public const int MaxNotificationDeliveryBatteryValidationTimeMinutes = 2;
        public const int MaxNotificationDeliveryNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'affichage de notifications
    /// </summary>
    public static class NotificationDisplayPerformance
    {
        public const int MaxNotificationDisplayTimeSeconds = 1;
        public const int MaxNotificationDisplayMemoryMB = 8;
        public const int MaxNotificationDisplayCpuPercentage = 4;
        public const int MaxNotificationDisplayBatteryPercentage = 0.2;
        public const int MaxNotificationDisplayNetworkMB = 0.2;

        public static readonly string[] NotificationDisplayTypes = {
            "AppNotificationDisplay",
            "AppBannerDisplay",
            "AppPopupDisplay",
            "CustomNotificationDisplay"
        };

        public static readonly string[] NotificationDisplayComponents = {
            "BannerDisplay",
            "PopupDisplay",
            "CustomDisplay"
        };

        public static readonly string[] NotificationDisplayValidationTypes = {
            "AppNotificationDisplayValidation",
            "AppBannerDisplayValidation",
            "AppPopupDisplayValidation",
            "CustomNotificationDisplayValidation"
        };

        public static readonly string[] NotificationDisplayPerformanceMetrics = {
            "NotificationDisplayTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNotificationDisplayValidationTimeMinutes = 4;
        public const int MaxNotificationDisplayMemoryValidationTimeMinutes = 2;
        public const int MaxNotificationDisplayCpuValidationTimeMinutes = 3;
        public const int MaxNotificationDisplayBatteryValidationTimeMinutes = 1;
        public const int MaxNotificationDisplayNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'actions de notifications
    /// </summary>
    public static class NotificationActionPerformance
    {
        public const int MaxNotificationActionTimeSeconds = 1.5;
        public const int MaxNotificationActionMemoryMB = 10;
        public const int MaxNotificationActionCpuPercentage = 6;
        public const int MaxNotificationActionBatteryPercentage = 0.4;
        public const int MaxNotificationActionNetworkMB = 0.3;

        public static readonly string[] NotificationActionTypes = {
            "AppNotificationAction",
            "AppButtonAction",
            "AppSwipeAction",
            "CustomNotificationAction"
        };

        public static readonly string[] NotificationActionComponents = {
            "ButtonAction",
            "SwipeAction",
            "CustomAction"
        };

        public static readonly string[] NotificationActionValidationTypes = {
            "AppNotificationActionValidation",
            "AppButtonActionValidation",
            "AppSwipeActionValidation",
            "CustomNotificationActionValidation"
        };

        public static readonly string[] NotificationActionPerformanceMetrics = {
            "NotificationActionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNotificationActionValidationTimeMinutes = 5;
        public const int MaxNotificationActionMemoryValidationTimeMinutes = 3;
        public const int MaxNotificationActionCpuValidationTimeMinutes = 3;
        public const int MaxNotificationActionBatteryValidationTimeMinutes = 2;
        public const int MaxNotificationActionNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement de notifications
    /// </summary>
    public static class NotificationProcessingPerformance
    {
        public const int MaxNotificationProcessingTimeSeconds = 2;
        public const int MaxNotificationProcessingMemoryMB = 12;
        public const int MaxNotificationProcessingCpuPercentage = 7;
        public const int MaxNotificationProcessingBatteryPercentage = 0.5;
        public const int MaxNotificationProcessingNetworkMB = 0.4;

        public static readonly string[] NotificationProcessingTypes = {
            "AppNotificationProcessing",
            "AppNotificationParsing",
            "AppNotificationValidation",
            "CustomNotificationProcessing"
        };

        public static readonly string[] NotificationProcessingComponents = {
            "NotificationParsing",
            "NotificationValidation",
            "NotificationCustom"
        };

        public static readonly string[] NotificationProcessingValidationTypes = {
            "AppNotificationProcessingValidation",
            "AppNotificationParsingValidation",
            "AppNotificationValidationValidation",
            "CustomNotificationProcessingValidation"
        };

        public static readonly string[] NotificationProcessingPerformanceMetrics = {
            "NotificationProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNotificationProcessingValidationTimeMinutes = 6;
        public const int MaxNotificationProcessingMemoryValidationTimeMinutes = 3;
        public const int MaxNotificationProcessingCpuValidationTimeMinutes = 4;
        public const int MaxNotificationProcessingBatteryValidationTimeMinutes = 2;
        public const int MaxNotificationProcessingNetworkValidationTimeMinutes = 3;
    }
}
