using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.AuthChallenges;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Service d'application pour l'authentification TPE sans mot de passe
    /// Implémente le processus challenge-response cryptographique RSA 2048 bits
    /// </summary>
    // [Authorize(POSAuthenticationPermissions.Terminals.Default)] // Commented for testing

    [RemoteService(false)]
    public abstract class TPEAuthenticationAppServiceBase : ApplicationService
    {
        protected readonly ITerminalRepository _terminalRepository;
        protected readonly IAuthChallengeRepository _authChallengeRepository;
        protected readonly TerminalManager _terminalManager;
        protected readonly AuthChallengeManager _authChallengeManager;
        protected readonly ICryptographyService _cryptographyService;
        protected readonly ISessionTokenService _sessionTokenService;
        protected readonly IClock _clock;
        protected readonly MerchantConfigService _merchantConfigService;

        protected TPEAuthenticationAppServiceBase(
            ITerminalRepository terminalRepository,
            IAuthChallengeRepository authChallengeRepository,
            TerminalManager terminalManager,
            AuthChallengeManager authChallengeManager,
            ICryptographyService cryptographyService,
            ISessionTokenService sessionTokenService,
            IClock clock,
            MerchantConfigService merchantConfigService)
        {
            _terminalRepository = terminalRepository;
            _authChallengeRepository = authChallengeRepository;
            _terminalManager = terminalManager;
            _authChallengeManager = authChallengeManager;
            _cryptographyService = cryptographyService;
            _sessionTokenService = sessionTokenService;
            _clock = clock;
            _merchantConfigService = merchantConfigService;
        }

        /// <summary>
        /// Initie le processus d'authentification pour un terminal
        /// </summary>
        // [Authorize(POSAuthenticationPermissions.Terminals.Authenticate)] // Commented for testing
        public virtual async Task<AuthenticationInitiationResultDto> InitiateAuthenticationAsync(
            Guid terminalId,
            AuthenticationInitiationRequestDto input)
        {
            var startTime = DateTime.UtcNow;
            Logger.LogInformation("🔐 [TRACE] Starting authentication initiation for terminal {TerminalId} at {StartTime}",
                terminalId, startTime);
            Logger.LogDebug("🔐 [TRACE] Authentication request details - ChallengeType: {ChallengeType}, HardwareImprintLength: {ImprintLength}, PublicKeyLength: {KeyLength}, RequestTimestamp: {RequestTimestamp}",
                input.ChallengeType, input.HardwareImprint?.Length ?? 0, input.PublicKey?.Length ?? 0, input.RequestTimestamp);

            try
            {
                // 1. Valider le terminal et l'empreinte matérielle
                Logger.LogInformation("🔐 [TRACE] Step 1/5: Validating terminal and hardware imprint for {TerminalId}", terminalId);
                var validateStartTime = DateTime.UtcNow;
                var terminal = await ValidateTerminalAndImprintAsync(terminalId, input.HardwareImprint);
                var validateDuration = DateTime.UtcNow - validateStartTime;
                Logger.LogInformation("✅ [TRACE] Step 1/5 completed: Terminal validation successful in {Duration}ms - Terminal found: {TerminalCode}, IsActive: {IsActive}, CreatedAt: {CreatedAt}",
                    validateDuration.TotalMilliseconds, terminal?.ExternalTerminalId, !terminal.IsDeleted, terminal?.CreationTime);

                // 2. Vérifier la clé publique
                Logger.LogInformation("🔐 [TRACE] Step 2/5: Validating RSA public key for terminal {TerminalId}", terminalId);
                var keyValidationStartTime = DateTime.UtcNow;
                await ValidatePublicKeyAsync(terminal, input.PublicKey);
                var keyValidationDuration = DateTime.UtcNow - keyValidationStartTime;
                Logger.LogInformation("✅ [TRACE] Step 2/5 completed: Public key validation successful in {Duration}ms",
                    keyValidationDuration.TotalMilliseconds);

                // 3. Générer le challenge cryptographique
                Logger.LogInformation("🔐 [TRACE] Step 3/5: Generating cryptographic challenge for terminal {TerminalId}", terminalId);
                var challengeStartTime = DateTime.UtcNow;
                var challengeData = await _cryptographyService.GenerateRandomChallengeAsync(256);
                var challengeDuration = DateTime.UtcNow - challengeStartTime;
                Logger.LogInformation("✅ [TRACE] Step 3/5 completed: Challenge generated successfully in {Duration}ms - Challenge length: {ChallengeLength} bytes",
                    challengeDuration.TotalMilliseconds, challengeData?.Length ?? 0);
                Logger.LogDebug("🔐 [TRACE] Challenge generated - Length: {ChallengeLength} bytes (content hidden for security)", challengeData?.Length ?? 0);

                // 4. Créer l'entité AuthChallenge
                Logger.LogInformation("🔐 [TRACE] Step 4/5: Creating AuthChallenge entity for terminal {TerminalId}", terminalId);
                var entityStartTime = DateTime.UtcNow;
                var expirationTime = _clock.Now.AddMinutes(AuthenticationConsts.DefaultChallengeExpirationMinutes);
                Logger.LogDebug("🔐 [TRACE] Challenge will expire at: {ExpirationTime} (in {ExpirationMinutes} minutes)",
                    expirationTime, AuthenticationConsts.DefaultChallengeExpirationMinutes);

                var authChallenge = await _authChallengeManager.CreateAsync(
                    terminalId,
                    input.ChallengeType,
                    challengeData,
                    "NON",
                    AuthChallengeStatus.Pending,
                    expirationTime
                );

                await _authChallengeRepository.InsertAsync(authChallenge);
                var entityDuration = DateTime.UtcNow - entityStartTime;
                Logger.LogInformation("✅ [TRACE] Step 4/5 completed: AuthChallenge entity created and saved in {Duration}ms - ChallengeId: {ChallengeId}, Status: {Status}",
                    entityDuration.TotalMilliseconds, authChallenge.Id, authChallenge.Status);

                // 5. Logger l'événement de sécurité
                Logger.LogInformation("🔐 [TRACE] Step 5/5: Logging security event for terminal {TerminalId}", terminalId);
                var loggingStartTime = DateTime.UtcNow;
                var publicKeyFingerprint = await _cryptographyService.ComputePublicKeyFingerprintAsync(input.PublicKey);
                await LogSecurityEventAsync(terminalId, "AUTHENTICATION_INITIATED", new Dictionary<string, string>
                {
                    {"ChallengeId", authChallenge.Id.ToString()},
                    {"ChallengeType", input.ChallengeType},
                    {"HardwareImprintHash", ComputeHash(input.HardwareImprint)},
                    {"PublicKeyFingerprint", publicKeyFingerprint},
                    {"ExpirationTime", expirationTime.ToString("yyyy-MM-ddTHH:mm:ssZ")},
                    {"RequestTimestamp", input.RequestTimestamp.ToString("yyyy-MM-ddTHH:mm:ssZ")}
                });
                var loggingDuration = DateTime.UtcNow - loggingStartTime;
                Logger.LogInformation("✅ [TRACE] Step 5/5 completed: Security event logged in {Duration}ms",
                    loggingDuration.TotalMilliseconds);

                var totalDuration = DateTime.UtcNow - startTime;
                Logger.LogInformation("🎉 [TRACE] Authentication initiation completed successfully for terminal {TerminalId} in {TotalDuration}ms",
                    terminalId, totalDuration.TotalMilliseconds);

                var result = new AuthenticationInitiationResultDto
                {
                    ChallengeId = authChallenge.Id,
                    ChallengeData = challengeData,
                    ChallengeType = input.ChallengeType,
                    ExpiresAt = authChallenge.ExpiresAt,
                    CreatedAt = authChallenge.CreationTime,
                    SecurityLevel = AuthenticationConsts.SecurityLevelHigh,
                    Instructions = $"Sign the challenge data with your RSA private key using {input.ChallengeType}"
                };

                Logger.LogDebug("🔐 [TRACE] Returning authentication result - ChallengeId: {ChallengeId}, ExpiresAt: {ExpiresAt}, SecurityLevel: {SecurityLevel}",
                    result.ChallengeId, result.ExpiresAt, result.SecurityLevel);

                return result;
            }
            catch (Exception ex)
            {
                var failureDuration = DateTime.UtcNow - startTime;
                Logger.LogError(ex, "❌ [TRACE] Authentication initiation FAILED for terminal {TerminalId} after {Duration}ms - Error: {ErrorMessage}",
                    terminalId, failureDuration.TotalMilliseconds, ex.Message);
                Logger.LogDebug("❌ [TRACE] Full exception details: {ExceptionType} - {StackTrace}",
                    ex.GetType().Name, ex.StackTrace);

                await LogSecurityEventAsync(terminalId, "AUTHENTICATION_INITIATION_FAILED", new Dictionary<string, string>
                {
                    {"Error", ex.Message},
                    {"ErrorType", ex.GetType().Name},
                    {"Duration", failureDuration.TotalMilliseconds.ToString("F2")},
                    {"HardwareImprintHash", ComputeHash(input.HardwareImprint)},
                    {"RequestTimestamp", input.RequestTimestamp.ToString("yyyy-MM-ddTHH:mm:ssZ")}
                });
                throw;
            }
        }

        /// <summary>
        /// Complète le processus d'authentification
        /// </summary>
        // [Authorize(POSAuthenticationPermissions.Terminals.Authenticate)] // Commented for testing
        public virtual async Task<AuthenticationResultDto> CompleteAuthenticationAsync(
            Guid terminalId,
            AuthenticationCompletionRequestDto input)
        {
            var startTime = DateTime.UtcNow;
            Logger.LogInformation("🔓 [TRACE] Starting authentication completion for terminal {TerminalId}, challenge {ChallengeId} at {StartTime}",
                terminalId, input.ChallengeId, startTime);
            Logger.LogDebug("🔓 [TRACE] Completion request details - SignatureLength: {SignatureLength}, ResponseTimestamp: {ResponseTimestamp}, ProtocolVersion: {ProtocolVersion}",
                input.Signature?.Length ?? 0, input.ResponseTimestamp, input.ProtocolVersion);

            try
            {
                // 1. Récupérer et valider le challenge
                Logger.LogInformation("🔓 [TRACE] Step 1/7: Validating active challenge {ChallengeId} for terminal {TerminalId}",
                    input.ChallengeId, terminalId);
                var challengeStartTime = DateTime.UtcNow;
                var challenge = await ValidateActiveChallenge(input.ChallengeId, terminalId);
                var challengeDuration = DateTime.UtcNow - challengeStartTime;
                Logger.LogInformation("✅ [TRACE] Step 1/7 completed: Challenge validation successful in {Duration}ms - Challenge found: {ChallengeType}, Status: {Status}, CreatedAt: {CreatedAt}, ExpiresAt: {ExpiresAt}",
                    challengeDuration.TotalMilliseconds, challenge.ChallengeType, challenge.Status, challenge.CreationTime, challenge.ExpiresAt);

                // 2. Récupérer le terminal et sa clé publique
                Logger.LogInformation("🔓 [TRACE] Step 2/7: Retrieving terminal data for {TerminalId}", terminalId);
                var terminalStartTime = DateTime.UtcNow;
                var terminal = await _terminalRepository.GetAsync(terminalId);
                var terminalDuration = DateTime.UtcNow - terminalStartTime;
                Logger.LogInformation("✅ [TRACE] Step 2/7 completed: Terminal retrieved in {Duration}ms - Terminal: {TerminalCode}, PublicKeyLength: {KeyLength}",
                    terminalDuration.TotalMilliseconds, terminal.ExternalTerminalId, terminal.PublicKey?.Length ?? 0);

                // 2.2 MULTI-MERCHANT (S4.3). A HOSTED row never receives a session token.
                //
                // The initiate-auth guard alone is NOT enough, and the hole it leaves is reachable: a
                // Standalone terminal initiates (a challenge row now exists), the back office then
                // attaches it to a host (S3.6), and the terminal completes the challenge it already
                // holds. Without this check that completion mints a token for a row that, by then, is
                // one merchant on somebody else's box. Checking it here - at the only place a token is
                // ever created - makes the rule hold whatever happened in between.
                //
                // Thrown, not returned: the catch below folds it into the same opaque Success=false DTO
                // every other completion failure produces, so a caller learns nothing new about the box.
                if (terminal.Role == TerminalRole.Hosted)
                {
                    Logger.LogWarning("❌ [TRACE] Terminal {TerminalId} rejected at completion - it is HOSTED on {HostId} and cannot hold a session",
                        terminalId, terminal.ParentTerminalId);
                    throw new BusinessException("TERMINAL_IS_HOSTED")
                        .WithData("TerminalId", terminalId)
                        .WithData("HostTerminalId", terminal.ParentTerminalId!);
                }

                // 2.5 Re-check the companion Actor is still active (could have been disabled between initiate
                // and complete). Reject ONLY a definitely-resolved disabled Actor (fail-CLOSED); ANY failure
                // to resolve it — not-found OR a gRPC/transport error — fails OPEN, so a MerchantConfig
                // disruption never bricks every terminal login.
                //
                // D2: fail-open KEPT (argued on CompanionActorGate), but no longer silent — the
                // "MerchantConfiguration returned no Actor" branch used to skip the control with no log
                // line at all. It now raises the same warning-level security event the transport
                // failure does.
                var actorStatus = await CompanionActorGate.ResolveAsync(
                    _merchantConfigService, terminal, Logger, stage: "complete-auth");

                if (actorStatus == CompanionActorStatus.Disabled)
                {
                    Logger.LogWarning("❌ [TRACE] Terminal {TerminalId} rejected at completion - companion Actor is not active", terminalId);
                    throw new BusinessException("TERMINAL_NOT_ACTIVE").WithData("TerminalId", terminalId);
                }

                // 3. Vérifier la signature RSA
                Logger.LogInformation("🔓 [TRACE] Step 3/7: Verifying RSA signature for challenge {ChallengeId}", input.ChallengeId);
                var signatureStartTime = DateTime.UtcNow;
                Logger.LogDebug("🔓 [TRACE] Signature verification details - ChallengeDataLength: {ChallengeDataLength}, SignatureLength: {SignatureLength}",
                    challenge.ChallengeData?.Length ?? 0, input.Signature?.Length ?? 0);

                var isValidSignature = await _cryptographyService.VerifyRSASignatureAsync(
                    challenge.ChallengeData,
                    input.Signature,
                    terminal.PublicKey
                );
                var signatureDuration = DateTime.UtcNow - signatureStartTime;

                if (!isValidSignature)
                {
                    Logger.LogWarning("❌ [TRACE] Step 3/7 FAILED: Invalid RSA signature in {Duration}ms for terminal {TerminalId}, challenge {ChallengeId}",
                        signatureDuration.TotalMilliseconds, terminalId, input.ChallengeId);
                    await HandleAuthenticationFailureAsync(terminalId, challenge.Id, "INVALID_SIGNATURE");
                    throw new BusinessException("Invalid signature provided");
                }

                Logger.LogInformation("✅ [TRACE] Step 3/7 completed: RSA signature verification successful in {Duration}ms",
                    signatureDuration.TotalMilliseconds);

                // 4. Marquer le challenge comme complété
                Logger.LogInformation("🔓 [TRACE] Step 4/7: Updating challenge status to completed for {ChallengeId}", input.ChallengeId);
                var updateStartTime = DateTime.UtcNow;
                challenge.ResponseData = input.Signature;
                challenge.Status = AuthChallengeStatus.Completed;
                await _authChallengeRepository.UpdateAsync(challenge);
                var updateDuration = DateTime.UtcNow - updateStartTime;
                Logger.LogInformation("✅ [TRACE] Step 4/7 completed: Challenge marked as completed in {Duration}ms",
                    updateDuration.TotalMilliseconds);

                // 5. Générer le token de session
                Logger.LogInformation("🔓 [TRACE] Step 5/7: Generating session token for terminal {TerminalId}", terminalId);
                var tokenStartTime = DateTime.UtcNow;
                // Bake the clientType into the token so the terminal token itself carries it. A terminal
                // reaching complete-auth went through the RSA hardware flow, i.e. it is physical; a
                // SoftPOS is issued its token via the softpos-login flow instead. Deriving from the
                // persisted IsSoftPos flag keeps this correct even if the flows ever converge.
                var clientType = terminal.IsSoftPos ? ClientTypeConsts.SoftPos : ClientTypeConsts.ClassicPos;
                var sessionToken = await _sessionTokenService.GenerateSessionTokenAsync(
                    terminalId,
                    AuthenticationConsts.DefaultSessionExpirationHours,
                    new Dictionary<string, string>
                    {
                        { ClientTypeConsts.ClaimName, clientType }
                    }
                );
                var tokenDuration = DateTime.UtcNow - tokenStartTime;
                Logger.LogInformation("✅ [TRACE] Step 5/7 completed: Session token generated in {Duration}ms - TokenId: {TokenId}, ExpiresAt: {ExpiresAt}",
                    tokenDuration.TotalMilliseconds, sessionToken.Id, sessionToken.ExpiresAt);

                // 6. Déterminer les permissions
                Logger.LogInformation("🔓 [TRACE] Step 6/7: Determining terminal permissions for {TerminalId}", terminalId);
                var permissionsStartTime = DateTime.UtcNow;
                var permissions = await GetTerminalPermissionsAsync(terminal);
                var permissionsDuration = DateTime.UtcNow - permissionsStartTime;
                Logger.LogInformation("✅ [TRACE] Step 6/7 completed: Permissions determined in {Duration}ms - Permissions count: {PermissionsCount}",
                    permissionsDuration.TotalMilliseconds, permissions?.Count ?? 0);
                Logger.LogDebug("🔓 [TRACE] Granted permissions: {Permissions}", string.Join(", ", permissions ?? new List<string>()));

                // 7. Logger le succès
                Logger.LogInformation("🔓 [TRACE] Step 7/7: Logging authentication success event for terminal {TerminalId}", terminalId);
                var loggingStartTime = DateTime.UtcNow;
                await LogSecurityEventAsync(terminalId, "AUTHENTICATION_SUCCESS", new Dictionary<string, string>
                {
                    {"ChallengeId", challenge.Id.ToString()},
                    {"SessionTokenId", sessionToken.Id.ToString()},
                    {"TrustLevel", AuthenticationConsts.TrustLevelHigh},
                    {"SignatureVerified", "true"},
                    {"PermissionsCount", (permissions?.Count ?? 0).ToString()},
                    {"CompletionTimestamp", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")}
                });
                var loggingDuration = DateTime.UtcNow - loggingStartTime;
                Logger.LogInformation("✅ [TRACE] Step 7/7 completed: Success event logged in {Duration}ms",
                    loggingDuration.TotalMilliseconds);

                var totalDuration = DateTime.UtcNow - startTime;
                Logger.LogInformation("🎉 [TRACE] Authentication completion successful for terminal {TerminalId} in {TotalDuration}ms",
                    terminalId, totalDuration.TotalMilliseconds);

                var result = new AuthenticationResultDto
                {
                    Id = challenge.Id, // 🔧 FIX: Utiliser l'ID du challenge authentifié
                    Success = true,
                    SessionToken = sessionToken.Token,
                    ExpiresAt = sessionToken.ExpiresAt,
                    Permissions = permissions,
                    TrustLevel = AuthenticationConsts.TrustLevelHigh,
                    AuthenticatedAt = _clock.Now,
                    SessionId = sessionToken.Id,
                    NextAction = "READY_FOR_OPERATIONS"
                };

                Logger.LogDebug("🔓 [TRACE] Returning authentication result - Success: {Success}, TokenLength: {TokenLength}, ExpiresAt: {ExpiresAt}, TrustLevel: {TrustLevel}",
                    result.Success, result.SessionToken?.Length ?? 0, result.ExpiresAt, result.TrustLevel);

                return result;
            }
            catch (Exception ex)
            {
                var failureDuration = DateTime.UtcNow - startTime;
                Logger.LogError(ex, "❌ [TRACE] Authentication completion FAILED for terminal {TerminalId} after {Duration}ms - Error: {ErrorMessage}",
                    terminalId, failureDuration.TotalMilliseconds, ex.Message);
                Logger.LogDebug("❌ [TRACE] Full exception details - ExceptionType: {ExceptionType}, StackTrace: {StackTrace}",
                    ex.GetType().Name, ex.StackTrace);

                await LogSecurityEventAsync(terminalId, "AUTHENTICATION_COMPLETION_FAILED", new Dictionary<string, string>
                {
                    {"ChallengeId", input.ChallengeId.ToString()},
                    {"Error", ex.Message},
                    {"ErrorType", ex.GetType().Name},
                    {"Duration", failureDuration.TotalMilliseconds.ToString("F2")},
                    {"FailureTimestamp", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")},
                    {"SignatureLength", (input.Signature?.Length ?? 0).ToString()}
                });

                Logger.LogWarning("⚠️ [TRACE] Returning failure response for terminal {TerminalId} - Setting TrustLevel to Low", terminalId);

                return new AuthenticationResultDto
                {
                    Success = false,
                    ErrorCode = "AUTHENTICATION_FAILED",
                    ErrorMessage = "Authentication process failed",
                    TrustLevel = AuthenticationConsts.TrustLevelLow,
                    AuthenticatedAt = _clock.Now
                };
            }
        }

        /// <summary>
        /// Vérifie l'intégrité matérielle du terminal
        /// </summary>
        // [Authorize(POSAuthenticationPermissions.Terminals.VerifyHardware)] // Commented for testing
        public virtual async Task<HardwareVerificationResultDto> VerifyHardwareAsync(
            Guid terminalId,
            HardwareVerificationRequestDto input)
        {
            try
            {
                Logger.LogInformation("Verifying hardware for terminal {TerminalId}", terminalId);

                var terminal = await _terminalRepository.GetAsync(terminalId);
                var discrepancies = new List<string>();
                var recommendedActions = new List<string>();

                // 1. Comparer l'empreinte matérielle — RECOMPUTED, never the stored column.
                //
                // This used to read terminal.Imprint, and that made it the ONE place in the service
                // where the stored column decided anything. It was the wrong thing to compare against
                // for two independent reasons:
                //
                //   STALE — SetSoftPosDeviceCodeAsync changes SerialNumber without recomputing the
                //   stored imprint, so a legitimately re-provisioned device reported "hardware
                //   imprint mismatch" forever after. A tampering signal that fires on an ordinary
                //   admin action is worse than no signal: it trains people to ignore it.
                //
                //   INCONSISTENT — four paths write this column in three different formats (44-char
                //   Base64 SHA-256 from the back office, 64-char hex from the AuthServer's SoftPOS
                //   binding, and a literal IMPRINT_xxxxxxxx from the Excel importer), so an equality
                //   test against it compared values that were never comparable.
                //
                // Every path that already decides something — initiate-auth and verify-reference,
                // both legs — recomputes from SerialNumber + MacAddress and ignores the column. This
                // now agrees with them, which is the point: one definition of the imprint, derived
                // where it is needed rather than stored and trusted.
                //
                // A blank serial yields no imprint to compare (SoftPOS rows carry an empty one by
                // design), so that case is skipped rather than reported as a mismatch.
                if (!string.IsNullOrWhiteSpace(terminal.SerialNumber))
                {
                    var expectedImprint = _cryptographyService.GenerateHardwareImprint(
                        terminal.SerialNumber, terminal.MacAddress);

                    if (expectedImprint != input.CurrentImprint)
                    {
                        discrepancies.Add("Hardware imprint mismatch");
                        recommendedActions.Add("Investigate hardware changes");
                    }
                }

                // 2. Vérifier les caractéristiques individuelles
                await ValidateDeviceCharacteristics(terminal, input.DeviceCharacteristics, discrepancies);

                // 3. Analyse de sécurité avancée
                var securityAnalysis = await PerformSecurityAnalysisAsync(input.DeviceCharacteristics);

                // 4. Calculer le score de sécurité et le niveau de confiance
                var securityScore = CalculateSecurityScore(discrepancies, securityAnalysis);
                var trustLevel = DetermineTrustLevel(securityScore, discrepancies.Count);
                var verified = discrepancies.Count <= 1 && securityScore >= AuthenticationConsts.RecommendedMinSecurityScore;

                // 5. Actions recommandées basées sur l'analyse
                if (securityAnalysis.TamperingDetected)
                {
                    recommendedActions.Add("Immediate security audit required");
                }
                if (securityAnalysis.RiskLevel == AuthenticationConsts.RiskLevelHigh)
                {
                    recommendedActions.Add("Consider terminal replacement");
                }

                // 6. Logger l'événement
                await LogSecurityEventAsync(terminalId, "HARDWARE_VERIFICATION", new Dictionary<string, string>
                {
                    {"Verified", verified.ToString()},
                    {"TrustLevel", trustLevel},
                    {"SecurityScore", securityScore.ToString()},
                    {"DiscrepanciesCount", discrepancies.Count.ToString()}
                });

                return new HardwareVerificationResultDto
                {
                    Verified = verified,
                    TrustLevel = trustLevel,
                    Discrepancies = discrepancies,
                    RecommendedActions = recommendedActions,
                    Timestamp = _clock.Now,
                    SecurityScore = securityScore,
                    SecurityAnalysis = securityAnalysis,
                    NextVerificationRecommended = _clock.Now.AddDays(verified ? 30 : 1),
                    FailureReason = !verified ? "Hardware integrity check failed" : null
                };
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to verify hardware for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Rafraîchit les clés cryptographiques RSA du terminal
        /// </summary>
        // [Authorize(POSAuthenticationPermissions.Terminals.ManageKeys)] // Commented for testing
        public virtual async Task<KeyRefreshResultDto> RefreshKeysAsync(
            Guid terminalId,
            KeyRefreshRequestDto input)
        {
            try
            {
                Logger.LogInformation("Refreshing keys for terminal {TerminalId}", terminalId);

                var terminal = await _terminalRepository.GetAsync(terminalId);

                // 1. Valider la clé actuelle
                if (terminal.PublicKey != input.CurrentPublicKey)
                {
                    throw new BusinessException("Current public key mismatch");
                }

                // 2. Valider la signature de la nouvelle clé avec l'ancienne clé privée
                var isValidSignature = await _cryptographyService.VerifyRSASignatureAsync(
                    input.NewPublicKey,
                    input.Signature,
                    input.CurrentPublicKey
                );

                if (!isValidSignature)
                {
                    throw new BusinessException("Invalid signature for key refresh");
                }

                // 3. Valider la nouvelle clé publique
                await _cryptographyService.ValidateRSAPublicKeyAsync(input.NewPublicKey);

                // 4. Mettre à jour le terminal avec la nouvelle clé
                terminal.PublicKey = input.NewPublicKey;
                await _terminalRepository.UpdateAsync(terminal);

                // 5. Révoquer toutes les sessions existantes
                var revokedSessions = await RevokeAllSessionsAsync(terminalId);

                // 6. Générer les informations de la nouvelle clé
                var newKeyInfo = new KeyInfoDto
                {
                    KeyId = GuidGenerator.Create(),
                    PublicKeyFingerprint = await _cryptographyService.ComputePublicKeyFingerprintAsync(input.NewPublicKey),
                    Algorithm = input.KeyMetadata?.Algorithm ?? AuthenticationConsts.AlgorithmRsa2048,
                    KeySize = input.KeyMetadata?.KeySize ?? AuthenticationConsts.DefaultKeySize,
                    Status = AuthenticationConsts.KeyStatusActive,
                    CreatedAt = _clock.Now,
                    ActivatedAt = _clock.Now,
                    KeyUsage = AuthenticationConsts.KeyUsageAuthentication,
                    SecurityLevel = AuthenticationConsts.SecurityLevelHigh
                };

                // 7. Logger l'événement
                await LogSecurityEventAsync(terminalId, "KEY_REFRESH_SUCCESS", new Dictionary<string, string>
                {
                    {"Reason", input.KeyChangeReason},
                    {"NewKeyFingerprint", newKeyInfo.PublicKeyFingerprint},
                    {"RevokedSessions", revokedSessions.ToString()}
                });

                return new KeyRefreshResultDto
                {
                    Success = true,
                    NewKeyId = newKeyInfo.KeyId,
                    ValidFrom = _clock.Now,
                    ValidUntil = _clock.Now.AddYears(2),
                    RefreshedAt = _clock.Now,
                    GracePeriodMinutes = AuthenticationConsts.DefaultGracePeriodMinutes,
                    OldKeyExpiresAt = _clock.Now.AddMinutes(AuthenticationConsts.DefaultGracePeriodMinutes),
                    NewKeyInfo = newKeyInfo,
                    NextRotationRecommended = _clock.Now.AddMonths(6)
                };
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to refresh keys for terminal {TerminalId}", terminalId);

                return new KeyRefreshResultDto
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    ErrorCode = "KEY_REFRESH_FAILED",
                    RefreshedAt = _clock.Now
                };
            }
        }

        // Méthodes utilitaires protégées (à implémenter dans les classes dérivées)
        protected abstract Task<Terminal> ValidateTerminalAndImprintAsync(Guid terminalId, string hardwareImprint);
        protected abstract Task ValidatePublicKeyAsync(Terminal terminal, string publicKey);
        protected abstract Task<AuthChallenge> ValidateActiveChallenge(Guid challengeId, Guid terminalId);
        protected abstract Task HandleAuthenticationFailureAsync(Guid terminalId, Guid challengeId, string reason);
        protected abstract Task<List<string>> GetTerminalPermissionsAsync(Terminal terminal);
        protected abstract Task LogSecurityEventAsync(Guid terminalId, string eventType, Dictionary<string, string> data);
        protected abstract Task ValidateDeviceCharacteristics(Terminal terminal, DeviceCharacteristicsDto characteristics, List<string> discrepancies);
        protected abstract Task<SecurityAnalysisDto> PerformSecurityAnalysisAsync(DeviceCharacteristicsDto characteristics);
        protected abstract int CalculateSecurityScore(List<string> discrepancies, SecurityAnalysisDto analysis);
        protected abstract string DetermineTrustLevel(int securityScore, int discrepanciesCount);
        protected abstract string ComputeHash(string input);

        // Implémentations par défaut pour les méthodes restantes de l'interface
        public abstract Task<AuthenticationResultDto> ValidateSessionAsync(Guid terminalId, string sessionToken);
        public abstract Task RevokeSessionAsync(Guid terminalId, string sessionToken);
        public abstract Task<int> RevokeAllSessionsAsync(Guid terminalId);
        public abstract Task<AuthenticationInitiationResultDto> GenerateTestChallengeAsync(Guid terminalId, string challengeType);
    }
}
