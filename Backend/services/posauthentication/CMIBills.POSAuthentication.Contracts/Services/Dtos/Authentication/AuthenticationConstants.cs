namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Constantes pour les statuts et types d'authentification
    /// </summary>
    public static class AuthChallengeStatus
    {
        public const string Pending = "PENDING";
        public const string Completed = "COMPLETED";
        public const string Failed = "FAILED";
        public const string Expired = "EXPIRED";
        public const string Cancelled = "CANCELLED";
    }

    /// <summary>
    /// Types de challenges supportés
    /// </summary>
    public static class ChallengeType
    {
        public const string RsaSignature = "RSA_SIGNATURE";
        public const string Biometric = "BIOMETRIC";
        public const string Otp = "OTP";
        public const string HardwareVerification = "HARDWARE_VERIFICATION";
        public const string NonceChallenge = "NONCE_CHALLENGE";
    }

    /// <summary>
    /// Niveaux de vérification
    /// </summary>
    public static class VerificationLevel
    {
        public const string Basic = "BASIC";
        public const string Standard = "STANDARD";
        public const string Strict = "STRICT";
    }

    /// <summary>
    /// Raisons de changement de clé
    /// </summary>
    public static class KeyChangeReason
    {
        public const string Rotation = "ROTATION";
        public const string Compromised = "COMPROMISED";
        public const string FactoryReset = "FACTORY_RESET";
        public const string AdminRequest = "ADMIN_REQUEST";
    }

    /// <summary>
    /// Niveaux de confiance
    /// </summary>
    public static class TrustLevel
    {
        public const string High = "HIGH";
        public const string Medium = "MEDIUM";
        public const string Low = "LOW";
        public const string Critical = "CRITICAL";
    }

    /// <summary>
    /// Types d'événements de sécurité
    /// </summary>
    public static class SecurityEventType
    {
        public const string AuthenticationSuccess = "AUTHENTICATION_SUCCESS";
        public const string AuthenticationFailure = "AUTHENTICATION_FAILURE";
        public const string KeyRotation = "KEY_ROTATION";
        public const string HardwareCompromised = "HARDWARE_COMPROMISED";
        public const string SessionExpired = "SESSION_EXPIRED";
        public const string UnauthorizedAccess = "UNAUTHORIZED_ACCESS";
    }

    /// <summary>
    /// Priorités d'événements de sécurité
    /// </summary>
    public static class SecurityEventPriority
    {
        public const string Low = "LOW";
        public const string Medium = "MEDIUM";
        public const string High = "HIGH";
        public const string Critical = "CRITICAL";
    }

    /// <summary>
    /// Opérations sur tokens temporaires
    /// </summary>
    public static class TemporaryTokenOperation
    {
        public const string MerchantChange = "MERCHANT_CHANGE";
        public const string KeyRotation = "KEY_ROTATION";
        public const string HardwareVerification = "HARDWARE_VERIFICATION";
        public const string AdminAccess = "ADMIN_ACCESS";
        public const string MaintenanceMode = "MAINTENANCE_MODE";
    }

    /// <summary>
    /// Permissions pour terminaux
    /// </summary>
    public static class TerminalPermissions
    {
        public const string Authenticate = "TERMINAL_AUTHENTICATE";
        public const string ProcessPayment = "TERMINAL_PROCESS_PAYMENT";
        public const string ViewTransactions = "TERMINAL_VIEW_TRANSACTIONS";
        public const string ChangeMerchant = "TERMINAL_CHANGE_MERCHANT";
        public const string RotateKeys = "TERMINAL_ROTATE_KEYS";
        public const string AccessAdmin = "TERMINAL_ACCESS_ADMIN";
    }
}
 