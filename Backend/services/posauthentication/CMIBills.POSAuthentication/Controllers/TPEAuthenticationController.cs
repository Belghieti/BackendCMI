using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using Volo.Abp.Domain.Repositories;

using Volo.Abp.Application.Dtos;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using Microsoft.AspNetCore.Http;
namespace CMIBills.POSAuthentication.Controllers
{
    /// <summary>
    /// Controller pour l'authentification TPE sans mot de passe
    /// Gère les 4 endpoints critiques du processus challenge-response RSA 2048 bits
    /// </summary>
    [Route("api/posauthentication/terminals")]
    [Area(POSAuthenticationRemoteServiceConsts.ModuleName)]
    [RemoteService(Name = POSAuthenticationRemoteServiceConsts.RemoteServiceName)]
    // These endpoints authenticate by RSA challenge-response / hardware imprint / device serial — not by a
    // cookie or form post — so ABP's auto-antiforgery (which returns 400 "RequestVerificationToken not present"
    // for cookie-context POSTs) is inapplicable and was breaking the login. Exempt the whole controller.
    [IgnoreAntiforgeryToken]
    public class TPEAuthenticationController : AbpController
    {
        private readonly ITPEAuthenticationAppService _tpeAuthenticationAppService;
        private readonly ITerminalRepository _terminalRepository;
        private readonly ITerminalsAppService _terminalsAppService;

        public TPEAuthenticationController(
            ITPEAuthenticationAppService tpeAuthenticationAppService,
            ITerminalRepository terminalRepository,
            ITerminalsAppService terminalsAppService)
        {
            _tpeAuthenticationAppService = tpeAuthenticationAppService;
            _terminalRepository = terminalRepository;
            _terminalsAppService = terminalsAppService;
        }

        /// <summary>
        /// Enregistre un nouveau terminal avec sa clé publique RSA
        /// POST /api/app/terminals
        /// </summary>
        /// <param name="input">Données d'enregistrement (code, description, empreinte, clé publique)</param>
        /// <returns>Terminal créé avec ID généré</returns>
        
        //[HttpPost]
        //// [Authorize(POSAuthenticationPermissions.Terminals.Create)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        //// [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        //public async Task<IActionResult> RegisterTerminalAsync([FromBody] TerminalRegistrationRequestDto input)
        //{
        //    var requestId = Guid.NewGuid();
        //    Logger.LogInformation("[{RequestId}] 🔐 START RegisterTerminal - Code: {Code}, Imprint: {ImprintLength} chars, PublicKey: {PublicKeyLength} chars", 
        //        requestId, input.Code, input.Imprint?.Length ?? 0, input.PublicKey?.Length ?? 0);
            
        //    try
        //    {
        //        Logger.LogDebug("[{RequestId}] 📝 Terminal registration details - Description: {Description}", 
        //            requestId, input.Description);
                
        //        Logger.LogDebug("[{RequestId}] 🔑 PublicKey preview: {PublicKeyPreview}...", 
        //            requestId, input.PublicKey?.Take(50) ?? "NULL");
                
        //        Logger.LogDebug("[{RequestId}] 🏷️ Hardware imprint preview: {ImprintPreview}...", 
        //            requestId, input.Imprint?.Take(50) ?? "NULL");


        //        // ✅ Vérifier l'unicité du numéro de série avant l'insertion
        //        Logger.LogDebug("[{RequestId}] 🔍 Checking if terminal with serial number {SerialNumber} already exists",
        //            requestId, input.Code);

        //        var existingTerminal = await _terminalRepository.FirstOrDefaultAsync(t => t.SerialNumber == input.Code);

        //        if (existingTerminal != null)
        //        {
        //            Logger.LogWarning("[{RequestId}] ❌ Terminal with serial number {SerialNumber} already exists with ID {ExistingTerminalId}",
        //                requestId, input.Code, existingTerminal.Id);

