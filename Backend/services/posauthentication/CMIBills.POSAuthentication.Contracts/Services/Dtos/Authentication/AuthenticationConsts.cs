namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Constantes pour les DTOs d'authentification TPE
    /// </summary>
    public static class AuthenticationConsts
    {
        // Longueurs maximales pour HardwareImprint
        public const int HardwareImprintMaxLength = 512;
        public const int HardwareImprintMinLength = 32;

        // Longueurs pour clés RSA
        public const int PublicKeyMaxLength = 2048;
        public const int SignatureMaxLength = 1024;

        // Types de challenge
        public const int ChallengeTypeMaxLength = 50;
        public const string ChallengeTypeRsaSignature = "RSA_SIGNATURE";
        public const string ChallengeTypeBiometric = "BIOMETRIC";
        public const string ChallengeTypeComposite = "COMPOSITE";

        // Niveaux de sécurité
        public const int SecurityLevelMaxLength = 20;
        public const string SecurityLevelHigh = "HIGH";
        public const string SecurityLevelMedium = "MEDIUM";
        public const string SecurityLevelLow = "LOW";
        public const string SecurityLevelCritical = "CRITICAL";

        // Niveaux de confiance
        public const int TrustLevelMaxLength = 20;
        public const string TrustLevelHigh = "HIGH";
        public const string TrustLevelMedium = "MEDIUM";
        public const string TrustLevelLow = "LOW";
        public const string TrustLevelCritical = "CRITICAL";

        // Codes d'erreur
        public const int ErrorCodeMaxLength = 50;
        public const int ErrorMessageMaxLength = 500;

        // Raisons de changement de clé
        public const int KeyChangeReasonMaxLength = 50;
        public const string KeyChangeReasonRotation = "ROTATION";
        public const string KeyChangeReasonCompromised = "COMPROMISED";
        public const string KeyChangeReasonExpired = "EXPIRED";
        public const string KeyChangeReasonSecurityUpgrade = "SECURITY_UPGRADE";

        // Algorithmes cryptographiques
        public const int AlgorithmMaxLength = 20;
        public const string AlgorithmRsa2048 = "RSA-2048";
        public const string AlgorithmRsa4096 = "RSA-4096";

        // Tailles de clés supportées
        public const int MinKeySize = 2048;
        public const int MaxKeySize = 8192;
        public const int DefaultKeySize = 2048;

        // Formats de clés
        public const int FormatMaxLength = 10;
        public const string FormatPem = "PEM";
        public const string FormatDer = "DER";

        // Usages de clés
        public const int KeyUsageMaxLength = 50;
        public const string KeyUsageAuthentication = "AUTHENTICATION";
        public const string KeyUsageSigning = "SIGNING";
        public const string KeyUsageEncryption = "ENCRYPTION";

        // Statuts de clés
        public const int KeyStatusMaxLength = 20;
        public const string KeyStatusActive = "ACTIVE";
        public const string KeyStatusPending = "PENDING";
        public const string KeyStatusExpired = "EXPIRED";
        public const string KeyStatusRevoked = "REVOKED";

        // Niveaux de vérification hardware
        public const int VerificationLevelMaxLength = 20;
        public const string VerificationLevelBasic = "BASIC";
        public const string VerificationLevelStandard = "STANDARD";
        public const string VerificationLevelStrict = "STRICT";

        // Contextes de vérification
        public const int VerificationContextMaxLength = 50;
        public const string VerificationContextStartup = "STARTUP";
        public const string VerificationContextPeriodic = "PERIODIC";
        public const string VerificationContextSuspicious = "SUSPICIOUS";

        // Statuts d'intégrité
        public const int IntegrityStatusMaxLength = 20;
        public const string IntegrityStatusIntact = "INTACT";
        public const string IntegrityStatusCompromised = "COMPROMISED";
        public const string IntegrityStatusUnknown = "UNKNOWN";

        // Niveaux de risque
        public const int RiskLevelMaxLength = 20;
        public const string RiskLevelLow = "LOW";
        public const string RiskLevelMedium = "MEDIUM";
        public const string RiskLevelHigh = "HIGH";
        public const string RiskLevelCritical = "CRITICAL";

        // Timeouts
        public const int DefaultChallengeExpirationMinutes = 5;
        public const int DefaultSessionExpirationHours = 8;
        public const int DefaultGracePeriodMinutes = 30;

        // Limits
        public const int MaxPermissions = 50;
        public const int MaxDiscrepancies = 20;
        public const int MaxRecommendedActions = 10;
        public const int MaxSuspiciousApps = 100;

        // Caractéristiques device
        public const int SerialNumberMaxLength = 100;
        public const int MacAddressMaxLength = 17;
        public const int AndroidIdMaxLength = 64;
        public const int BuildFingerprintMaxLength = 255;
        public const int ImeiMaxLength = 15;
        public const int ManufacturerMaxLength = 50;
        public const int ModelMaxLength = 50;
        public const int AndroidVersionMaxLength = 20;
        public const int SecurityPatchLevelMaxLength = 20;
        public const int PublicKeyFingerprintMaxLength = 64;

        // Scores et rangées
        public const int MinSecurityScore = 0;
        public const int MaxSecurityScore = 100;
        public const int RecommendedMinSecurityScore = 70;
    }
}
 