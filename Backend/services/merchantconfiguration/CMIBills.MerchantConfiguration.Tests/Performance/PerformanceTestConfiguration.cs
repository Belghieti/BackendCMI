using System;
using System.Collections.Generic;
using NBomber;
using NBomber.CSharp;
using NBomber.Http.CSharp;

namespace CMIBills.MerchantConfiguration.Tests.Performance;

/// <summary>
/// Configuration des tests de performance pour le service Merchant Configuration
/// Utilise NBomber pour les tests de charge et de stress
/// </summary>
public static class PerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des scénarios de test de charge
    /// </summary>
    public static class LoadTestScenarios
    {
        public static readonly ScenarioProps CreateActorScenario = Scenario.Create("create_actor", async context =>
        {
            var step = await Step.Run("create_actor_step", async context =>
            {
                var payload = new
                {
                    Name = $"Load Test Actor {Guid.NewGuid():N}",
                    Code = $"LOAD{Guid.NewGuid():N}",
                    Description = "Load Test Actor Description",
                    IsActive = true,
                    ActorTypeId = Guid.NewGuid()
                };

                var response = await context.Client.PostAsync("/api/merchant-configuration/actors", 
                    Http.Create("application/json").WithJsonBody(payload));

                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(1)),
            Simulation.InjectPerSec(rate: 20, during: TimeSpan.FromMinutes(1)),
            Simulation.InjectPerSec(rate: 50, during: TimeSpan.FromMinutes(1))
        );

        public static readonly ScenarioProps GetActorsScenario = Scenario.Create("get_actors", async context =>
        {
            var step = await Step.Run("get_actors_step", async context =>
            {
                var response = await context.Client.GetAsync("/api/merchant-configuration/actors");
                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 50, during: TimeSpan.FromMinutes(1)),
            Simulation.InjectPerSec(rate: 100, during: TimeSpan.FromMinutes(1)),
            Simulation.InjectPerSec(rate: 200, during: TimeSpan.FromMinutes(1))
        );

        public static readonly ScenarioProps UpdateActorScenario = Scenario.Create("update_actor", async context =>
        {
            var step = await Step.Run("update_actor_step", async context =>
            {
                var actorId = Guid.NewGuid(); // In real scenario, use existing actor ID
                var payload = new
                {
                    Name = $"Updated Actor {Guid.NewGuid():N}",
                    Code = "UPDATED_CODE",
                    Description = "Updated Actor Description",
                    IsActive = true,
                    ActorTypeId = Guid.NewGuid()
                };

                var response = await context.Client.PutAsync($"/api/merchant-configuration/actors/{actorId}", 
                    Http.Create("application/json").WithJsonBody(payload));

                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 5, during: TimeSpan.FromMinutes(1)),
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(1)),
            Simulation.InjectPerSec(rate: 20, during: TimeSpan.FromMinutes(1))
        );
    }

    /// <summary>
    /// Configuration des scénarios de test de stress
    /// </summary>
    public static class StressTestScenarios
    {
        public static readonly ScenarioProps HighLoadScenario = Scenario.Create("high_load", async context =>
        {
            var step = await Step.Run("high_load_step", async context =>
            {
                var response = await context.Client.GetAsync("/api/merchant-configuration/actors");
                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 100, during: TimeSpan.FromMinutes(5)),
            Simulation.InjectPerSec(rate: 200, during: TimeSpan.FromMinutes(5)),
            Simulation.InjectPerSec(rate: 500, during: TimeSpan.FromMinutes(5))
        );

        public static readonly ScenarioProps MemoryStressScenario = Scenario.Create("memory_stress", async context =>
        {
            var step = await Step.Run("memory_stress_step", async context =>
            {
                // Create large payload to stress memory
                var largePayload = new
                {
                    Name = new string('A', 1000),
                    Code = new string('B', 100),
                    Description = new string('C', 5000),
                    IsActive = true,
                    ActorTypeId = Guid.NewGuid()
                };

                var response = await context.Client.PostAsync("/api/merchant-configuration/actors", 
                    Http.Create("application/json").WithJsonBody(largePayload));

                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(10))
        );
    }

    /// <summary>
    /// Configuration des scénarios de test de stabilité
    /// </summary>
    public static class StabilityTestScenarios
    {
        public static readonly ScenarioProps LongRunningScenario = Scenario.Create("long_running", async context =>
        {
            var step = await Step.Run("long_running_step", async context =>
            {
                var response = await context.Client.GetAsync("/api/merchant-configuration/actors");
                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 50, during: TimeSpan.FromHours(1))
        );

        public static readonly ScenarioProps SpikeScenario = Scenario.Create("spike_test", async context =>
        {
            var step = await Step.Run("spike_test_step", async context =>
            {
                var response = await context.Client.GetAsync("/api/merchant-configuration/actors");
                return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
            });

            return Response.Ok();
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(5)),
            Simulation.InjectPerSec(rate: 1000, during: TimeSpan.FromMinutes(1)), // Spike
            Simulation.InjectPerSec(rate: 10, during: TimeSpan.FromMinutes(5))
        );
    }

    /// <summary>
    /// Configuration des métriques de performance
    /// </summary>
    public static class PerformanceMetrics
    {
        public const double MaxResponseTimeMs = 150;
        public const double MaxErrorRate = 0.01; // 1%
        public const int MinThroughputPerSecond = 100;
        public const double MaxMemoryUsageMB = 500;
        public const double MaxCpuUsage = 0.80; // 80%
    }

    /// <summary>
    /// Configuration des seuils d'alerte
    /// </summary>
    public static class AlertThresholds
    {
        public const double ResponseTimeWarningMs = 100;
        public const double ResponseTimeCriticalMs = 200;
        public const double ErrorRateWarning = 0.005; // 0.5%
        public const double ErrorRateCritical = 0.01; // 1%
        public const double MemoryWarningMB = 400;
        public const double MemoryCriticalMB = 500;
    }

    /// <summary>
    /// Configuration des tests de régression
    /// </summary>
    public static class RegressionTestConfig
    {
        public const double MaxPerformanceDegradation = 0.20; // 20%
        public const double MaxMemoryIncrease = 0.10; // 10%
        public const double MaxErrorRateIncrease = 0.005; // 0.5%
    }

    /// <summary>
    /// Configuration des tests de compatibilité
    /// </summary>
    public static class CompatibilityTestConfig
    {
        public static readonly string[] TestEnvironments = { "Development", "Staging", "Production" };
        public static readonly string[] TestBrowsers = { "Chrome", "Firefox", "Edge", "Safari" };
        public static readonly string[] TestOperatingSystems = { "Windows", "Linux", "macOS" };
    }

    /// <summary>
    /// Configuration des tests de sécurité
    /// </summary>
    public static class SecurityTestConfig
    {
        public const int MaxConcurrentSessions = 1000;
        public const int MaxFailedLoginAttempts = 5;
        public const int SessionTimeoutMinutes = 30;
        public const int PasswordMinLength = 8;
        public const int PasswordMaxLength = 128;
    }

    /// <summary>
    /// Configuration des tests de disponibilité
    /// </summary>
    public static class AvailabilityTestConfig
    {
        public const double MinUptimePercentage = 99.9;
        public const int MaxDowntimeMinutes = 5;
        public const int MaxRecoveryTimeMinutes = 10;
        public const int HealthCheckIntervalSeconds = 30;
    }

    /// <summary>
    /// Configuration des tests de scalabilité
    /// </summary>
    public static class ScalabilityTestConfig
    {
        public const int MinHorizontalScaleInstances = 2;
        public const int MaxHorizontalScaleInstances = 10;
        public const int MinVerticalScaleCpuCores = 2;
        public const int MaxVerticalScaleCpuCores = 16;
        public const int MinVerticalScaleMemoryGB = 4;
        public const int MaxVerticalScaleMemoryGB = 64;
    }

    /// <summary>
    /// Configuration des tests de récupération
    /// </summary>
    public static class RecoveryTestConfig
    {
        public const int MaxDataLossMinutes = 5;
        public const int MaxRecoveryTimeMinutes = 30;
        public const int MaxBackupTimeMinutes = 15;
        public const int MaxRestoreTimeMinutes = 45;
    }

    /// <summary>
    /// Configuration des tests de migration
    /// </summary>
    public static class MigrationTestConfig
    {
        public const int MaxMigrationTimeMinutes = 60;
        public const int MaxDowntimeMinutes = 10;
        public const double MaxDataLossPercentage = 0; // 0% data loss allowed
        public const int MaxRollbackTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests de déploiement
    /// </summary>
    public static class DeploymentTestConfig
    {
        public const int MaxDeploymentTimeMinutes = 30;
        public const int MaxRollbackTimeMinutes = 10;
        public const int HealthCheckTimeoutSeconds = 120;
        public const int MaxServiceStartupTimeSeconds = 60;
    }

    /// <summary>
    /// Configuration des tests de monitoring
    /// </summary>
    public static class MonitoringTestConfig
    {
        public const int MetricsCollectionIntervalSeconds = 10;
        public const int AlertThresholdMs = 200;
        public const double ErrorRateThresholdPercentage = 1;
        public const int MaxAlertDelaySeconds = 30;
    }

    /// <summary>
    /// Configuration des tests de backup et recovery
    /// </summary>
    public static class BackupRecoveryTestConfig
    {
        public const int MaxBackupTimeMinutes = 30;
        public const int MaxRecoveryTimeMinutes = 60;
        public const int MaxDataLossMinutes = 5;
        public const int BackupRetentionDays = 30;
    }

    /// <summary>
    /// Configuration des tests de conformité
    /// </summary>
    public static class ComplianceTestConfig
    {
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int DataRetentionDays = 1095; // 3 years
        public const int EncryptionKeyRotationDays = 90;
        public const int MaxDataProcessingTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de localisation
    /// </summary>
    public static class LocalizationTestConfig
    {
        public static readonly string[] SupportedLanguages = { "en", "fr", "es", "de", "it" };
        public static readonly string[] SupportedCultures = { "en-US", "fr-FR", "es-ES", "de-DE", "it-IT" };
        public const int MaxTranslationTimeSeconds = 5;
        public const int MaxLocalizationErrors = 0;
    }

    /// <summary>
    /// Configuration des tests d'accessibilité
    /// </summary>
    public static class AccessibilityTestConfig
    {
        public const double MinColorContrastRatio = 4.5;
        public const int MinFontSize = 12;
        public const int MaxTabIndex = 100;
        public const int MaxKeyboardNavigationSteps = 10;
    }

    /// <summary>
    /// Configuration des tests de performance mobile
    /// </summary>
    public static class MobilePerformanceTestConfig
    {
        public const int MaxPageLoadTimeSeconds = 3;
        public const int MaxAppStartupTimeSeconds = 5;
        public const int MaxMemoryUsageMB = 100;
        public const int MaxBatteryDrainPercentage = 5;
    }

    /// <summary>
    /// Configuration des tests de sécurité mobile
    /// </summary>
    public static class MobileSecurityTestConfig
    {
        public const int MaxBiometricTimeoutSeconds = 30;
        public const int MaxSessionTimeoutMinutes = 15;
        public const int MaxFailedAttempts = 3;
        public const int MaxDataEncryptionTimeSeconds = 10;
    }
}