        //            return BadRequest(new
        //            {
        //                error = "TERMINAL_ALREADY_EXISTS",
        //                code = "DUPLICATE_Code",
        //                message = $"Un terminal avec le numéro '{input.Code}' existe déjà dans le système.",
        //                existingTerminalId = existingTerminal.Id.ToString(),
        //                serialNumber = input.Code
        //            });
        //        }

        //        Logger.LogDebug("[{RequestId}] ✅ Serial number {SerialNumber} is available, proceeding with registration",
        //            requestId, input.Code);

        //        // Créer un terminal réel en base de données pour le pilote
        //        var terminalId = Guid.NewGuid();
        //        var currentTime = DateTime.UtcNow;
        //        var defaultGuid = Guid.NewGuid(); // GUID par défaut pour les champs obligatoires

        //        // Créer l'entité Terminal avec des valeurs par défaut pour le pilote
        //        var terminal = new Terminal(
        //            id: terminalId,
        //            actorId: terminalId, // Valeur par défaut pour le pilote
        //            pdvId: defaultGuid, // Valeur par défaut pour le pilote  
        //            terminalBrandId: defaultGuid, // Valeur par défaut pour le pilote
        //            terminalModelId: defaultGuid, // Valeur par défaut pour le pilote
        //            terminalOsId: defaultGuid, // Valeur par défaut pour le pilote
        //            terminalTypeId: defaultGuid, // Valeur par défaut pour le pilote
        //            terminalCapacityId: defaultGuid, // Valeur par défaut pour le pilote
        //            terminalStatusId: defaultGuid, // Valeur par défaut pour le pilote
        //            serialNumber: input.Code, // Utiliser le code comme numéro de série
        //            installationDate: currentTime,
        //            lastActivity: currentTime,
        //            batteryLevel: 100, // Valeur par défaut pour le pilote
        //            signalStrength: 100, // Valeur par défaut pour le pilote
        //            temperature: 25.0, // Valeur par défaut pour le pilote
        //            uptime: 0, // Valeur par défaut pour le pilote
        //            lastRebootTime: currentTime,
        //            configurationHash: "PILOT_CONFIG_HASH", // Valeur par défaut pour le pilote
        //            imprint: input.Imprint,
        //            publicKey: input.PublicKey,
        //            parentActorId: defaultGuid, // Valeur par défaut pour le pilote
        //            macAddress: null, // Optionnel
        //            ipAddress: null // Optionnel
        //        );

        //        // Sauvegarder en base de données
        //        var savedTerminal = await _terminalRepository.InsertAsync(terminal);

        //        // Préparer la réponse compatible avec l'application Android
        //        var response = new
        //        {
        //            Id = savedTerminal.Id.ToString(),
        //            Code = input.Code,
        //            Description = input.Description,
        //            Imprint = input.Imprint,
        //            PublicKey = input.PublicKey,
        //            IsActive = !savedTerminal.IsDeleted,
        //            CreationTime = savedTerminal.CreationTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
        //            RegistrationComplete = true,
        //            Message = "Terminal enregistré avec succès en base de données"
        //        };

        //        // Log de sécurité pour audit
        //        Logger.LogInformation("Terminal registered successfully with ID {TerminalId} and code {Code} in database", 
        //            savedTerminal.Id, input.Code);

        //        return Ok(response);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.LogError(ex, "Failed to register terminal with code {Code}", input.Code);
        //        return BadRequest(new { 
        //            error = "Erreur lors de l'enregistrement du terminal", 
        //            details = ex.Message 
        //        });
        //    }
        //}

