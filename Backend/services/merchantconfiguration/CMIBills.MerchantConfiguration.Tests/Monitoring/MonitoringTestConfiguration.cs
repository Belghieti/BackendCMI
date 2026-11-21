using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.Monitoring;

/// <summary>
/// Configuration des tests de monitoring pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de monitoring
/// </summary>
public static class MonitoringTestConfiguration
{
    /// <summary>
    /// Configuration des tests de monitoring de performance
    /// </summary>
    public static class PerformanceMonitoring
    {
        public const int MetricsCollectionIntervalSeconds = 10;
        public const int AlertThresholdMs = 200;
        public const double ErrorRateThresholdPercentage = 1;
        public const int MaxAlertDelaySeconds = 30;
        public const int MaxMetricsRetentionDays = 90;

        public static readonly string[] PerformanceMetrics = {
            "ResponseTime",
            "Throughput",
            "MemoryUsage",
            "CpuUsage",
            "DiskUsage",
            "NetworkUsage",
            "ErrorRate",
            "Availability"
        };

        public static readonly string[] PerformanceAlerts = {
            "HighResponseTime",
            "LowThroughput",
            "HighMemoryUsage",
            "HighCpuUsage",
            "HighDiskUsage",
            "HighNetworkUsage",
            "HighErrorRate",
            "LowAvailability"
        };

        public static readonly string[] PerformanceDashboards = {
            "PerformanceOverview",
            "ResponseTimeTrends",
            "ThroughputTrends",
            "ResourceUtilization",
            "ErrorRateTrends",
            "AvailabilityTrends"
        };

        public static readonly string[] PerformanceReports = {
            "PerformanceSummary",
            "ResponseTimeReport",
            "ThroughputReport",
            "ResourceUtilizationReport",
            "ErrorRateReport",
            "AvailabilityReport"
        };

        public const int MaxPerformanceValidationTimeMinutes = 60;
        public const int MaxLoadTestingTimeMinutes = 30;
        public const int MaxStressTestingTimeMinutes = 45;
        public const int MaxVolumeTestingTimeMinutes = 60;
        public const int MaxSpikeTestingTimeMinutes = 15;
    }

    /// <summary>
    /// Configuration des tests de monitoring de sécurité
    /// </summary>
    public static class SecurityMonitoring
    {
        public const int SecurityEventCollectionIntervalSeconds = 5;
        public const int SecurityAlertThresholdSeconds = 10;
        public const int MaxSecurityEventRetentionDays = 2555; // 7 years
        public const int MaxSecurityAlertDelaySeconds = 15;
        public const int MaxSecurityIncidentResponseTimeMinutes = 30;

        public static readonly string[] SecurityEvents = {
            "AuthenticationFailure",
            "AuthorizationFailure",
            "DataAccessViolation",
            "SuspiciousActivity",
            "MalwareDetection",
            "IntrusionAttempt",
            "DataBreach",
            "PrivilegeEscalation"
        };

        public static readonly string[] SecurityAlerts = {
            "MultipleFailedLogins",
            "UnauthorizedAccess",
            "DataExfiltration",
            "SuspiciousNetworkActivity",
            "MalwareDetection",
            "IntrusionAttempt",
            "DataBreach",
            "PrivilegeEscalation"
        };

        public static readonly string[] SecurityDashboards = {
            "SecurityOverview",
            "AuthenticationEvents",
            "AuthorizationEvents",
            "DataAccessEvents",
            "NetworkSecurityEvents",
            "MalwareEvents",
            "IntrusionEvents",
            "DataBreachEvents"
        };

        public static readonly string[] SecurityReports = {
            "SecuritySummary",
            "AuthenticationReport",
            "AuthorizationReport",
            "DataAccessReport",
            "NetworkSecurityReport",
            "MalwareReport",
            "IntrusionReport",
            "DataBreachReport"
        };

        public const int MaxSecurityValidationTimeMinutes = 45;
        public const int MaxAuthenticationValidationTimeMinutes = 20;
        public const int MaxAuthorizationValidationTimeMinutes = 25;
        public const int MaxDataAccessValidationTimeMinutes = 30;
        public const int MaxNetworkSecurityValidationTimeMinutes = 35;
    }

