using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Interface pour la gestion des tokens de session d'authentification TPE
    /// Gère la génération, validation, et révocation des tokens JWT
    /// </summary>
    public interface ISessionTokenService
    {
        /// <summary>
        /// Génère un nouveau token de session pour un terminal
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="expirationHours">Durée de validité en heures</param>
        /// <param name="additionalClaims">Claims additionnels à inclure</param>
        /// <returns>Informations du token de session</returns>
        Task<SessionTokenInfo> GenerateSessionTokenAsync(
            Guid terminalId, 
            int expirationHours, 
            Dictionary<string, string>? additionalClaims = null);

        /// <summary>
        /// Valide un token de session existant
        /// </summary>
        /// <param name="token">Token JWT à valider</param>
        /// <returns>Informations de session si valide, null sinon</returns>
        Task<SessionTokenInfo?> ValidateTokenAsync(string token);

        /// <summary>
        /// Révoque un token de session spécifique
        /// </summary>
        /// <param name="token">Token à révoquer</param>
        /// <returns>True si révoqué avec succès</returns>
        Task<bool> RevokeTokenAsync(string token);

        /// <summary>
        /// Révoque tous les tokens actifs pour un terminal
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <returns>Nombre de tokens révoqués</returns>
        Task<int> RevokeAllTokensForTerminalAsync(Guid terminalId);

        /// <summary>
        /// Vérifie si un token est dans la liste noire (révoqué)
        /// </summary>
        /// <param name="tokenId">ID unique du token</param>
        /// <returns>True si le token est révoqué</returns>
        Task<bool> IsTokenBlacklistedAsync(Guid tokenId);

        /// <summary>
        /// Rafraîchit un token de session proche de l'expiration
        /// </summary>
        /// <param name="token">Token à rafraîchir</param>
        /// <param name="extensionHours">Heures d'extension</param>
        /// <returns>Nouveau token de session</returns>
        Task<SessionTokenInfo> RefreshTokenAsync(string token, int extensionHours);

        /// <summary>
        /// Obtient les informations de session sans validation complète
        /// </summary>
        /// <param name="token">Token JWT</param>
        /// <returns>Informations de session (même si expiré)</returns>
        Task<SessionTokenInfo?> GetTokenInfoAsync(string token);

        /// <summary>
        /// Liste tous les tokens actifs pour un terminal
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <returns>Liste des tokens actifs</returns>
        Task<List<SessionTokenInfo>> GetActiveTokensForTerminalAsync(Guid terminalId);

        /// <summary>
        /// Nettoie les tokens expirés de la liste noire
        /// </summary>
        /// <param name="olderThanHours">Nettoyer les tokens expirés depuis X heures</param>
        /// <returns>Nombre de tokens nettoyés</returns>
        Task<int> CleanupExpiredTokensAsync(int olderThanHours = 24);

        /// <summary>
        /// Génère un token temporaire pour les opérations spéciales
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="operation">Opération autorisée</param>
        /// <param name="expirationMinutes">Durée en minutes (max 60)</param>
        /// <returns>Token temporaire</returns>
        Task<SessionTokenInfo> GenerateTemporaryTokenAsync(
            Guid terminalId, 
            string operation, 
            int expirationMinutes);
    }


}
 