using System;
using System.Collections.Generic;
using System.Linq;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Informations complètes sur un token de session TPE
    /// Utilisé pour le cache et la gestion des sessions actives
    /// </summary>
    public class SessionTokenInfo
    {
        /// <summary>
        /// Identifiant unique du token
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Token JWT signé
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Identifiant du terminal associé
        /// </summary>
        public Guid TerminalId { get; set; }

        /// <summary>
        /// Date/heure de création du token
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Date/heure d'expiration du token
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Date/heure de dernière utilisation
        /// </summary>
        public DateTime? LastUsedAt { get; set; }

        /// <summary>
        /// Statut actuel du token
        /// </summary>
        public SessionTokenStatus Status { get; set; }

        /// <summary>
        /// Type de token (Standard, Temporary, etc.)
        /// </summary>
        public string TokenType { get; set; } = SessionTokenType.Standard;

        /// <summary>
        /// Opération autorisée pour les tokens temporaires
        /// </summary>
        public string? AllowedOperation { get; set; }

        /// <summary>
        /// Claims additionnels du token
        /// </summary>
        public Dictionary<string, string> Claims { get; set; } = new();

        /// <summary>
        /// Nombre d'utilisations du token
        /// </summary>
        public int UsageCount { get; set; }

        /// <summary>
        /// Adresse IP de création (optionnel)
        /// </summary>
        public string? CreatedFromIp { get; set; }

        /// <summary>
        /// User-Agent de création (optionnel)
        /// </summary>
        public string? CreatedFromUserAgent { get; set; }

        /// <summary>
        /// Informations de géolocalisation (optionnel)
        /// </summary>
        public string? GeolocationInfo { get; set; }

        /// <summary>
        /// Niveau de confiance du token (HIGH, MEDIUM, LOW, CRITICAL)
        /// </summary>
        public string TrustLevel { get; set; } = AuthenticationConsts.TrustLevelMedium;

        /// <summary>
        /// Scope d'autorisation du token
        /// </summary>
        public string Scope { get; set; } = "terminal_authentication";

        /// <summary>
        /// Métadonnées additionnelles sous forme JSON
        /// </summary>
        public string? Metadata { get; set; }

        /// <summary>
        /// Indique si le token a été généré avec une authentification matérielle renforcée
        /// </summary>
        public bool IsHardwareAuthenticated { get; set; }

        /// <summary>
        /// Empreinte matérielle utilisée lors de la génération
        /// </summary>
        public string? HardwareFingerprint { get; set; }

        /// <summary>
        /// Version du protocole d'authentification utilisé
        /// </summary>
        public string ProtocolVersion { get; set; } = "1.0";

        /// <summary>
        /// Identifiant de la session parent (pour les tokens dérivés)
        /// </summary>
        public Guid? ParentSessionId { get; set; }

        /// <summary>
        /// Nombre maximum d'utilisations autorisées (0 = illimité)
        /// </summary>
        public int MaxUsageCount { get; set; } = 0;

        /// <summary>
        /// Propriétés calculées
        /// </summary>
        public bool IsExpired => ExpiresAt <= DateTime.UtcNow;
        public bool IsActive => Status == SessionTokenStatus.Active && !IsExpired;
        public TimeSpan TimeToExpiry => ExpiresAt - DateTime.UtcNow;
        public TimeSpan Age => DateTime.UtcNow - CreatedAt;
        public bool IsNearExpiry => TimeToExpiry.TotalMinutes <= 30;
        public bool HasExceededUsageLimit => MaxUsageCount > 0 && UsageCount >= MaxUsageCount;

        /// <summary>
        /// Constructeur par défaut
        /// </summary>
        public SessionTokenInfo()
        {
            CreatedAt = DateTime.UtcNow;
            Status = SessionTokenStatus.Active;
        }

        /// <summary>
        /// Constructeur avec paramètres essentiels
        /// </summary>
        public SessionTokenInfo(Guid terminalId, string token, DateTime expiresAt)
        {
            Id = Guid.NewGuid();
            TerminalId = terminalId;
            Token = token;
            ExpiresAt = expiresAt;
            CreatedAt = DateTime.UtcNow;
            Status = SessionTokenStatus.Active;
        }

        /// <summary>
        /// Met à jour les statistiques d'usage
        /// </summary>
        public void UpdateUsage()
        {
            LastUsedAt = DateTime.UtcNow;
            UsageCount++;
            
            if (HasExceededUsageLimit)
            {
                Status = SessionTokenStatus.UsageLimitExceeded;
            }
        }

        /// <summary>
        /// Marque le token comme révoqué
        /// </summary>
        public void Revoke()
        {
            Status = SessionTokenStatus.Revoked;
        }

        /// <summary>
        /// Valide la cohérence des données du token
        /// </summary>
        public bool IsValid()
        {
            var validTrustLevels = new[] { 
                AuthenticationConsts.TrustLevelLow, 
                AuthenticationConsts.TrustLevelMedium, 
                AuthenticationConsts.TrustLevelHigh, 
                AuthenticationConsts.TrustLevelCritical 
            };

            return !string.IsNullOrEmpty(Token) &&
                   TerminalId != Guid.Empty &&
                   ExpiresAt > CreatedAt &&
                   !string.IsNullOrEmpty(TokenType) &&
                   validTrustLevels.Contains(TrustLevel);
        }

        /// <summary>
        /// Ajoute un claim personnalisé
        /// </summary>
        public void AddClaim(string key, string value)
        {
            Claims[key] = value;
        }

        /// <summary>
        /// Récupère un claim spécifique
        /// </summary>
        public string? GetClaim(string key)
        {
            return Claims.TryGetValue(key, out var value) ? value : null;
        }

        /// <summary>
        /// Supprime un claim
        /// </summary>
        public bool RemoveClaim(string key)
        {
            return Claims.Remove(key);
        }

        /// <summary>
        /// Évalue le score de sécurité du token
        /// </summary>
        public int CalculateSecurityScore()
        {
            // Convertir le niveau de confiance string en score numérique
            var score = TrustLevel switch
            {
                AuthenticationConsts.TrustLevelCritical => 95,
                AuthenticationConsts.TrustLevelHigh => 85,
                AuthenticationConsts.TrustLevelMedium => 70,
                AuthenticationConsts.TrustLevelLow => 50,
                _ => 50
            };

            // Bonus pour l'authentification matérielle
            if (IsHardwareAuthenticated)
                score += 10;

            // Pénalité pour l'âge du token
            var ageDays = Age.TotalDays;
            if (ageDays > 7)
                score -= 15;
            else if (ageDays > 1)
                score -= 5;

            // Pénalité pour l'usage intensif
            if (UsageCount > 1000)
                score -= 10;
            else if (UsageCount > 100)
                score -= 5;

            // Pénalité si proche de l'expiration
            if (IsNearExpiry)
                score -= 10;

            return Math.Max(0, Math.Min(100, score));
        }



        /// <summary>
        /// Représentation textuelle pour le debugging
        /// </summary>
        public override string ToString()
        {
            return $"SessionToken[{Id:N}] Terminal: {TerminalId:N}, Status: {Status}, " +
                   $"Expires: {ExpiresAt:yyyy-MM-dd HH:mm:ss}, UsageCount: {UsageCount}, " +
                   $"TrustLevel: {TrustLevel}, Type: {TokenType}";
        }
    }

    /// <summary>
    /// Statuts possibles d'un token de session
    /// </summary>
    public enum SessionTokenStatus
    {
        /// <summary>
        /// Token actif et utilisable
        /// </summary>
        Active = 0,

        /// <summary>
        /// Token expiré naturellement
        /// </summary>
        Expired = 1,

        /// <summary>
        /// Token révoqué manuellement
        /// </summary>
        Revoked = 2,

        /// <summary>
        /// Token suspendu temporairement
        /// </summary>
        Suspended = 3,

        /// <summary>
        /// Token invalidé pour des raisons de sécurité
        /// </summary>
        SecurityInvalidated = 4,

        /// <summary>
        /// Limite d'usage dépassée
        /// </summary>
        UsageLimitExceeded = 5,

        /// <summary>
        /// Token remplacé par un nouveau
        /// </summary>
        Replaced = 6,

        /// <summary>
        /// Token en cours de création
        /// </summary>
        Pending = 7
    }

    /// <summary>
    /// Types de tokens de session
    /// </summary>
    public static class SessionTokenType
    {
        /// <summary>
        /// Token standard pour authentification normale
        /// </summary>
        public const string Standard = "standard";

        /// <summary>
        /// Token temporaire pour opérations spécifiques
        /// </summary>
        public const string Temporary = "temporary";

        /// <summary>
        /// Token de rafraîchissement
        /// </summary>
        public const string Refresh = "refresh";

        /// <summary>
        /// Token d'administrateur pour opérations privilégiées
        /// </summary>
        public const string Administrator = "administrator";

        /// <summary>
        /// Token de maintenance
        /// </summary>
        public const string Maintenance = "maintenance";

        /// <summary>
        /// Token d'urgence avec durée limitée
        /// </summary>
        public const string Emergency = "emergency";
    }
}
 