    /// <summary>
    /// Configuration des tests de monitoring de disponibilité
    /// </summary>
    public static class AvailabilityMonitoring
    {
        public const int HealthCheckIntervalSeconds = 30;
        public const int MaxDowntimeMinutes = 5;
        public const int MaxRecoveryTimeMinutes = 10;
        public const int MaxAvailabilityPercentage = 99.9;
        public const int MaxHealthCheckTimeoutSeconds = 60;

        public static readonly string[] HealthCheckTypes = {
            "Liveness",
            "Readiness",
            "Startup",
            "Custom",
            "Dependency",
            "Database",
            "ExternalService",
            "Cache"
        };

        public static readonly string[] AvailabilityAlerts = {
            "ServiceDown",
            "ServiceDegraded",
            "HighLatency",
            "HighErrorRate",
            "DependencyFailure",
            "DatabaseFailure",
            "ExternalServiceFailure",
            "CacheFailure"
        };

        public static readonly string[] AvailabilityDashboards = {
            "AvailabilityOverview",
            "ServiceStatus",
            "DependencyStatus",
            "LatencyTrends",
            "ErrorRateTrends",
            "RecoveryTimeTrends"
        };

        public static readonly string[] AvailabilityReports = {
            "AvailabilitySummary",
            "ServiceStatusReport",
            "DependencyStatusReport",
            "LatencyReport",
            "ErrorRateReport",
            "RecoveryTimeReport"
        };

        public const int MaxAvailabilityValidationTimeMinutes = 30;
        public const int MaxHealthCheckValidationTimeMinutes = 15;
        public const int MaxServiceStatusValidationTimeMinutes = 20;
        public const int MaxDependencyStatusValidationTimeMinutes = 25;
        public const int MaxRecoveryTimeValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de monitoring de logs
    /// </summary>
    public static class LogMonitoring
    {
        public const int LogCollectionIntervalSeconds = 1;
        public const int MaxLogRetentionDays = 90;
        public const int MaxLogSizeMB = 100;
        public const int MaxLogFiles = 10;
        public const int MaxLogProcessingTimeMinutes = 5;

        public static readonly string[] LogLevels = {
            "Trace",
            "Debug",
            "Information",
            "Warning",
            "Error",
            "Critical",
            "Fatal"
        };

        public static readonly string[] LogCategories = {
            "Application",
            "Security",
            "Performance",
            "Audit",
            "Error",
            "Access",
            "System",
            "Custom"
        };

        public static readonly string[] LogAlerts = {
            "HighErrorRate",
            "CriticalErrors",
            "SecurityViolations",
            "PerformanceIssues",
            "SystemFailures",
            "AccessViolations",
            "AuditFailures",
            "CustomAlerts"
        };

        public static readonly string[] LogDashboards = {
            "LogOverview",
            "ErrorTrends",
            "SecurityLogs",
            "PerformanceLogs",
            "AuditLogs",
            "AccessLogs",
            "SystemLogs",
            "CustomLogs"
        };

        public static readonly string[] LogReports = {
            "LogSummary",
            "ErrorReport",
            "SecurityReport",
            "PerformanceReport",
            "AuditReport",
            "AccessReport",
            "SystemReport",
            "CustomReport"
        };

        public const int MaxLogValidationTimeMinutes = 20;
        public const int MaxLogCollectionValidationTimeMinutes = 10;
        public const int MaxLogProcessingValidationTimeMinutes = 15;
        public const int MaxLogRetentionValidationTimeMinutes = 25;
        public const int MaxLogAlertValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de monitoring de métriques
    /// </summary>
    public static class MetricsMonitoring
    {
        public const int MetricsCollectionIntervalSeconds = 10;
        public const int MaxMetricsRetentionDays = 90;
        public const int MaxMetricsProcessingTimeMinutes = 5;
        public const int MaxMetricsAlertDelaySeconds = 30;
        public const int MaxMetricsValidationTimeMinutes = 15;

        public static readonly string[] MetricsTypes = {
            "Counter",
            "Gauge",
            "Histogram",
            "Summary",
            "Custom",
            "Business",
            "Technical",
            "Operational"
        };

        public static readonly string[] MetricsCategories = {
            "Performance",
            "Security",
            "Availability",
            "Reliability",
            "Scalability",
            "Usability",
            "Maintainability",
            "Portability"
        };

