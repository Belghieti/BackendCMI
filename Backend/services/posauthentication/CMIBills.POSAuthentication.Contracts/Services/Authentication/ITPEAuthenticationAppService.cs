using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

using Volo.Abp.Application.Dtos;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Interface pour le service d'authentification TPE sans mot de passe
    /// Gère le processus challenge-response cryptographique RSA 2048 bits
    /// </summary>
    public interface ITPEAuthenticationAppService : IApplicationService
    {
        /// <summary>
        /// Initie le processus d'authentification pour un terminal
        /// Génère un challenge cryptographique basé sur l'empreinte matérielle
        /// </summary>
        /// <param name="terminalId">ID du terminal à authentifier</param>
        /// <param name="input">Données d'initiation (empreinte, clé publique, type de challenge)</param>
        /// <returns>Challenge généré avec données à signer</returns>
        Task<AuthenticationInitiationResultDto> InitiateAuthenticationAsync(
            Guid terminalId, 
            AuthenticationInitiationRequestDto input);

        /// <summary>
        /// Complète le processus d'authentification
        /// Vérifie la signature RSA du challenge par le terminal
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="input">Signature du challenge et données de validation</param>
        /// <returns>Résultat de l'authentification avec token de session</returns>
        Task<AuthenticationResultDto> CompleteAuthenticationAsync(
            Guid terminalId,
            AuthenticationCompletionRequestDto input);

        /// <summary>
        /// Lighter SoftPOS login. Verifies the terminal is a SoftPOS, binds the device on first login,
        /// and issues the same session token complete-auth returns (with clientType=SoftPOS), skipping
        /// the RSA challenge-response. Physical terminals continue to use initiate/complete-auth.
        /// </summary>
        /// <param name="input">Terminal reference + device info to bind.</param>
        /// <returns>Authentication result with the session token.</returns>
        Task<AuthenticationResultDto> SoftPosLoginAsync(SoftPosLoginRequestDto input);

        /// <summary>
        /// Vérifie l'intégrité matérielle du terminal
        /// Compare l'empreinte actuelle avec celle stockée
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="input">Empreinte actuelle et caractéristiques device</param>
        /// <returns>Résultat de vérification avec niveau de confiance</returns>
        Task<HardwareVerificationResultDto> VerifyHardwareAsync(
            Guid terminalId, 
            HardwareVerificationRequestDto input);

        /// <summary>
        /// Rafraîchit les clés cryptographiques RSA du terminal
        /// Processus de rotation sécurisée avec validation de signature
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="input">Nouvelle clé publique et signature de validation</param>
        /// <returns>Résultat du rafraîchissement avec informations de la nouvelle clé</returns>
        Task<KeyRefreshResultDto> RefreshKeysAsync(
            Guid terminalId, 
            KeyRefreshRequestDto input);

        /// <summary>
        /// Valide une session d'authentification existante
        /// Vérifie la validité du token et les permissions
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="sessionToken">Token de session à valider</param>
        /// <returns>Résultat de validation avec informations de session</returns>
        Task<AuthenticationResultDto> ValidateSessionAsync(
            Guid terminalId, 
            string sessionToken);

        /// <summary>
        /// Révoque une session d'authentification
        /// Invalide le token et termine la session
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="sessionToken">Token de session à révoquer</param>
        /// <returns>Task</returns>
        Task RevokeSessionAsync(
            Guid terminalId, 
            string sessionToken);

        /// <summary>
        /// Révoque toutes les sessions actives d'un terminal
        /// Utilisé en cas de compromission ou changement de clés
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <returns>Nombre de sessions révoquées</returns>
        Task<int> RevokeAllSessionsAsync(Guid terminalId);

        /// <summary>
        /// The terminal's live sessions, projected (never the raw SessionTokenInfo, which carries the
        /// session token). Exposed over HTTP only through TPEAuthenticationController, which holds the
        /// permission check.
        /// </summary>
        Task<ListResultDto<TerminalSessionDto>> GetActiveSessionsAsync(Guid terminalId);

        /// <summary>
        /// Génère un challenge de test pour validation
        /// Utilisé pour les tests de connectivité et d'intégrité
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="challengeType">Type de challenge à générer</param>
        /// <returns>Challenge de test</returns>
        Task<AuthenticationInitiationResultDto> GenerateTestChallengeAsync(
            Guid terminalId, 
            string challengeType);
    }
}
 