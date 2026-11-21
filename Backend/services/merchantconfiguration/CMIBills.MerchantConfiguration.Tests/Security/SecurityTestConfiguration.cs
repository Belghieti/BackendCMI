using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace CMIBills.MerchantConfiguration.Tests.Security;

/// <summary>
/// Configuration des tests de sécurité pour le service Merchant Configuration
/// Définit les paramètres et configurations spécifiques aux tests de sécurité
/// </summary>
public static class SecurityTestConfiguration
{
    /// <summary>
    /// Configuration des tests d'authentification
    /// </summary>
    public static class Authentication
    {
        public const int MaxPasswordLength = 128;
        public const int MinPasswordLength = 8;
        public const int MaxLoginAttempts = 5;
        public const int LockoutDurationMinutes = 15;
        public const int SessionTimeoutMinutes = 30;
        public const int RefreshTokenExpirationDays = 7;
        public const int AccessTokenExpirationMinutes = 60;

        public static readonly string[] StrongPasswordPatterns = {
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)[A-Za-z\d@$!%*?&]{8,}$"
        };

        public static readonly string[] WeakPasswordPatterns = {
            @"^[a-zA-Z]+$", // Only letters
            @"^[0-9]+$", // Only numbers
            @"^.{1,7}$", // Too short
            @"^password$", // Common password
            @"^123456$", // Sequential numbers
            @"^qwerty$" // Keyboard pattern
        };
    }

    /// <summary>
    /// Configuration des tests d'autorisation
    /// </summary>
    public static class Authorization
    {
        public static readonly string[] AdminRoles = { "Admin", "SuperAdmin", "SystemAdmin" };
        public static readonly string[] UserRoles = { "User", "Merchant", "Operator" };
        public static readonly string[] GuestRoles = { "Guest", "Anonymous" };

        public static readonly Dictionary<string, string[]> RolePermissions = new()
        {
            { "Admin", new[] { "Read", "Write", "Delete", "Manage" } },
            { "User", new[] { "Read", "Write" } },
            { "Guest", new[] { "Read" } }
        };

        public const int MaxPermissionDepth = 10;
        public const int MaxRoleHierarchyLevels = 5;
    }

    /// <summary>
    /// Configuration des tests de validation des données
    /// </summary>
    public static class DataValidation
    {
        public static readonly string[] SqlInjectionPatterns = {
            "'; DROP TABLE Users; --",
            "' OR '1'='1",
            "'; INSERT INTO Users VALUES ('hacker', 'password'); --",
            "UNION SELECT * FROM Users",
            "'; EXEC xp_cmdshell('dir'); --"
        };

        public static readonly string[] XssPatterns = {
            "<script>alert('XSS')</script>",
            "javascript:alert('XSS')",
            "<img src=x onerror=alert('XSS')>",
            "<svg onload=alert('XSS')>",
            "';alert('XSS');//"
        };

        public static readonly string[] PathTraversalPatterns = {
            "../../../etc/passwd",
            "..\\..\\..\\windows\\system32\\drivers\\etc\\hosts",
            "....//....//....//etc/passwd",
            "%2e%2e%2f%2e%2e%2f%2e%2e%2fetc%2fpasswd"
        };

        public static readonly string[] CommandInjectionPatterns = {
            "; ls -la",
            "| whoami",
            "& dir",
            "` cat /etc/passwd`",
            "$(id)"
        };
    }

    /// <summary>
    /// Configuration des tests de chiffrement
    /// </summary>
    public static class Encryption
    {
        public const int MinKeySize = 128;
        public const int MaxKeySize = 4096;
        public const int DefaultKeySize = 256;
        public const int KeyRotationDays = 90;
        public const int MaxKeyAgeDays = 365;

        public static readonly string[] SupportedAlgorithms = {
            "AES-256-CBC",
            "AES-256-GCM",
            "RSA-2048",
            "RSA-4096",
            "ECDSA-P256",
            "ECDSA-P384"
        };

        public static readonly string[] WeakAlgorithms = {
            "DES",
            "3DES",
            "MD5",
            "SHA1",
            "RC4"
        };
    }

    /// <summary>
    /// Configuration des tests de communication sécurisée
    /// </summary>
    public static class SecureCommunication
    {
        public const int MinTlsVersion = 12; // TLS 1.2
        public const int MaxTlsVersion = 13; // TLS 1.3
        public const int HttpsPort = 443;
        public const int HttpPort = 80;

        public static readonly string[] SecureCiphers = {
            "TLS_AES_256_GCM_SHA384",
            "TLS_CHACHA20_POLY1305_SHA256",
            "TLS_AES_128_GCM_SHA256"
        };

        public static readonly string[] WeakCiphers = {
            "TLS_RSA_WITH_RC4_128_SHA",
            "TLS_RSA_WITH_3DES_EDE_CBC_SHA",
            "TLS_NULL_WITH_NULL_NULL"
        };

        public const int CertificateValidityDays = 365;
        public const int CertificateRenewalDays = 30;
    }

    /// <summary>
    /// Configuration des tests de gestion des sessions
    /// </summary>
    public static class SessionManagement
    {
        public const int MaxConcurrentSessions = 1000;
        public const int SessionTimeoutMinutes = 30;
        public const int IdleTimeoutMinutes = 15;
        public const int AbsoluteTimeoutMinutes = 480; // 8 hours
        public const int SessionRefreshIntervalMinutes = 5;

        public static readonly string[] SessionSecurityHeaders = {
            "Set-Cookie",
            "X-Frame-Options",
            "X-Content-Type-Options",
            "X-XSS-Protection",
            "Strict-Transport-Security"
        };
    }

    /// <summary>
    /// Configuration des tests de protection CSRF
    /// </summary>
    public static class CsrfProtection
    {
        public const int TokenLength = 32;
        public const int TokenExpirationMinutes = 30;
        public const int MaxTokenAgeMinutes = 60;

        public static readonly string[] CsrfHeaders = {
            "X-CSRF-Token",
            "X-Requested-With",
            "X-CSRFToken"
        };

        public static readonly string[] SafeMethods = { "GET", "HEAD", "OPTIONS" };
        public static readonly string[] UnsafeMethods = { "POST", "PUT", "DELETE", "PATCH" };
    }

    /// <summary>
    /// Configuration des tests de protection contre les attaques par force brute
    /// </summary>
    public static class BruteForceProtection
    {
        public const int MaxFailedAttempts = 5;
        public const int LockoutDurationMinutes = 15;
        public const int ProgressiveDelaySeconds = 30;
        public const int MaxProgressiveDelayMinutes = 15;

        public static readonly Dictionary<string, int> AttemptThresholds = new()
        {
            { "Login", 5 },
            { "PasswordReset", 3 },
            { "AccountUnlock", 3 },
            { "TwoFactorAuth", 3 }
        };
    }

    /// <summary>
    /// Configuration des tests de protection contre les attaques par déni de service
    /// </summary>
    public static class DosProtection
    {
        public const int MaxRequestsPerMinute = 100;
        public const int MaxRequestsPerHour = 1000;
        public const int MaxConcurrentConnections = 100;
        public const int RateLimitWindowMinutes = 1;

        public static readonly Dictionary<string, int> EndpointLimits = new()
        {
            { "/api/merchant-configuration/actors", 50 },
            { "/api/merchant-configuration/billers", 30 },
            { "/api/merchant-configuration/bills", 100 },
            { "/api/merchant-configuration/auth/login", 10 }
        };
    }

    /// <summary>
    /// Configuration des tests de protection des données sensibles
    /// </summary>
    public static class SensitiveDataProtection
    {
        public static readonly string[] SensitiveFields = {
            "Password",
            "CreditCardNumber",
            "SocialSecurityNumber",
            "BankAccountNumber",
            "PersonalIdentificationNumber",
            "BiometricData",
            "HealthInformation"
        };

        public static readonly string[] PiiFields = {
            "FirstName",
            "LastName",
            "Email",
            "PhoneNumber",
            "Address",
            "DateOfBirth",
            "NationalId"
        };

        public const int DataRetentionDays = 1095; // 3 years
        public const int AuditLogRetentionDays = 2555; // 7 years
    }

    /// <summary>
    /// Configuration des tests de conformité réglementaire
    /// </summary>
    public static class Compliance
    {
        public const int GdprDataRetentionDays = 1095; // 3 years
        public const int GdprAuditLogRetentionDays = 2555; // 7 years
        public const int GdprConsentValidityDays = 365;
        public const int GdprDataPortabilityDays = 30;

        public static readonly string[] GdprRights = {
            "RightToAccess",
            "RightToRectification",
            "RightToErasure",
            "RightToRestrictProcessing",
            "RightToDataPortability",
            "RightToObject"
        };

        public const int PciDssDataRetentionDays = 365;
        public const int PciDssAuditLogRetentionDays = 1095; // 3 years
        public const int PciDssVulnerabilityScanDays = 90;
    }

    /// <summary>
    /// Configuration des tests de sécurité des API
    /// </summary>
    public static class ApiSecurity
    {
        public const int MaxRequestSizeBytes = 10485760; // 10MB
        public const int MaxResponseSizeBytes = 104857600; // 100MB
        public const int MaxRequestTimeoutSeconds = 30;
        public const int MaxConcurrentRequests = 100;

        public static readonly string[] RequiredSecurityHeaders = {
            "X-Content-Type-Options: nosniff",
            "X-Frame-Options: DENY",
            "X-XSS-Protection: 1; mode=block",
            "Strict-Transport-Security: max-age=31536000; includeSubDomains",
            "Content-Security-Policy: default-src 'self'"
        };

        public static readonly string[] ForbiddenHeaders = {
            "X-Forwarded-Host",
            "X-Forwarded-Proto",
            "X-Real-IP",
            "X-Original-URL"
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des bases de données
    /// </summary>
    public static class DatabaseSecurity
    {
        public const int MaxConnectionPoolSize = 100;
        public const int ConnectionTimeoutSeconds = 30;
        public const int CommandTimeoutSeconds = 60;
        public const int MaxRetryAttempts = 3;

        public static readonly string[] DatabaseUsers = {
            "app_user",
            "readonly_user",
            "admin_user"
        };

        public static readonly Dictionary<string, string[]> UserPermissions = new()
        {
            { "app_user", new[] { "SELECT", "INSERT", "UPDATE" } },
            { "readonly_user", new[] { "SELECT" } },
            { "admin_user", new[] { "SELECT", "INSERT", "UPDATE", "DELETE", "CREATE", "DROP" } }
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des fichiers
    /// </summary>
    public static class FileSecurity
    {
        public const int MaxFileSizeBytes = 10485760; // 10MB
        public const int MaxFilesPerRequest = 10;
        public const int MaxTotalSizeBytes = 104857600; // 100MB

        public static readonly string[] AllowedFileExtensions = {
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg",
            ".txt", ".csv", ".xml", ".json"
        };

        public static readonly string[] ForbiddenFileExtensions = {
            ".exe", ".bat", ".cmd", ".com", ".pif", ".scr", ".vbs", ".js",
            ".jar", ".war", ".ear", ".zip", ".rar", ".7z", ".tar", ".gz"
        };

        public static readonly string[] AllowedMimeTypes = {
            "application/pdf",
            "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "image/jpeg",
            "image/png",
            "text/plain",
            "text/csv",
            "application/json"
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des logs
    /// </summary>
    public static class LoggingSecurity
    {
        public const int LogRetentionDays = 90;
        public const int AuditLogRetentionDays = 2555; // 7 years
        public const int MaxLogFileSizeMB = 100;
        public const int MaxLogFiles = 10;

        public static readonly string[] SensitiveLogPatterns = {
            "password",
            "creditcard",
            "ssn",
            "bankaccount",
            "pin",
            "token",
            "secret",
            "key"
        };

        public static readonly string[] RequiredLogFields = {
            "Timestamp",
            "Level",
            "Message",
            "UserId",
            "SessionId",
            "RequestId",
            "IpAddress",
            "UserAgent"
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des caches
    /// </summary>
    public static class CacheSecurity
    {
        public const int DefaultCacheExpirationMinutes = 60;
        public const int MaxCacheSizeMB = 1000;
        public const int CacheCleanupIntervalMinutes = 30;

        public static readonly string[] SensitiveCacheKeys = {
            "user:password",
            "user:token",
            "user:session",
            "payment:card",
            "payment:account"
        };

        public static readonly string[] CacheSecurityHeaders = {
            "Cache-Control",
            "Pragma",
            "Expires",
            "ETag",
            "Last-Modified"
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des messages
    /// </summary>
    public static class MessageSecurity
    {
        public const int MaxMessageSizeBytes = 1048576; // 1MB
        public const int MaxMessagesPerMinute = 100;
        public const int MessageRetentionDays = 30;

        public static readonly string[] MessageSecurityHeaders = {
            "Message-Id",
            "Message-Type",
            "Message-Source",
            "Message-Destination",
            "Message-Timestamp",
            "Message-Signature"
        };

        public static readonly string[] RequiredMessageFields = {
            "Id",
            "Type",
            "Source",
            "Destination",
            "Timestamp",
            "Signature",
            "Encryption"
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des notifications
    /// </summary>
    public static class NotificationSecurity
    {
        public const int MaxNotificationsPerUser = 100;
        public const int NotificationRetentionDays = 30;
        public const int MaxNotificationSizeBytes = 10240; // 10KB

        public static readonly string[] NotificationTypes = {
            "Email",
            "SMS",
            "Push",
            "InApp",
            "Webhook"
        };

        public static readonly string[] SensitiveNotificationFields = {
            "PersonalInformation",
            "FinancialData",
            "HealthData",
            "BiometricData",
            "LocationData"
        };
    }

    /// <summary>
    /// Configuration des tests de sécurité des intégrations
    /// </summary>
    public static class IntegrationSecurity
    {
        public const int MaxIntegrationTimeoutSeconds = 30;
        public const int MaxRetryAttempts = 3;
        public const int CircuitBreakerThreshold = 5;

        public static readonly string[] SecureProtocols = {
            "HTTPS",
            "WSS",
            "TLS",
            "SSL"
        };

        public static readonly string[] InsecureProtocols = {
            "HTTP",
            "WS",
            "FTP",
            "Telnet"
        };
    }
}
