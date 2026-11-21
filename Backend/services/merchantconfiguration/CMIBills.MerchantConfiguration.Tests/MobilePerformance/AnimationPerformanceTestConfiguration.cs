using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile d'animations pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance d'animations mobile
/// </summary>
public static class AnimationPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile d'animations de chargement
    /// </summary>
    public static class LoadingAnimationPerformance
    {
        public const int MaxLoadingAnimationTimeSeconds = 2;
        public const int MaxLoadingAnimationMemoryMB = 20;
        public const int MaxLoadingAnimationCpuPercentage = 25;
        public const int MaxLoadingAnimationBatteryPercentage = 0.8;
        public const int MaxLoadingAnimationFrameRate = 60;

        public static readonly string[] LoadingAnimationTypes = {
            "AppLoadingAnimation",
            "AppSpinnerAnimation",
            "AppProgressAnimation",
            "CustomLoadingAnimation"
        };

        public static readonly string[] LoadingAnimationComponents = {
            "SpinnerAnimation",
            "ProgressAnimation",
            "CustomAnimation"
        };

        public static readonly string[] LoadingAnimationValidationTypes = {
            "AppLoadingAnimationValidation",
            "AppSpinnerAnimationValidation",
            "AppProgressAnimationValidation",
            "CustomLoadingAnimationValidation"
        };

        public static readonly string[] LoadingAnimationPerformanceMetrics = {
            "LoadingAnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxLoadingAnimationValidationTimeMinutes = 8;
        public const int MaxLoadingAnimationMemoryValidationTimeMinutes = 4;
        public const int MaxLoadingAnimationCpuValidationTimeMinutes = 6;
        public const int MaxLoadingAnimationBatteryValidationTimeMinutes = 3;
        public const int MaxLoadingAnimationFrameRateValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'animations de transition
    /// </summary>
    public static class TransitionAnimationPerformance
    {
        public const int MaxTransitionAnimationTimeSeconds = 1;
        public const int MaxTransitionAnimationMemoryMB = 15;
        public const int MaxTransitionAnimationCpuPercentage = 20;
        public const int MaxTransitionAnimationBatteryPercentage = 0.5;
        public const int MaxTransitionAnimationFrameRate = 60;

        public static readonly string[] TransitionAnimationTypes = {
            "AppTransitionAnimation",
            "AppPageTransitionAnimation",
            "AppModalTransitionAnimation",
            "CustomTransitionAnimation"
        };

        public static readonly string[] TransitionAnimationComponents = {
            "PageTransition",
            "ModalTransition",
            "CustomTransition"
        };

        public static readonly string[] TransitionAnimationValidationTypes = {
            "AppTransitionAnimationValidation",
            "AppPageTransitionAnimationValidation",
            "AppModalTransitionAnimationValidation",
            "CustomTransitionAnimationValidation"
        };

        public static readonly string[] TransitionAnimationPerformanceMetrics = {
            "TransitionAnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxTransitionAnimationValidationTimeMinutes = 6;
        public const int MaxTransitionAnimationMemoryValidationTimeMinutes = 3;
        public const int MaxTransitionAnimationCpuValidationTimeMinutes = 4;
        public const int MaxTransitionAnimationBatteryValidationTimeMinutes = 2;
        public const int MaxTransitionAnimationFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'animations interactives
    /// </summary>
    public static class InteractiveAnimationPerformance
    {
        public const int MaxInteractiveAnimationTimeSeconds = 1.5;
        public const int MaxInteractiveAnimationMemoryMB = 18;
        public const int MaxInteractiveAnimationCpuPercentage = 22;
        public const int MaxInteractiveAnimationBatteryPercentage = 0.6;
        public const int MaxInteractiveAnimationFrameRate = 60;

        public static readonly string[] InteractiveAnimationTypes = {
            "AppInteractiveAnimation",
            "AppTouchAnimation",
            "AppGestureAnimation",
            "CustomInteractiveAnimation"
        };

        public static readonly string[] InteractiveAnimationComponents = {
            "TouchAnimation",
            "GestureAnimation",
            "CustomInteractiveAnimation"
        };

        public static readonly string[] InteractiveAnimationValidationTypes = {
            "AppInteractiveAnimationValidation",
            "AppTouchAnimationValidation",
            "AppGestureAnimationValidation",
            "CustomInteractiveAnimationValidation"
        };

        public static readonly string[] InteractiveAnimationPerformanceMetrics = {
            "InteractiveAnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxInteractiveAnimationValidationTimeMinutes = 7;
        public const int MaxInteractiveAnimationMemoryValidationTimeMinutes = 4;
        public const int MaxInteractiveAnimationCpuValidationTimeMinutes = 5;
        public const int MaxInteractiveAnimationBatteryValidationTimeMinutes = 3;
        public const int MaxInteractiveAnimationFrameRateValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'animations personnalisées
    /// </summary>
    public static class CustomAnimationPerformance
    {
        public const int MaxCustomAnimationTimeSeconds = 2.5;
        public const int MaxCustomAnimationMemoryMB = 25;
        public const int MaxCustomAnimationCpuPercentage = 28;
        public const int MaxCustomAnimationBatteryPercentage = 1;
        public const int MaxCustomAnimationFrameRate = 60;

        public static readonly string[] CustomAnimationTypes = {
            "AppCustomAnimation",
            "AppComplexAnimation",
            "AppMultiLayerAnimation",
            "CustomAnimation"
        };

        public static readonly string[] CustomAnimationComponents = {
            "CustomAnimation",
            "ComplexAnimation",
            "MultiLayerAnimation",
            "Custom"
        };

        public static readonly string[] CustomAnimationValidationTypes = {
            "AppCustomAnimationValidation",
            "AppComplexAnimationValidation",
            "AppMultiLayerAnimationValidation",
            "CustomAnimationValidation"
        };

        public static readonly string[] CustomAnimationPerformanceMetrics = {
            "CustomAnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxCustomAnimationValidationTimeMinutes = 10;
        public const int MaxCustomAnimationMemoryValidationTimeMinutes = 5;
        public const int MaxCustomAnimationCpuValidationTimeMinutes = 7;
        public const int MaxCustomAnimationBatteryValidationTimeMinutes = 4;
        public const int MaxCustomAnimationFrameRateValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de rendu d'animations
    /// </summary>
    public static class AnimationRenderingPerformance
    {
        public const int MaxAnimationRenderingTimeSeconds = 1;
        public const int MaxAnimationRenderingMemoryMB = 12;
        public const int MaxAnimationRenderingCpuPercentage = 15;
        public const int MaxAnimationRenderingBatteryPercentage = 0.4;
        public const int MaxAnimationRenderingFrameRate = 60;

        public static readonly string[] AnimationRenderingTypes = {
            "AppAnimationRendering",
            "App2DAnimationRendering",
            "App3DAnimationRendering",
            "CustomAnimationRendering"
        };

        public static readonly string[] AnimationRenderingComponents = {
            "2DAnimationRendering",
            "3DAnimationRendering",
            "CustomAnimationRendering"
        };

        public static readonly string[] AnimationRenderingValidationTypes = {
            "AppAnimationRenderingValidation",
            "App2DAnimationRenderingValidation",
            "App3DAnimationRenderingValidation",
            "CustomAnimationRenderingValidation"
        };

        public static readonly string[] AnimationRenderingPerformanceMetrics = {
            "AnimationRenderingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxAnimationRenderingValidationTimeMinutes = 5;
        public const int MaxAnimationRenderingMemoryValidationTimeMinutes = 3;
        public const int MaxAnimationRenderingCpuValidationTimeMinutes = 3;
        public const int MaxAnimationRenderingBatteryValidationTimeMinutes = 2;
        public const int MaxAnimationRenderingFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de traitement d'animations
    /// </summary>
    public static class AnimationProcessingPerformance
    {
        public const int MaxAnimationProcessingTimeSeconds = 1.5;
        public const int MaxAnimationProcessingMemoryMB = 15;
        public const int MaxAnimationProcessingCpuPercentage = 18;
        public const int MaxAnimationProcessingBatteryPercentage = 0.6;
        public const int MaxAnimationProcessingFrameRate = 60;

        public static readonly string[] AnimationProcessingTypes = {
            "AppAnimationProcessing",
            "AppAnimationCalculation",
            "AppAnimationInterpolation",
            "CustomAnimationProcessing"
        };

        public static readonly string[] AnimationProcessingComponents = {
            "AnimationCalculation",
            "AnimationInterpolation",
            "AnimationCustom"
        };

        public static readonly string[] AnimationProcessingValidationTypes = {
            "AppAnimationProcessingValidation",
            "AppAnimationCalculationValidation",
            "AppAnimationInterpolationValidation",
            "CustomAnimationProcessingValidation"
        };

        public static readonly string[] AnimationProcessingPerformanceMetrics = {
            "AnimationProcessingTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxAnimationProcessingValidationTimeMinutes = 6;
        public const int MaxAnimationProcessingMemoryValidationTimeMinutes = 3;
        public const int MaxAnimationProcessingCpuValidationTimeMinutes = 4;
        public const int MaxAnimationProcessingBatteryValidationTimeMinutes = 3;
        public const int MaxAnimationProcessingFrameRateValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'animations de particules
    /// </summary>
    public static class ParticleAnimationPerformance
    {
        public const int MaxParticleAnimationTimeSeconds = 3;
        public const int MaxParticleAnimationMemoryMB = 30;
        public const int MaxParticleAnimationCpuPercentage = 35;
        public const int MaxParticleAnimationBatteryPercentage = 1.2;
        public const int MaxParticleAnimationFrameRate = 60;

        public static readonly string[] ParticleAnimationTypes = {
            "AppParticleAnimation",
            "AppEffectAnimation",
            "AppParticleSystemAnimation",
            "CustomParticleAnimation"
        };

        public static readonly string[] ParticleAnimationComponents = {
            "ParticleSystem",
            "EffectAnimation",
            "CustomParticleAnimation"
        };

        public static readonly string[] ParticleAnimationValidationTypes = {
            "AppParticleAnimationValidation",
            "AppEffectAnimationValidation",
            "AppParticleSystemAnimationValidation",
            "CustomParticleAnimationValidation"
        };

        public static readonly string[] ParticleAnimationPerformanceMetrics = {
            "ParticleAnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxParticleAnimationValidationTimeMinutes = 12;
        public const int MaxParticleAnimationMemoryValidationTimeMinutes = 6;
        public const int MaxParticleAnimationCpuValidationTimeMinutes = 8;
        public const int MaxParticleAnimationBatteryValidationTimeMinutes = 5;
        public const int MaxParticleAnimationFrameRateValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'animations de texte
    /// </summary>
    public static class TextAnimationPerformance
    {
        public const int MaxTextAnimationTimeSeconds = 1;
        public const int MaxTextAnimationMemoryMB = 10;
        public const int MaxTextAnimationCpuPercentage = 12;
        public const int MaxTextAnimationBatteryPercentage = 0.3;
        public const int MaxTextAnimationFrameRate = 60;

        public static readonly string[] TextAnimationTypes = {
            "AppTextAnimation",
            "AppTypingAnimation",
            "AppTextEffectAnimation",
            "CustomTextAnimation"
        };

        public static readonly string[] TextAnimationComponents = {
            "TypingAnimation",
            "TextEffectAnimation",
            "CustomTextAnimation"
        };

        public static readonly string[] TextAnimationValidationTypes = {
            "AppTextAnimationValidation",
            "AppTypingAnimationValidation",
            "AppTextEffectAnimationValidation",
            "CustomTextAnimationValidation"
        };

        public static readonly string[] TextAnimationPerformanceMetrics = {
            "TextAnimationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "FrameRate"
        };

        public const int MaxTextAnimationValidationTimeMinutes = 4;
        public const int MaxTextAnimationMemoryValidationTimeMinutes = 2;
        public const int MaxTextAnimationCpuValidationTimeMinutes = 3;
        public const int MaxTextAnimationBatteryValidationTimeMinutes = 2;
        public const int MaxTextAnimationFrameRateValidationTimeMinutes = 2;
    }
}
