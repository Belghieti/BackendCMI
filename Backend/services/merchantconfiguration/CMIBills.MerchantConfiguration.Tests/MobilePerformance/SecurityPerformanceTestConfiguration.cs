using System;
using System.Collections.Generic;

namespace CMIBills.MerchantConfiguration.Tests.MobilePerformance;

/// <summary>
/// Configuration des tests de performance mobile de sécurité pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de performance de sécurité mobile
/// </summary>
public static class SecurityPerformanceTestConfiguration
{
    /// <summary>
    /// Configuration des tests de performance mobile de chiffrement
    /// </summary>
    public static class EncryptionPerformance
    {
        public const int MaxEncryptionTimeSeconds = 2;
        public const int MaxEncryptionMemoryMB = 20;
        public const int MaxEncryptionCpuPercentage = 12;
        public const int MaxEncryptionBatteryPercentage = 1;
        public const int MaxEncryptionNetworkMB = 0.5;

        public static readonly string[] EncryptionTypes = {
            "AppEncryption",
            "AppAESEncryption",
            "AppRSAEncryption",
            "CustomEncryption"
        };

        public static readonly string[] EncryptionComponents = {
            "AESEncryption",
            "RSAEncryption",
            "CustomEncryption"
        };

        public static readonly string[] EncryptionValidationTypes = {
            "AppEncryptionValidation",
            "AppAESEncryptionValidation",
            "AppRSAEncryptionValidation",
            "CustomEncryptionValidation"
        };