        public static readonly string[] MetricsAlerts = {
            "HighCounterValue",
            "LowGaugeValue",
            "HighHistogramValue",
            "HighSummaryValue",
            "CustomMetricAlert",
            "BusinessMetricAlert",
            "TechnicalMetricAlert",
            "OperationalMetricAlert"
        };

        public static readonly string[] MetricsDashboards = {
            "MetricsOverview",
            "PerformanceMetrics",
            "SecurityMetrics",
            "AvailabilityMetrics",
            "ReliabilityMetrics",
            "ScalabilityMetrics",
            "UsabilityMetrics",
            "MaintainabilityMetrics"
        };

        public static readonly string[] MetricsReports = {
            "MetricsSummary",
            "PerformanceReport",
            "SecurityReport",
            "AvailabilityReport",
            "ReliabilityReport",
            "ScalabilityReport",
            "UsabilityReport",
            "MaintainabilityReport"
        };

        public const int MaxMetricsCollectionValidationTimeMinutes = 10;
        public const int MaxMetricsProcessingValidationTimeMinutes = 15;
        public const int MaxMetricsRetentionValidationTimeMinutes = 20;
        public const int MaxMetricsAlertValidationTimeMinutes = 25;
        public const int MaxMetricsDashboardValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de monitoring d'alertes
    /// </summary>
    public static class AlertMonitoring
    {
        public const int AlertCollectionIntervalSeconds = 5;
        public const int MaxAlertRetentionDays = 2555; // 7 years
        public const int MaxAlertProcessingTimeMinutes = 2;
        public const int MaxAlertDeliveryTimeSeconds = 30;
        public const int MaxAlertEscalationTimeMinutes = 15;

        public static readonly string[] AlertTypes = {
            "Performance",
            "Security",
            "Availability",
            "Error",
            "Capacity",
            "Compliance",
            "Business",
            "Custom"
        };

        public static readonly string[] AlertSeverities = {
            "Critical",
            "High",
            "Medium",
            "Low",
            "Info",
            "Warning",
            "Error",
            "Fatal"
        };

        public static readonly string[] AlertChannels = {
            "Email",
            "SMS",
            "Push",
            "Webhook",
            "Slack",
            "Teams",
            "PagerDuty",
            "Custom"
        };

        public static readonly string[] AlertDashboards = {
            "AlertOverview",
            "ActiveAlerts",
            "AlertTrends",
            "AlertHistory",
            "AlertEscalation",
            "AlertResolution",
            "AlertPerformance",
            "AlertCustom"
        };

        public static readonly string[] AlertReports = {
            "AlertSummary",
            "ActiveAlertReport",
            "AlertTrendReport",
            "AlertHistoryReport",
            "AlertEscalationReport",
            "AlertResolutionReport",
            "AlertPerformanceReport",
            "AlertCustomReport"
        };

        public const int MaxAlertValidationTimeMinutes = 20;
        public const int MaxAlertCollectionValidationTimeMinutes = 10;
        public const int MaxAlertProcessingValidationTimeMinutes = 15;
        public const int MaxAlertDeliveryValidationTimeMinutes = 25;
        public const int MaxAlertEscalationValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de monitoring de dashboards
    /// </summary>
    public static class DashboardMonitoring
    {
        public const int DashboardRefreshIntervalSeconds = 30;
        public const int MaxDashboardLoadTimeSeconds = 5;
        public const int MaxDashboardDataRetentionDays = 90;
        public const int MaxDashboardCustomizationTimeMinutes = 10;
        public const int MaxDashboardSharingTimeMinutes = 5;

        public static readonly string[] DashboardTypes = {
            "Performance",
            "Security",
            "Availability",
            "Error",
            "Capacity",
            "Compliance",
            "Business",
            "Custom"
        };

        public static readonly string[] DashboardComponents = {
            "Charts",
            "Tables",
            "Maps",
            "Gauges",
            "Counters",
            "Trends",
            "Alerts",
            "Custom"
        };

        public static readonly string[] DashboardViews = {
            "Overview",
            "Detailed",
            "Summary",
            "Trend",
            "Comparison",
            "DrillDown",
            "Custom",
            "Export"
        };

        public static readonly string[] DashboardPermissions = {
            "Read",
            "Write",
            "Admin",
            "Share",
            "Export",
            "Custom",
            "Public",
            "Private"
        };