        /// <summary>
        /// Vérifie un terminal par code et PDV/statut, met à jour l'empreinte et la clé publique,
        /// et retourne le terminal mis à jour
        /// POST /api/posauthentication/terminals/verify-reference
        /// </summary>
        [HttpPost]
        [Route("verify-reference")]
        public async Task<IActionResult> VerifyAndUpdateAsync([FromBody] TerminalVerificationRequestDto input)
        {
            try
            {
                var dto = await _terminalsAppService.VerifyTerminalAsync(input);
                return Ok(dto); // returns TerminalDto
            }
            catch (BusinessException bex)
            {
                // Return detailed problem aligned with other endpoints
                var body = new
                {
                    error = bex.Code ?? "VALIDATION_ERROR",
                    message = bex.Message,
                    details = bex.Data
                };

                // An already-enrolled terminal receiving a DIFFERENT public key is a CONFLICT, not a bad
                // request: the anonymous caller may not rebind the key here (legitimate hardware replacement
                // goes through the authenticated admin re-key path). Every other code stays BadRequest (400).
                if (bex.Code == "TERMINAL_ALREADY_ENROLLED")
                {
                    return Conflict(body);
                }

                return BadRequest(body);
            }
        }

        // NOTE: the authenticated re-key endpoint is TerminalPublicKeyController
        // (POST /api/posauthentication/terminals/{terminalId}/public-key) — the canonical D1 path,
        // [RemoteService(false)] + permission/actor-scope gated. dev's earlier /rekey action here was
        // superseded by it during the multimerchant merge and removed to keep one re-key route.

        /// <summary>
        /// Lighter SoftPOS login. Identifies the terminal by reference in the body (like
        /// verify-reference), verifies it is a SoftPOS, binds the device on first login, and returns
        /// the same session token the physical complete-auth returns - but WITHOUT the RSA
        /// challenge-response. Physical terminals keep using initiate-auth/complete-auth unchanged.
        /// POST /api/posauthentication/terminals/softpos-login
        /// </summary>
        [HttpPost]
        [Route("softpos-login")]
        [EnableRateLimiting(POSAuthenticationRateLimitingConsts.SoftPosLoginPolicy)]
        public async Task<IActionResult> SoftPosLoginAsync([FromBody] SoftPosLoginRequestDto input)
        {
            try
            {
                var result = await _tpeAuthenticationAppService.SoftPosLoginAsync(input);
                return Ok(result); // AuthenticationResultDto (same shape as complete-auth)
            }
            catch (BusinessException bex)
            {
                // Specific reason server-side ONLY (forensics); the client gets ONE opaque response so
                // the endpoint cannot be used as an enumeration/state oracle. No device code (PII) logged.
                Logger.LogWarning("SoftPOS login denied ({Code}) for terminal reference {TerminalCode}", bex.Code, input.TerminalCode);
                return AuthenticationFailed();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "SoftPOS login error for terminal reference {TerminalCode}", input.TerminalCode);
                return AuthenticationFailed();
            }
        }

        // Single opaque failure for every SoftPOS login denial (unknown terminal, not SoftPOS, not
        // activated, device mismatch, lockout, or unexpected error look identical to the caller).
        private IActionResult AuthenticationFailed()
        {
            return StatusCode(StatusCodes.Status401Unauthorized, new
            {
                error = "authentication_failed",
                message = "Authentication failed."
            });
        }