        public static readonly string[] EncryptionPerformanceMetrics = {
            "EncryptionTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxEncryptionValidationTimeMinutes = 8;
        public const int MaxEncryptionMemoryValidationTimeMinutes = 4;
        public const int MaxEncryptionCpuValidationTimeMinutes = 5;
        public const int MaxEncryptionBatteryValidationTimeMinutes = 3;
        public const int MaxEncryptionNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'authentification
    /// </summary>
    public static class AuthenticationPerformance
    {
        public const int MaxAuthenticationTimeSeconds = 1.5;
        public const int MaxAuthenticationMemoryMB = 15;
        public const int MaxAuthenticationCpuPercentage = 8;
        public const int MaxAuthenticationBatteryPercentage = 0.6;
        public const int MaxAuthenticationNetworkMB = 0.8;

        public static readonly string[] AuthenticationTypes = {
            "AppAuthentication",
            "AppBiometricAuthentication",
            "AppTokenAuthentication",
            "CustomAuthentication"
        };

        public static readonly string[] AuthenticationComponents = {
            "BiometricAuthentication",
            "TokenAuthentication",
            "CustomAuthentication"
        };

        public static readonly string[] AuthenticationValidationTypes = {
            "AppAuthenticationValidation",
            "AppBiometricAuthenticationValidation",
            "AppTokenAuthenticationValidation",
            "CustomAuthenticationValidation"
        };

        public static readonly string[] AuthenticationPerformanceMetrics = {
            "AuthenticationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAuthenticationValidationTimeMinutes = 6;
        public const int MaxAuthenticationMemoryValidationTimeMinutes = 3;
        public const int MaxAuthenticationCpuValidationTimeMinutes = 4;
        public const int MaxAuthenticationBatteryValidationTimeMinutes = 2;
        public const int MaxAuthenticationNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile d'autorisation
    /// </summary>
    public static class AuthorizationPerformance
    {
        public const int MaxAuthorizationTimeSeconds = 1;
        public const int MaxAuthorizationMemoryMB = 10;
        public const int MaxAuthorizationCpuPercentage = 5;
        public const int MaxAuthorizationBatteryPercentage = 0.3;
        public const int MaxAuthorizationNetworkMB = 0.3;

        public static readonly string[] AuthorizationTypes = {
            "AppAuthorization",
            "AppRoleBasedAuthorization",
            "AppPermissionBasedAuthorization",
            "CustomAuthorization"
        };

        public static readonly string[] AuthorizationComponents = {
            "RoleBasedAuthorization",
            "PermissionBasedAuthorization",
            "CustomAuthorization"
        };

        public static readonly string[] AuthorizationValidationTypes = {
            "AppAuthorizationValidation",
            "AppRoleBasedAuthorizationValidation",
            "AppPermissionBasedAuthorizationValidation",
            "CustomAuthorizationValidation"
        };

        public static readonly string[] AuthorizationPerformanceMetrics = {
            "AuthorizationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxAuthorizationValidationTimeMinutes = 4;
        public const int MaxAuthorizationMemoryValidationTimeMinutes = 2;
        public const int MaxAuthorizationCpuValidationTimeMinutes = 2;
        public const int MaxAuthorizationBatteryValidationTimeMinutes = 1;
        public const int MaxAuthorizationNetworkValidationTimeMinutes = 1;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de validation de sécurité
    /// </summary>
    public static class SecurityValidationPerformance
    {
        public const int MaxSecurityValidationTimeSeconds = 1.2;
        public const int MaxSecurityValidationMemoryMB = 12;
        public const int MaxSecurityValidationCpuPercentage = 6;
        public const int MaxSecurityValidationBatteryPercentage = 0.4;
        public const int MaxSecurityValidationNetworkMB = 0.4;

        public static readonly string[] SecurityValidationTypes = {
            "AppSecurityValidation",
            "AppInputValidation",
            "AppOutputValidation",
            "CustomSecurityValidation"
        };

        public static readonly string[] SecurityValidationComponents = {
            "InputValidation",
            "OutputValidation",
            "CustomSecurityValidation"
        };

        public static readonly string[] SecurityValidationValidationTypes = {
            "AppSecurityValidationValidation",
            "AppInputValidationValidation",
            "AppOutputValidationValidation",
            "CustomSecurityValidationValidation"
        };

        public static readonly string[] SecurityValidationPerformanceMetrics = {
            "SecurityValidationTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxSecurityValidationValidationTimeMinutes = 5;
        public const int MaxSecurityValidationMemoryValidationTimeMinutes = 2;
        public const int MaxSecurityValidationCpuValidationTimeMinutes = 3;
        public const int MaxSecurityValidationBatteryValidationTimeMinutes = 2;
        public const int MaxSecurityValidationNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de gestion des clés
    /// </summary>
    public static class KeyManagementPerformance
    {
        public const int MaxKeyManagementTimeSeconds = 2.5;
        public const int MaxKeyManagementMemoryMB = 25;
        public const int MaxKeyManagementCpuPercentage = 15;
        public const int MaxKeyManagementBatteryPercentage = 1.2;
        public const int MaxKeyManagementNetworkMB = 1;

        public static readonly string[] KeyManagementTypes = {
            "AppKeyManagement",
            "AppKeyGeneration",
            "AppKeyStorage",
            "CustomKeyManagement"
        };

        public static readonly string[] KeyManagementComponents = {
            "KeyGeneration",
            "KeyStorage",
            "CustomKeyManagement"
        };

        public static readonly string[] KeyManagementValidationTypes = {
            "AppKeyManagementValidation",
            "AppKeyGenerationValidation",
            "AppKeyStorageValidation",
            "CustomKeyManagementValidation"
        };

        public static readonly string[] KeyManagementPerformanceMetrics = {
            "KeyManagementTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxKeyManagementValidationTimeMinutes = 10;
        public const int MaxKeyManagementMemoryValidationTimeMinutes = 5;
        public const int MaxKeyManagementCpuValidationTimeMinutes = 6;
        public const int MaxKeyManagementBatteryValidationTimeMinutes = 4;
        public const int MaxKeyManagementNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de sécurité réseau
    /// </summary>
    public static class NetworkSecurityPerformance
    {
        public const int MaxNetworkSecurityTimeSeconds = 1.8;
        public const int MaxNetworkSecurityMemoryMB = 18;
        public const int MaxNetworkSecurityCpuPercentage = 10;
        public const int MaxNetworkSecurityBatteryPercentage = 0.8;
        public const int MaxNetworkSecurityNetworkMB = 1.2;

        public static readonly string[] NetworkSecurityTypes = {
            "AppNetworkSecurity",
            "AppSSLSecurity",
            "AppCertificateSecurity",
            "CustomNetworkSecurity"
        };

        public static readonly string[] NetworkSecurityComponents = {
            "SSLSecurity",
            "CertificateSecurity",
            "CustomNetworkSecurity"
        };

        public static readonly string[] NetworkSecurityValidationTypes = {
            "AppNetworkSecurityValidation",
            "AppSSLSecurityValidation",
            "AppCertificateSecurityValidation",
            "CustomNetworkSecurityValidation"
        };

        public static readonly string[] NetworkSecurityPerformanceMetrics = {
            "NetworkSecurityTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxNetworkSecurityValidationTimeMinutes = 7;
        public const int MaxNetworkSecurityMemoryValidationTimeMinutes = 4;
        public const int MaxNetworkSecurityCpuValidationTimeMinutes = 4;
        public const int MaxNetworkSecurityBatteryValidationTimeMinutes = 3;
        public const int MaxNetworkSecurityNetworkValidationTimeMinutes = 3;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de sécurité des données
    /// </summary>
    public static class DataSecurityPerformance
    {
        public const int MaxDataSecurityTimeSeconds = 1.5;
        public const int MaxDataSecurityMemoryMB = 16;
        public const int MaxDataSecurityCpuPercentage = 9;
        public const int MaxDataSecurityBatteryPercentage = 0.7;
        public const int MaxDataSecurityNetworkMB = 0.6;

        public static readonly string[] DataSecurityTypes = {
            "AppDataSecurity",
            "AppDataProtection",
            "AppDataMasking",
            "CustomDataSecurity"
        };

        public static readonly string[] DataSecurityComponents = {
            "DataProtection",
            "DataMasking",
            "CustomDataSecurity"
        };

        public static readonly string[] DataSecurityValidationTypes = {
            "AppDataSecurityValidation",
            "AppDataProtectionValidation",
            "AppDataMaskingValidation",
            "CustomDataSecurityValidation"
        };

        public static readonly string[] DataSecurityPerformanceMetrics = {
            "DataSecurityTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxDataSecurityValidationTimeMinutes = 6;
        public const int MaxDataSecurityMemoryValidationTimeMinutes = 3;
        public const int MaxDataSecurityCpuValidationTimeMinutes = 4;
        public const int MaxDataSecurityBatteryValidationTimeMinutes = 2;
        public const int MaxDataSecurityNetworkValidationTimeMinutes = 2;
    }

    /// <summary>
    /// Configuration des tests de performance mobile de sécurité des API
    /// </summary>
    public static class ApiSecurityPerformance
    {
        public const int MaxApiSecurityTimeSeconds = 1.3;
        public const int MaxApiSecurityMemoryMB = 14;
        public const int MaxApiSecurityCpuPercentage = 7;
        public const int MaxApiSecurityBatteryPercentage = 0.5;
        public const int MaxApiSecurityNetworkMB = 0.7;

        public static readonly string[] ApiSecurityTypes = {
            "AppApiSecurity",
            "AppApiAuthentication",
            "AppApiAuthorization",
            "CustomApiSecurity"
        };

        public static readonly string[] ApiSecurityComponents = {
            "ApiAuthentication",
            "ApiAuthorization",
            "CustomApiSecurity"
        };

        public static readonly string[] ApiSecurityValidationTypes = {
            "AppApiSecurityValidation",
            "AppApiAuthenticationValidation",
            "AppApiAuthorizationValidation",
            "CustomApiSecurityValidation"
        };

        public static readonly string[] ApiSecurityPerformanceMetrics = {
            "ApiSecurityTime",
            "MemoryUsage",
            "CpuUsage",
            "BatteryUsage",
            "NetworkUsage"
        };

        public const int MaxApiSecurityValidationTimeMinutes = 5;
        public const int MaxApiSecurityMemoryValidationTimeMinutes = 3;
        public const int MaxApiSecurityCpuValidationTimeMinutes = 3;
        public const int MaxApiSecurityBatteryValidationTimeMinutes = 2;
        public const int MaxApiSecurityNetworkValidationTimeMinutes = 2;
    }
}