        public static readonly string[] DashboardReports = {
            "DashboardSummary",
            "DashboardUsageReport",
            "DashboardPerformanceReport",
            "DashboardCustomizationReport",
            "DashboardSharingReport",
            "DashboardExportReport",
            "DashboardCustomReport"
        };

        public const int MaxDashboardValidationTimeMinutes = 25;
        public const int MaxDashboardLoadValidationTimeMinutes = 10;
        public const int MaxDashboardRefreshValidationTimeMinutes = 15;
        public const int MaxDashboardCustomizationValidationTimeMinutes = 20;
        public const int MaxDashboardSharingValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de monitoring de rapports
    /// </summary>
    public static class ReportMonitoring
    {
        public const int ReportGenerationIntervalMinutes = 60;
        public const int MaxReportGenerationTimeMinutes = 30;
        public const int MaxReportRetentionDays = 2555; // 7 years
        public const int MaxReportDeliveryTimeMinutes = 10;
        public const int MaxReportCustomizationTimeMinutes = 15;

        public static readonly string[] ReportTypes = {
            "Performance",
            "Security",
            "Availability",
            "Error",
            "Capacity",
            "Compliance",
            "Business",
            "Custom"
        };

        public static readonly string[] ReportFormats = {
            "PDF",
            "Excel",
            "CSV",
            "JSON",
            "XML",
            "HTML",
            "Word",
            "PowerPoint"
        };

        public static readonly string[] ReportSchedules = {
            "RealTime",
            "Hourly",
            "Daily",
            "Weekly",
            "Monthly",
            "Quarterly",
            "Yearly",
            "Custom"
        };

        public static readonly string[] ReportDeliveryMethods = {
            "Email",
            "FTP",
            "SFTP",
            "Webhook",
            "API",
            "Download",
            "Print",
            "Custom"
        };

        public static readonly string[] ReportDashboards = {
            "ReportOverview",
            "ReportGeneration",
            "ReportDelivery",
            "ReportHistory",
            "ReportPerformance",
            "ReportCustomization",
            "ReportSharing",
            "ReportCustom"
        };

        public const int MaxReportValidationTimeMinutes = 35;
        public const int MaxReportGenerationValidationTimeMinutes = 20;
        public const int MaxReportDeliveryValidationTimeMinutes = 25;
        public const int MaxReportRetentionValidationTimeMinutes = 30;
        public const int MaxReportCustomizationValidationTimeMinutes = 40;
    }

    /// <summary>
    /// Configuration des tests de monitoring de traces
    /// </summary>
    public static class TraceMonitoring
    {
        public const int TraceCollectionIntervalSeconds = 1;
        public const int MaxTraceRetentionDays = 30;
        public const int MaxTraceProcessingTimeMinutes = 5;
        public const int MaxTraceAnalysisTimeMinutes = 10;
        public const int MaxTraceAlertDelaySeconds = 15;

        public static readonly string[] TraceTypes = {
            "Request",
            "Response",
            "Error",
            "Performance",
            "Security",
            "Business",
            "Custom",
            "System"
        };

        public static readonly string[] TraceLevels = {
            "Trace",
            "Debug",
            "Information",
            "Warning",
            "Error",
            "Critical",
            "Fatal",
            "Custom"
        };

        public static readonly string[] TraceAlerts = {
            "HighTraceVolume",
            "SlowTrace",
            "ErrorTrace",
            "SecurityTrace",
            "BusinessTrace",
            "CustomTrace",
            "SystemTrace",
            "PerformanceTrace"
        };

        public static readonly string[] TraceDashboards = {
            "TraceOverview",
            "TraceVolume",
            "TracePerformance",
            "TraceErrors",
            "TraceSecurity",
            "TraceBusiness",
            "TraceCustom",
            "TraceSystem"
        };

        public static readonly string[] TraceReports = {
            "TraceSummary",
            "TraceVolumeReport",
            "TracePerformanceReport",
            "TraceErrorReport",
            "TraceSecurityReport",
            "TraceBusinessReport",
            "TraceCustomReport",
            "TraceSystemReport"
        };

        public const int MaxTraceValidationTimeMinutes = 25;
        public const int MaxTraceCollectionValidationTimeMinutes = 10;
        public const int MaxTraceProcessingValidationTimeMinutes = 15;
        public const int MaxTraceAnalysisValidationTimeMinutes = 20;
        public const int MaxTraceAlertValidationTimeMinutes = 30;
    }

