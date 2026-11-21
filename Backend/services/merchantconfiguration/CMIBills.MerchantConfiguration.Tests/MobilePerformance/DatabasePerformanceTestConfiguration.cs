using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de base de données pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de base de données mobile
/// </summary>
public static class DatabasePerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de requêtes de base de données
    /// </summary>
    public static class DatabaseQueryPerformance
    {
        public const int MaxDatabaseQueryTimeSeconds = 2;
        public const int MaxDatabaseQueryMemoryMB = 25;
        public const int MaxDatabaseQueryCpuPercentage = 15;
        public const int MaxDatabaseQueryBatteryPercentage = 1.2;
        public const int MaxDatabaseQueryNetworkMB = 1.5;

        public static readonly string[] DatabaseQueryTypes = {
            "AppDatabaseQuery",
            "AppSelectQuery",
            "AppInsertQuery",
            "CustomDatabaseQuery"
        };

        public static readonly string[] DatabaseQueryComponents = {
            "SelectQuery",
            "InsertQuery",
            "CustomDatabaseQuery"
        };

        public static readonly string[] DatabaseQueryValidationTypes = {
            "AppDatabaseQueryValidation",
            "AppSelectQueryValidation",
            "AppInsertQueryValidation",
            "CustomDatabaseQueryValidation"
        };

        public static readonly string[] DatabaseQueryPerformanceMetrics = {
            "DatabaseQueryTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseQueryValidationTimeMinutes = 10;
        public const int MaxDatabaseQueryMemoryValidationTimeMinutes = 5;
        public const int MaxDatabaseQueryCpuValidationTimeMinutes = 6;
        public const int MaxDatabaseQueryBatteryValidationTimeMinutes = 4;
        public const int MaxDatabaseQueryNetworkValidationTimeMinutes = 4;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de transactions de base de données
    /// </summary>
    public static class DatabaseTransactionPerformance
    {
        public const int MaxDatabaseTransactionTimeSeconds = 3;
        public const int MaxDatabaseTransactionMemoryMB = 30;
        public const int MaxDatabaseTransactionCpuPercentage = 18;
        public const int MaxDatabaseTransactionBatteryPercentage = 1.5;
        public const int MaxDatabaseTransactionNetworkMB = 2;

        public static readonly string[] DatabaseTransactionTypes = {
            "AppDatabaseTransaction",
            "AppBeginTransaction",
            "AppCommitTransaction",
            "CustomDatabaseTransaction"
        };

        public static readonly string[] DatabaseTransactionComponents = {
            "BeginTransaction",
            "CommitTransaction",
            "CustomDatabaseTransaction"
        };

        public static readonly string[] DatabaseTransactionValidationTypes = {
            "AppDatabaseTransactionValidation",
            "AppBeginTransactionValidation",
            "AppCommitTransactionValidation",
            "CustomDatabaseTransactionValidation"
        };

        public static readonly string[] DatabaseTransactionPerformanceMetrics = {
            "DatabaseTransactionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseTransactionValidationTimeMinutes = 12;
        public const int MaxDatabaseTransactionMemoryValidationTimeMinutes = 6;
        public const int MaxDatabaseTransactionCpuValidationTimeMinutes = 7;
        public const int MaxDatabaseTransactionBatteryValidationTimeMinutes = 5;
        public const int MaxDatabaseTransactionNetworkValidationTimeMinutes = 5;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de connexions de base de données
    /// </summary>
    public static class DatabaseConnectionPerformance
    {
        public const int MaxDatabaseConnectionTimeSeconds = 1.5;
        public const int MaxDatabaseConnectionMemoryMB = 20;
        public const int MaxDatabaseConnectionCpuPercentage = 10;
        public const int MaxDatabaseConnectionBatteryPercentage = 0.8;
        public const int MaxDatabaseConnectionNetworkMB = 1.2;

        public static readonly string[] DatabaseConnectionTypes = {
            "AppDatabaseConnection",
            "AppConnectionPool",
            "AppConnectionManagement",
            "CustomDatabaseConnection"
        };

        public static readonly string[] DatabaseConnectionComponents = {
            "ConnectionPool",
            "ConnectionManagement",
            "CustomDatabaseConnection"
        };

        public static readonly string[] DatabaseConnectionValidationTypes = {
            "AppDatabaseConnectionValidation",
            "AppConnectionPoolValidation",
            "AppConnectionManagementValidation",
            "CustomDatabaseConnectionValidation"
        };

        public static readonly string[] DatabaseConnectionPerformanceMetrics = {
            "DatabaseConnectionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseConnectionValidationTimeMinutes = 8;
        public const int MaxDatabaseConnectionMemoryValidationTimeMinutes = 4;
        public const int MaxDatabaseConnectionCpuValidationTimeMinutes = 5;
        public const int MaxDatabaseConnectionBatteryValidationTimeMinutes = 3;
        public const int MaxDatabaseConnectionNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de synchronisation de base de données
    /// </summary>
    public static class DatabaseSyncPerformance
    {
        public const int MaxDatabaseSyncTimeSeconds = 4;
        public const int MaxDatabaseSyncMemoryMB = 35;
        public const int MaxDatabaseSyncCpuPercentage = 20;
        public const int MaxDatabaseSyncBatteryPercentage = 2;
        public const int MaxDatabaseSyncNetworkMB = 3;

        public static readonly string[] DatabaseSyncTypes = {
            "AppDatabaseSync",
            "AppDataSync",
            "AppSchemaSync",
            "CustomDatabaseSync"
        };

        public static readonly string[] DatabaseSyncComponents = {
            "DataSync",
            "SchemaSync",
            "CustomDatabaseSync"
        };

        public static readonly string[] DatabaseSyncValidationTypes = {
            "AppDatabaseSyncValidation",
            "AppDataSyncValidation",
            "AppSchemaSyncValidation",
            "CustomDatabaseSyncValidation"
        };

        public static readonly string[] DatabaseSyncPerformanceMetrics = {
            "DatabaseSyncTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseSyncValidationTimeMinutes = 15;
        public const int MaxDatabaseSyncMemoryValidationTimeMinutes = 8;
        public const int MaxDatabaseSyncCpuValidationTimeMinutes = 9;
        public const int MaxDatabaseSyncBatteryValidationTimeMinutes = 6;
        public const int MaxDatabaseSyncNetworkValidationTimeMinutes = 6;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de migration de base de données
    /// </summary>
    public static class DatabaseMigrationPerformance
    {
        public const int MaxDatabaseMigrationTimeSeconds = 5;
        public const int MaxDatabaseMigrationMemoryMB = 40;
        public const int MaxDatabaseMigrationCpuPercentage = 25;
        public const int MaxDatabaseMigrationBatteryPercentage = 2.5;
        public const int MaxDatabaseMigrationNetworkMB = 3.5;

        public static readonly string[] DatabaseMigrationTypes = {
            "AppDatabaseMigration",
            "AppSchemaMigration",
            "AppDataMigration",
            "CustomDatabaseMigration"
        };

        public static readonly string[] DatabaseMigrationComponents = {
            "SchemaMigration",
            "DataMigration",
            "CustomDatabaseMigration"
        };

        public static readonly string[] DatabaseMigrationValidationTypes = {
            "AppDatabaseMigrationValidation",
            "AppSchemaMigrationValidation",
            "AppDataMigrationValidation",
            "CustomDatabaseMigrationValidation"
        };

        public static readonly string[] DatabaseMigrationPerformanceMetrics = {
            "DatabaseMigrationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseMigrationValidationTimeMinutes = 20;
        public const int MaxDatabaseMigrationMemoryValidationTimeMinutes = 10;
        public const int MaxDatabaseMigrationCpuValidationTimeMinutes = 12;
        public const int MaxDatabaseMigrationBatteryValidationTimeMinutes = 8;
        public const int MaxDatabaseMigrationNetworkValidationTimeMinutes = 8;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de sauvegarde de base de données
    /// </summary>
    public static class DatabaseBackupPerformance
    {
        public const int MaxDatabaseBackupTimeSeconds = 6;
        public const int MaxDatabaseBackupMemoryMB = 45;
        public const int MaxDatabaseBackupCpuPercentage = 30;
        public const int MaxDatabaseBackupBatteryPercentage = 3;
        public const int MaxDatabaseBackupNetworkMB = 4;

        public static readonly string[] DatabaseBackupTypes = {
            "AppDatabaseBackup",
            "AppFullBackup",
            "AppIncrementalBackup",
            "CustomDatabaseBackup"
        };

        public static readonly string[] DatabaseBackupComponents = {
            "FullBackup",
            "IncrementalBackup",
            "CustomDatabaseBackup"
        };

        public static readonly string[] DatabaseBackupValidationTypes = {
            "AppDatabaseBackupValidation",
            "AppFullBackupValidation",
            "AppIncrementalBackupValidation",
            "CustomDatabaseBackupValidation"
        };

        public static readonly string[] DatabaseBackupPerformanceMetrics = {
            "DatabaseBackupTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseBackupValidationTimeMinutes = 25;
        public const int MaxDatabaseBackupMemoryValidationTimeMinutes = 12;
        public const int MaxDatabaseBackupCpuValidationTimeMinutes = 15;
        public const int MaxDatabaseBackupBatteryValidationTimeMinutes = 10;
        public const int MaxDatabaseBackupNetworkValidationTimeMinutes = 10;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de restauration de base de données
    /// </summary>
    public static class DatabaseRestorePerformance
    {
        public const int MaxDatabaseRestoreTimeSeconds = 7;
        public const int MaxDatabaseRestoreMemoryMB = 50;
        public const int MaxDatabaseRestoreCpuPercentage = 35;
        public const int MaxDatabaseRestoreBatteryPercentage = 3.5;
        public const int MaxDatabaseRestoreNetworkMB = 4.5;

        public static readonly string[] DatabaseRestoreTypes = {
            "AppDatabaseRestore",
            "AppFullRestore",
            "AppIncrementalRestore",
            "CustomDatabaseRestore"
        };

        public static readonly string[] DatabaseRestoreComponents = {
            "FullRestore",
            "IncrementalRestore",
            "CustomDatabaseRestore"
        };

        public static readonly string[] DatabaseRestoreValidationTypes = {
            "AppDatabaseRestoreValidation",
            "AppFullRestoreValidation",
            "AppIncrementalRestoreValidation",
            "CustomDatabaseRestoreValidation"
        };

        public static readonly string[] DatabaseRestorePerformanceMetrics = {
            "DatabaseRestoreTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseRestoreValidationTimeMinutes = 30;
        public const int MaxDatabaseRestoreMemoryValidationTimeMinutes = 15;
        public const int MaxDatabaseRestoreCpuValidationTimeMinutes = 18;
        public const int MaxDatabaseRestoreBatteryValidationTimeMinutes = 12;
        public const int MaxDatabaseRestoreNetworkValidationTimeMinutes = 12;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'optimisation de base de données
    /// </summary>
    public static class DatabaseOptimizationPerformance
    {
        public const int MaxDatabaseOptimizationTimeSeconds = 3.5;
        public const int MaxDatabaseOptimizationMemoryMB = 32;
        public const int MaxDatabaseOptimizationCpuPercentage = 22;
        public const int MaxDatabaseOptimizationBatteryPercentage = 1.8;
        public const int MaxDatabaseOptimizationNetworkMB = 2.5;

        public static readonly string[] DatabaseOptimizationTypes = {
            "AppDatabaseOptimization",
            "AppQueryOptimization",
            "AppIndexOptimization",
            "CustomDatabaseOptimization"
        };

        public static readonly string[] DatabaseOptimizationComponents = {
            "QueryOptimization",
            "IndexOptimization",
            "CustomDatabaseOptimization"
        };

        public static readonly string[] DatabaseOptimizationValidationTypes = {
            "AppDatabaseOptimizationValidation",
            "AppQueryOptimizationValidation",
            "AppIndexOptimizationValidation",
            "CustomDatabaseOptimizationValidation"
        };

        public static readonly string[] DatabaseOptimizationPerformanceMetrics = {
            "DatabaseOptimizationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDatabaseOptimizationValidationTimeMinutes = 18;
        public const int MaxDatabaseOptimizationMemoryValidationTimeMinutes = 9;
        public const int MaxDatabaseOptimizationCpuValidationTimeMinutes = 11;
        public const int MaxDatabaseOptimizationBatteryValidationTimeMinutes = 7;
        public const int MaxDatabaseOptimizationNetworkValidationTimeMinutes = 7;
    }
}