        /// <summary>
        /// Initie le processus d'authentification pour un terminal
        /// POST /api/app/terminals/{terminalId}/initiate-auth
        /// </summary>
        /// <param name="terminalId">ID du terminal à authentifier</param>
        /// <param name="input">Données d'initiation (empreinte matérielle, clé publique, type de challenge)</param>
        /// <returns>Challenge cryptographique généré</returns>
        [HttpPost]
        [Route("{terminalId}/initiate-auth")]
        // [Authorize(POSAuthenticationPermissions.Terminals.Authenticate)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<AuthenticationInitiationResultDto> InitiateAuthenticationAsync(
            Guid terminalId,
            [FromBody] AuthenticationInitiationRequestDto input)
        {
            var requestId = Guid.NewGuid();
            var startTime = DateTime.UtcNow;
            Logger.LogInformation("[{RequestId}] 🔐 START InitiateAuthentication - Terminal: {TerminalId} at {StartTime}", 
                requestId, terminalId, startTime);
            Logger.LogDebug("[{RequestId}] 📋 Request details - ChallengeType: {ChallengeType}, HardwareImprintLength: {ImprintLength}, PublicKeyLength: {KeyLength}, RequestTimestamp: {RequestTimestamp}", 
                requestId, input.ChallengeType, input.HardwareImprint , input.PublicKey?.Length ?? 0, input.RequestTimestamp);
            Logger.LogDebug("[{RequestId}] 🔑 PublicKey preview: {PublicKeyPreview}...", 
                requestId, input.PublicKey?.Take(50) ?? "NULL");
            Logger.LogDebug("[{RequestId}] 🏷️ HardwareImprint preview: {ImprintPreview}...", 
                requestId, input.HardwareImprint ?? "NULL");

            try
            {
                Logger.LogDebug("[{RequestId}] 📞 Calling TPEAuthenticationAppService.InitiateAuthenticationAsync", requestId);
                var serviceStartTime = DateTime.UtcNow;
                var result = await _tpeAuthenticationAppService.InitiateAuthenticationAsync(terminalId, input);
                var serviceDuration = DateTime.UtcNow - serviceStartTime;
                
                var totalDuration = DateTime.UtcNow - startTime;
                Logger.LogInformation("[{RequestId}] ✅ COMPLETE InitiateAuthentication - Terminal: {TerminalId}, Challenge: {ChallengeId} - Service: {ServiceDuration}ms, Total: {TotalDuration}ms", 
                    requestId, terminalId, result.ChallengeId, serviceDuration.TotalMilliseconds, totalDuration.TotalMilliseconds);
                Logger.LogDebug("[{RequestId}] 📤 Response details - ChallengeId: {ChallengeId}, ChallengeType: {ChallengeType}, ExpiresAt: {ExpiresAt}, SecurityLevel: {SecurityLevel}", 
                    requestId, result.ChallengeId, result.ChallengeType, result.ExpiresAt, result.SecurityLevel);
                
                return result;
            }
            catch (Exception ex)
            {
                var failureDuration = DateTime.UtcNow - startTime;
                Logger.LogError(ex, "[{RequestId}] ❌ FAILED InitiateAuthentication - Terminal: {TerminalId} after {Duration}ms - Error: {ErrorMessage}", 
                    requestId, terminalId, failureDuration.TotalMilliseconds, ex.Message);
                Logger.LogDebug("[{RequestId}] 💥 Exception details - Type: {ExceptionType}, StackTrace: {StackTrace}", 
                    requestId, ex.GetType().Name, ex.StackTrace);
                throw;
            }
        }

        /// <summary>
        /// Complète le processus d'authentification
        /// POST /api/app/terminals/{terminalId}/complete-auth
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="input">Signature RSA du challenge et données de validation</param>
        /// <returns>Résultat de l'authentification avec token de session</returns>
        [HttpPost]
        [Route("{terminalId}/complete-auth")]
        // [Authorize(POSAuthenticationPermissions.Terminals.Authenticate)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<AuthenticationResultDto> CompleteAuthenticationAsync(
            Guid terminalId,
            [FromBody] AuthenticationCompletionRequestDto input)
        {
            try
            {
                Logger.LogInformation("Completing authentication for terminal {TerminalId}, challenge {ChallengeId}", 
                    terminalId, input.ChallengeId);
                
                var result = await _tpeAuthenticationAppService.CompleteAuthenticationAsync(terminalId, input);
                
                if (result.Success)
                {
                    Logger.LogInformation("Authentication completed successfully for terminal {TerminalId}", terminalId);
                }
                else
                {
                    Logger.LogWarning("Authentication failed for terminal {TerminalId}: {ErrorCode} - {ErrorMessage}",
                        terminalId, result.ErrorCode, result.ErrorMessage);
                }
                
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to complete authentication for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Vérifie l'intégrité matérielle du terminal
        /// POST /api/app/terminals/{terminalId}/verify-hardware
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="input">Empreinte matérielle actuelle et caractéristiques du device</param>
        /// <returns>Résultat de vérification avec niveau de confiance</returns>
        [HttpPost]
        [Route("{terminalId}/verify-hardware")]
        // [Authorize(POSAuthenticationPermissions.Terminals.VerifyHardware)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<HardwareVerificationResultDto> VerifyHardwareAsync(
            Guid terminalId,
            [FromBody] HardwareVerificationRequestDto input)
        {
            try
            {
                Logger.LogInformation("Verifying hardware for terminal {TerminalId}", terminalId);
                
                var result = await _tpeAuthenticationAppService.VerifyHardwareAsync(terminalId, input);
                
                Logger.LogInformation("Hardware verification completed for terminal {TerminalId}, verified: {Verified}, trust level: {TrustLevel}",
                    terminalId, result.Verified, result.TrustLevel);
                
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to verify hardware for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Rafraîchit les clés cryptographiques RSA du terminal
        /// POST /api/app/terminals/{terminalId}/refresh-keys
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="input">Nouvelle clé publique RSA et signature de validation</param>
        /// <returns>Résultat du rafraîchissement avec informations de la nouvelle clé</returns>
        [HttpPost]
        [Route("{terminalId}/refresh-keys")]
        // [Authorize(POSAuthenticationPermissions.Terminals.ManageKeys)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<KeyRefreshResultDto> RefreshKeysAsync(
            Guid terminalId,
            [FromBody] KeyRefreshRequestDto input)
        {
            try
            {
                Logger.LogInformation("Refreshing keys for terminal {TerminalId}, reason: {Reason}", 
                    terminalId, input.KeyChangeReason);
                
                var result = await _tpeAuthenticationAppService.RefreshKeysAsync(terminalId, input);
                
                if (result.Success)
                {
                    Logger.LogInformation("Key refresh successful for terminal {TerminalId}, new key ID: {NewKeyId}",
                        terminalId, result.NewKeyId);
                }
                else
                {
                    Logger.LogWarning("Key refresh failed for terminal {TerminalId}: {ErrorCode} - {ErrorMessage}",
                        terminalId, result.ErrorCode, result.ErrorMessage);
                }
                
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to refresh keys for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Valide une session d'authentification existante
        /// GET /api/app/terminals/{terminalId}/validate-session
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="sessionToken">Token de session à valider (depuis header Authorization)</param>
        /// <returns>Résultat de validation avec informations de session</returns>
        [HttpGet]
        [Route("{terminalId}/validate-session")]
        // [Authorize(POSAuthenticationPermissions.Terminals.Default)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<AuthenticationResultDto> ValidateSessionAsync(
            Guid terminalId,
            [FromHeader(Name = "Authorization")] string sessionToken)
        {
            try
            {
                // Extraire le token du header Authorization (format: "Bearer {token}")
                if (sessionToken?.StartsWith("Bearer ") == true)
                {
                    sessionToken = sessionToken.Substring(7);
                }

                Logger.LogDebug("Validating session for terminal {TerminalId}", terminalId);
                
                var result = await _tpeAuthenticationAppService.ValidateSessionAsync(terminalId, sessionToken);
                
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to validate session for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Révoque une session d'authentification
        /// DELETE /api/app/terminals/{terminalId}/revoke-session
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <param name="sessionToken">Token de session à révoquer (depuis header Authorization)</param>
        /// <returns>OK si révoqué avec succès</returns>
        [HttpDelete]
        [Route("{terminalId}/revoke-session")]
        // [Authorize(POSAuthenticationPermissions.Terminals.Default)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<IActionResult> RevokeSessionAsync(
            Guid terminalId,
            [FromHeader(Name = "Authorization")] string sessionToken)
        {
            try
            {
                // Extraire le token du header Authorization
                if (sessionToken?.StartsWith("Bearer ") == true)
                {
                    sessionToken = sessionToken.Substring(7);
                }

                Logger.LogInformation("Revoking session for terminal {TerminalId}", terminalId);
                
                await _tpeAuthenticationAppService.RevokeSessionAsync(terminalId, sessionToken);
                
                Logger.LogInformation("Session revoked successfully for terminal {TerminalId}", terminalId);
                
                return Ok(new { message = "Session revoked successfully" });
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to revoke session for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Liste les sessions actives d'un terminal.
        /// GET /api/posauthentication/terminals/{terminalId}/sessions
        ///
        /// <para>
        /// Écart 5 du backoffice : jusqu'ici on ne pouvait que révoquer à l'aveugle, rien ne listait.
        /// La réponse est une PROJECTION (<see cref="TerminalSessionDto"/>) — jamais
        /// <c>SessionTokenInfo</c>, qui porte le jeton de session en clair.
        /// </para>
        ///
        /// <para>
        /// La permission est posée ICI, sur la surface HTTP, et nulle part ailleurs. Elle n'est
        /// volontairement pas commentée comme ses voisines « 🔧 TEMPORAIRE » : une lecture de sessions
        /// n'a pas de raison d'être anonyme. Limite connue et assumée pour l'instant : POSAuthentication
        /// n'a pas de <c>RequireActorAccess</c> (il n'existe que dans MerchantConfiguration et Payment),
        /// donc un compte backoffice habilité peut lister les sessions de n'importe quel terminal, pas
        /// seulement des siens. À porter dans un change dédié.
        /// </para>
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        [HttpGet]
        [Route("{terminalId}/sessions")]
        [Authorize(POSAuthenticationPermissions.Terminals.Default)]
        // Typed on purpose. The back office generates its client from this Swagger, and an untyped
        // IActionResult publishes the route with no response schema at all — the caller gets `any` and
        // discovers the shape by running it, which is the situation this whole exercise exists to end.
        [ProducesResponseType(typeof(ListResultDto<TerminalSessionDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetActiveSessionsAsync(Guid terminalId)
        {
            var sessions = await _tpeAuthenticationAppService.GetActiveSessionsAsync(terminalId);

            Logger.LogInformation(
                "Listed {Count} active session(s) for terminal {TerminalId}",
                sessions.Items.Count, terminalId);

            return Ok(sessions);
        }

        /// <summary>
        /// Révoque toutes les sessions actives d'un terminal
        /// DELETE /api/app/terminals/{terminalId}/revoke-all-sessions
        /// </summary>
        /// <param name="terminalId">ID du terminal</param>
        /// <returns>Nombre de sessions révoquées</returns>
        [HttpDelete]
        [Route("{terminalId}/revoke-all-sessions")]
        // [Authorize(POSAuthenticationPermissions.Terminals.ManageKeys)] // 🔧 TEMPORAIRE: Commenté pour validation du flow
        // [AllowAnonymous] // 🔧 TEMPORAIRE: Autorisation manuelle en cours de développement
        public async Task<IActionResult> RevokeAllSessionsAsync(Guid terminalId)
        {
            try
            {
                Logger.LogInformation("Revoking all sessions for terminal {TerminalId}", terminalId);
                
                var revokedCount = await _tpeAuthenticationAppService.RevokeAllSessionsAsync(terminalId);
                
                Logger.LogInformation("Revoked {RevokedCount} sessions for terminal {TerminalId}", 
                    revokedCount, terminalId);
                
                return Ok(new { 
                    message = "All sessions revoked successfully", 
                    revokedCount = revokedCount 
                });
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to revoke all sessions for terminal {TerminalId}", terminalId);
                throw;
            }
        }
    }
}
 