    /// <summary>
    /// Configuration des tests de monitoring de profils
    /// </summary>
    public static class ProfileMonitoring
    {
        public const int ProfileCollectionIntervalSeconds = 60;
        public const int MaxProfileRetentionDays = 30;
        public const int MaxProfileProcessingTimeMinutes = 10;
        public const int MaxProfileAnalysisTimeMinutes = 15;
        public const int MaxProfileAlertDelaySeconds = 30;

        public static readonly string[] ProfileTypes = {
            "CPU",
            "Memory",
            "Disk",
            "Network",
            "Application",
            "Database",
            "Custom",
            "System"
        };

        public static readonly string[] ProfileMetrics = {
            "Usage",
            "Performance",
            "Efficiency",
            "Capacity",
            "Utilization",
            "Throughput",
            "Latency",
            "Custom"
        };

        public static readonly string[] ProfileAlerts = {
            "HighCPUUsage",
            "HighMemoryUsage",
            "HighDiskUsage",
            "HighNetworkUsage",
            "LowPerformance",
            "LowEfficiency",
            "LowCapacity",
            "CustomProfileAlert"
        };

        public static readonly string[] ProfileDashboards = {
            "ProfileOverview",
            "CPUProfile",
            "MemoryProfile",
            "DiskProfile",
            "NetworkProfile",
            "ApplicationProfile",
            "DatabaseProfile",
            "CustomProfile"
        };

        public static readonly string[] ProfileReports = {
            "ProfileSummary",
            "CPUProfileReport",
            "MemoryProfileReport",
            "DiskProfileReport",
            "NetworkProfileReport",
            "ApplicationProfileReport",
            "DatabaseProfileReport",
            "CustomProfileReport"
        };

        public const int MaxProfileValidationTimeMinutes = 30;
        public const int MaxProfileCollectionValidationTimeMinutes = 15;
        public const int MaxProfileProcessingValidationTimeMinutes = 20;
        public const int MaxProfileAnalysisValidationTimeMinutes = 25;
        public const int MaxProfileAlertValidationTimeMinutes = 35;
    }

    /// <summary>
    /// Configuration des tests de monitoring de health checks
    /// </summary>
    public static class HealthCheckMonitoring
    {
        public const int HealthCheckIntervalSeconds = 30;
        public const int MaxHealthCheckTimeoutSeconds = 60;
        public const int MaxHealthCheckRetentionDays = 90;
        public const int MaxHealthCheckProcessingTimeMinutes = 5;
        public const int MaxHealthCheckAlertDelaySeconds = 10;

        public static readonly string[] HealthCheckTypes = {
            "Liveness",
            "Readiness",
            "Startup",
            "Custom",
            "Dependency",
            "Database",
            "ExternalService",
            "Cache"
        };

        public static readonly string[] HealthCheckStatuses = {
            "Healthy",
            "Unhealthy",
            "Degraded",
            "Unknown",
            "Custom",
            "Warning",
            "Error",
            "Critical"
        };

        public static readonly string[] HealthCheckAlerts = {
            "ServiceDown",
            "ServiceDegraded",
            "HighLatency",
            "HighErrorRate",
            "DependencyFailure",
            "DatabaseFailure",
            "ExternalServiceFailure",
            "CacheFailure"
        };

        public static readonly string[] HealthCheckDashboards = {
            "HealthCheckOverview",
            "ServiceStatus",
            "DependencyStatus",
            "LatencyTrends",
            "ErrorRateTrends",
            "RecoveryTimeTrends",
            "HealthCheckHistory",
            "CustomHealthCheck"
        };

        public static readonly string[] HealthCheckReports = {
            "HealthCheckSummary",
            "ServiceStatusReport",
            "DependencyStatusReport",
            "LatencyReport",
            "ErrorRateReport",
            "RecoveryTimeReport",
            "HealthCheckHistoryReport",
            "CustomHealthCheckReport"
        };

        public const int MaxHealthCheckValidationTimeMinutes = 20;
        public const int MaxHealthCheckCollectionValidationTimeMinutes = 10;
        public const int MaxHealthCheckProcessingValidationTimeMinutes = 15;
        public const int MaxHealthCheckAlertValidationTimeMinutes = 25;
        public const int MaxHealthCheckDashboardValidationTimeMinutes = 30;
    }
}
