using CMIBills.POSAuthentication.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Linq.Dynamic.Core.Tokenizer;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Implémentation des services de gestion des tokens de session JWT
    /// Gère la génération, validation, révocation et cache des tokens d'authentification TPE
    /// </summary>

    /// 
    public class SessionTokenService : ISessionTokenService, ITransientDependency
    {
        private readonly ILogger<SessionTokenService> _logger;
        private readonly IDistributedCache<SessionTokenInfo> _tokenCache;
        private readonly IDistributedCache<string> _blacklistCache;
        private readonly IClock _clock;
        private readonly JwtSecurityTokenHandler _tokenHandler;
        private readonly SessionTokenOptions _options;

        public SessionTokenService(
            ILogger<SessionTokenService> logger,
            IDistributedCache<SessionTokenInfo> tokenCache,
            IDistributedCache<string> blacklistCache,
            IClock clock,
            IOptions<SessionTokenOptions> options)
        {
            _logger = logger;
            _tokenCache = tokenCache;
            _blacklistCache = blacklistCache;
            _clock = clock;
            _tokenHandler = new JwtSecurityTokenHandler();
            _options = options.Value;
        }

        /// <summary>
        /// Génère un nouveau token de session pour un terminal
        /// </summary>
        public async Task<SessionTokenInfo> GenerateSessionTokenAsync(
            Guid terminalId,
            int expirationHours,
            Dictionary<string, string>? additionalClaims = null)
        {
            try
            {
                var tokenId = Guid.NewGuid();
                var now = _clock.Now;
                var expiresAt = now.AddHours(expirationHours);

                // Créer les claims du token
                var claims = new List<Claim>
                {
                    new Claim(JwtRegisteredClaimNames.Jti, tokenId.ToString()),
                    new Claim(JwtRegisteredClaimNames.Sub, terminalId.ToString()),
                    new Claim(JwtRegisteredClaimNames.Iat,
                        new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
                    new Claim("terminal_id", terminalId.ToString()),
                    new Claim("token_type", SessionTokenType.Standard),
                    new Claim("scope", "terminal_authentication")
                };

                // Ajouter les claims additionnels
                if (additionalClaims != null)
                {
                    foreach (var claim in additionalClaims)
                    {
                        claims.Add(new Claim(claim.Key, claim.Value));
                    }
                }

                // Créer le token JWT (signé puis chiffré -> JWE imbriqué : intégrité + confidentialité des claims)
                var tokenDescriptor = new SecurityTokenDescriptor
                {
                    Subject = new ClaimsIdentity(claims),
                    Expires = expiresAt,
                    SigningCredentials = new SigningCredentials(
                        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
                        SecurityAlgorithms.HmacSha256Signature),
                    EncryptingCredentials = new EncryptingCredentials(
                        GetEncryptionKey(),
                        SecurityAlgorithms.Aes256KW,
                        SecurityAlgorithms.Aes256CbcHmacSha512),
                    Issuer = _options.Issuer,
                    Audience = _options.Audience
                };

                var token = _tokenHandler.CreateToken(tokenDescriptor);
                var tokenString = _tokenHandler.WriteToken(token);

                // Créer les informations de session
                var sessionInfo = new SessionTokenInfo
                {
                    Id = tokenId,
                    Token = tokenString,
                    TerminalId = terminalId,
                    CreatedAt = now,
                    ExpiresAt = expiresAt,
                    Status = SessionTokenStatus.Active,
                    TokenType = SessionTokenType.Standard,
                    Claims = additionalClaims ?? new Dictionary<string, string>(),
                    UsageCount = 0
                };

                // Stocker en cache pour validation rapide
                var cacheKey = $"session_token:{tokenId}";
                await _tokenCache.SetAsync(cacheKey, sessionInfo, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpiration = expiresAt
                });

                // Indexer par terminal pour révocation en masse
                var terminalTokensKey = $"terminal_tokens:{terminalId}";
                var terminalTokens = await GetTerminalTokenListAsync(terminalId) ?? new List<Guid>();
                terminalTokens.Add(tokenId);
                var serializedTokens = string.Join(",", terminalTokens);
                await _blacklistCache.SetAsync(terminalTokensKey, serializedTokens, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromDays(1)
                });

                // SECURITY: never log the raw JWT - log the Jti (TokenId) only.
                _logger.LogInformation("Generated session token {TokenId} for terminal {TerminalId}, expires at {ExpiresAt}",
                    tokenId, terminalId, expiresAt);

                return sessionInfo;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate session token for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        /// <summary>
        /// Valide un token de session existant
        /// </summary>
        public async Task<SessionTokenInfo?> ValidateTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                {
                    return null;
                }

                // Déchiffrer le JWE puis valider la signature/issuer/audience/lifetime en une seule opération
                var jwtToken = DecryptAndValidate(token, validateLifetime: true);
                var tokenId = Guid.Parse(jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value ?? "");

                // Vérifier la blacklist
                if (await IsTokenBlacklistedAsync(tokenId))
                {
                    _logger.LogWarning("Token {TokenId} is blacklisted", tokenId);
                    return null;
                }

                // Récupérer depuis le cache
                var cacheKey = $"session_token:{tokenId}";
                var sessionInfo = await _tokenCache.GetAsync(cacheKey);

                if (sessionInfo == null)
                {
                    _logger.LogWarning("Token {TokenId} not found in cache", tokenId);
                    return null;
                }

                // Vérifier l'expiration
                if (sessionInfo.ExpiresAt <= _clock.Now)
                {
                    sessionInfo.Status = SessionTokenStatus.Expired;
                    await _tokenCache.RemoveAsync(cacheKey);
                    _logger.LogDebug("Token {TokenId} has expired", tokenId);
                    return null;
                }

                // Mettre à jour les statistiques d'usage
                sessionInfo.LastUsedAt = _clock.Now;
                sessionInfo.UsageCount++;
                await _tokenCache.SetAsync(cacheKey, sessionInfo, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpiration = sessionInfo.ExpiresAt
                });

                _logger.LogDebug("Token {TokenId} validated successfully, usage count: {UsageCount}",
                    tokenId, sessionInfo.UsageCount);

                return sessionInfo;
            }
            catch (SecurityTokenException ex)
            {
                _logger.LogWarning(ex, "Token validation failed due to security token exception");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Token validation failed");
                return null;
            }
        }

        /// <summary>
        /// Révoque un token de session spécifique
        /// </summary>
        public async Task<bool> RevokeTokenAsync(string token)
        {
            try
            {
                var jwtToken = DecryptAndValidate(token, validateLifetime: false);
                var tokenId = Guid.Parse(jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value ?? "");

                // Ajouter à la blacklist
                var blacklistKey = $"blacklist:{tokenId}";
                var expirationTime = jwtToken.ValidTo;

                await _blacklistCache.SetAsync(blacklistKey, "revoked", new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpiration = expirationTime
                });

                // Supprimer du cache actif
                var cacheKey = $"session_token:{tokenId}";
                await _tokenCache.RemoveAsync(cacheKey);

                _logger.LogInformation("Token {TokenId} has been revoked", tokenId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to revoke token");
                return false;
            }
        }

        /// <summary>
        /// Révoque tous les tokens actifs pour un terminal
        /// </summary>
        public async Task<int> RevokeAllTokensForTerminalAsync(Guid terminalId)
        {
            try
            {
                var terminalTokens = await GetTerminalTokenListAsync(terminalId);
                if (terminalTokens == null || !terminalTokens.Any())
                {
                    return 0;
                }

                var revokedCount = 0;
                var tasks = new List<Task>();

                foreach (var tokenId in terminalTokens)
                {
                    tasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            // Ajouter à la blacklist
                            var blacklistKey = $"blacklist:{tokenId}";
                            await _blacklistCache.SetAsync(blacklistKey, "revoked", new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                            {
                                AbsoluteExpiration = _clock.Now.AddDays(1) // Grace period
                            });

                            // Supprimer du cache actif
                            var cacheKey = $"session_token:{tokenId}";
                            await _tokenCache.RemoveAsync(cacheKey);

                            Interlocked.Increment(ref revokedCount);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to revoke token {TokenId} for terminal {TerminalId}",
                                tokenId, terminalId);
                        }
                    }));
                }

                await Task.WhenAll(tasks);

                // Nettoyer la liste des tokens du terminal
                var terminalTokensKey = $"terminal_tokens:{terminalId}";
                await _tokenCache.RemoveAsync(terminalTokensKey);

                _logger.LogInformation("Revoked {RevokedCount} tokens for terminal {TerminalId}",
                    revokedCount, terminalId);

                return revokedCount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to revoke all tokens for terminal {TerminalId}", terminalId);
                return 0;
            }
        }

        /// <summary>
        /// Vérifie si un token est dans la liste noire (révoqué)
        /// </summary>
        public async Task<bool> IsTokenBlacklistedAsync(Guid tokenId)
        {
            try
            {
                var blacklistKey = $"blacklist:{tokenId}";
                var result = await _blacklistCache.GetAsync(blacklistKey);
                return !string.IsNullOrEmpty(result);
            }
            catch (Exception ex)
            {
                // F-24: FAIL CLOSED. If we cannot confirm the token is NOT revoked (Redis error/outage),
                // treat it as revoked — otherwise a revoked POS session would be honored during any cache
                // disruption. Trades a little availability (sessions re-auth while Redis is down) for not
                // resurrecting revoked money-path sessions.
                _logger.LogError(ex, "Failed to check token blacklist status for {TokenId}; failing closed (treating as revoked)", tokenId);
                return true;
            }
        }

        /// <summary>
        /// Rafraîchit un token de session proche de l'expiration
        /// </summary>
        public async Task<SessionTokenInfo> RefreshTokenAsync(string token, int extensionHours)
        {
            try
            {
                var currentTokenInfo = await GetTokenInfoAsync(token);
                if (currentTokenInfo == null)
                {
                    throw new ArgumentException("Invalid token provided for refresh");
                }

                // Vérifier si le token est éligible au rafraîchissement
                var timeToExpiry = currentTokenInfo.ExpiresAt - _clock.Now;
                if (timeToExpiry.TotalHours > 2) // Seulement si expire dans moins de 2 heures
                {
                    throw new InvalidOperationException("Token is not eligible for refresh yet");
                }

                // Révoquer l'ancien token
                await RevokeTokenAsync(token);

                // Créer un nouveau token avec les mêmes claims
                var newToken = await GenerateSessionTokenAsync(
                    currentTokenInfo.TerminalId,
                    extensionHours,
                    currentTokenInfo.Claims
                );

                _logger.LogInformation("Refreshed token for terminal {TerminalId}, old token: {OldTokenId}, new token: {NewTokenId}",
                    currentTokenInfo.TerminalId, currentTokenInfo.Id, newToken.Id);

                return newToken;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh token");
                throw;
            }
        }

        /// <summary>
        /// Obtient les informations de session sans validation complète
        /// </summary>
        public async Task<SessionTokenInfo?> GetTokenInfoAsync(string token)
        {
            try
            {
                var jwtToken = DecryptAndValidate(token, validateLifetime: false);
                var tokenId = Guid.Parse(jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value ?? "");

                var cacheKey = $"session_token:{tokenId}";
                return await _tokenCache.GetAsync(cacheKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get token info");
                return null;
            }
        }

        /// <summary>
        /// Liste tous les tokens actifs pour un terminal
        /// </summary>
        public async Task<List<SessionTokenInfo>> GetActiveTokensForTerminalAsync(Guid terminalId)
        {
            try
            {
                var tokenIds = await GetTerminalTokenListAsync(terminalId);
                if (tokenIds == null || !tokenIds.Any())
                {
                    return new List<SessionTokenInfo>();
                }

                var activeTokens = new List<SessionTokenInfo>();
                var tasks = tokenIds.Select(async tokenId =>
                {
                    var cacheKey = $"session_token:{tokenId}";
                    var tokenInfo = await _tokenCache.GetAsync(cacheKey);

                    if (tokenInfo != null &&
                        tokenInfo.ExpiresAt > _clock.Now &&
                        !await IsTokenBlacklistedAsync(tokenId))
                    {
                        lock (activeTokens)
                        {
                            activeTokens.Add(tokenInfo);
                        }
                    }
                });

                await Task.WhenAll(tasks);
                return activeTokens.OrderByDescending(t => t.CreatedAt).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get active tokens for terminal {TerminalId}", terminalId);
                return new List<SessionTokenInfo>();
            }
        }

        /// <summary>
        /// Nettoie les tokens expirés de la liste noire
        /// </summary>
        public async Task<int> CleanupExpiredTokensAsync(int olderThanHours = 24)
        {
            try
            {
                // Cette implémentation simple nécessiterait une amélioration avec Redis SCAN
                // Pour l'instant, on retourne 0 car le cache distribué gère l'expiration automatiquement
                _logger.LogInformation("Token cleanup completed (automatic expiration handled by cache)");
                return 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cleanup expired tokens");
                return 0;
            }
        }

        /// <summary>
        /// Génère un token temporaire pour les opérations spéciales
        /// </summary>
        public async Task<SessionTokenInfo> GenerateTemporaryTokenAsync(
            Guid terminalId,
            string operation,
            int expirationMinutes)
        {
            try
            {
                if (expirationMinutes > 60)
                {
                    throw new ArgumentException("Temporary token cannot exceed 60 minutes expiration");
                }

                var additionalClaims = new Dictionary<string, string>
                {
                    {"token_type", SessionTokenType.Temporary},
                    {"allowed_operation", operation},
                    {"operation_scope", "limited"}
                };

                var tokenInfo = await GenerateSessionTokenAsync(
                    terminalId,
                    0, // Pas d'heures, on utilise les minutes
                    additionalClaims
                );

                // Ajuster l'expiration en minutes
                tokenInfo.ExpiresAt = tokenInfo.CreatedAt.AddMinutes(expirationMinutes);
                tokenInfo.TokenType = SessionTokenType.Temporary;
                tokenInfo.AllowedOperation = operation;

                // Mettre à jour le cache avec la nouvelle expiration.
                var cacheKey = $"session_token:{tokenInfo.Id}";
                await _tokenCache.SetAsync(cacheKey, tokenInfo, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpiration = tokenInfo.ExpiresAt
                });

                _logger.LogInformation("Generated temporary token {TokenId} for terminal {TerminalId}, operation: {Operation}, expires in {Minutes} minutes",
                    tokenInfo.Id, terminalId, operation, expirationMinutes);

                return tokenInfo;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate temporary token for terminal {TerminalId}", terminalId);
                throw;
            }
        }

        #region Méthodes utilitaires privées

        /// <summary>
        /// Dérive la clé de chiffrement symétrique (KEK 256 bits) à partir du secret existant.
        /// SHA-256 produit exactement 32 octets, requis par Aes256KW. Aucune config supplémentaire nécessaire.
        /// </summary>
        private SymmetricSecurityKey GetEncryptionKey()
            => new SymmetricSecurityKey(SHA256.HashData(Encoding.UTF8.GetBytes(_options.SecretKey)));

        /// <summary>
        /// Déchiffre le JWE (nested JWS) et valide signature/issuer/audience/(lifetime), puis retourne le JWT interne.
        /// NOTE: les anciens tokens JWS (émis avant ce changement) échoueront au déchiffrement -
        /// c'est attendu, les sessions sont de courte durée, les clients se ré-authentifient.
        /// </summary>
        private JwtSecurityToken DecryptAndValidate(string token, bool validateLifetime)
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
                TokenDecryptionKey = GetEncryptionKey(),
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = true,
                ValidAudience = _options.Audience,
                ValidateLifetime = validateLifetime,
                ClockSkew = TimeSpan.FromMinutes(5)
            };

            _tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
            return (JwtSecurityToken)validatedToken;
        }

        private async Task<List<Guid>?> GetTerminalTokenListAsync(Guid terminalId)
        {
            try
            {
                var terminalTokensKey = $"terminal_tokens:{terminalId}";
                var serializedTokens = await _blacklistCache.GetAsync(terminalTokensKey);

                if (string.IsNullOrEmpty(serializedTokens))
                    return new List<Guid>();

                return serializedTokens.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                      .Select(s => Guid.TryParse(s, out var guid) ? guid : Guid.Empty)
                                      .Where(g => g != Guid.Empty)
                                      .ToList();
            }
            catch
            {
                return new List<Guid>();
            }
        }

        #endregion
    }

    /// <summary>
    /// Options de configuration pour les tokens de session
    /// </summary>
    public class SessionTokenOptions
    {
        public string SecretKey { get; set; } = "CMI_Bills_TPE_Authentication_Secret_Key_2024_RSA_2048_Secure";
        public string Issuer { get; set; } = "CMIBills.POSAuthentication";
        public string Audience { get; set; } = "CMIBills.TPE.Terminals";
        public int DefaultExpirationHours { get; set; } = 8;
        public int RefreshThresholdHours { get; set; } = 2;
    }


    //public class SessionTokenService : ISessionTokenService, ITransientDependency
    //{
    //    private readonly ILogger<SessionTokenService> _logger;
    //    private readonly IDistributedCache<SessionTokenInfo> _tokenCache;
    //    private readonly IDistributedCache<string> _blacklistCache;
    //    private readonly IDistributedCache<HashSet<Guid>> _terminalTokensCache;
    //    private readonly IClock _clock;
    //    private readonly JwtSecurityTokenHandler _tokenHandler;
    //    private readonly SessionTokenOptions _options;
    //    private readonly SemaphoreSlim _terminalLock = new SemaphoreSlim(1, 1);

    //    public SessionTokenService(
    //        ILogger<SessionTokenService> logger,
    //        IDistributedCache<SessionTokenInfo> tokenCache,
    //        IDistributedCache<string> blacklistCache,
    //        IDistributedCache<HashSet<Guid>> terminalTokensCache,
    //        IClock clock,
    //        IOptions<SessionTokenOptions> options)
    //    {
    //        _logger = logger;
    //        _tokenCache = tokenCache;
    //        _blacklistCache = blacklistCache;
    //        _terminalTokensCache = terminalTokensCache;
    //        _clock = clock;
    //        _tokenHandler = new JwtSecurityTokenHandler();
    //        _options = options.Value;

    //        ValidateConfiguration();
    //    }

    //    private void ValidateConfiguration()
    //    {
    //        if (string.IsNullOrWhiteSpace(_options.SecretKey))
    //        {
    //            throw new AbpException("SessionTokenOptions.SecretKey must be configured in appsettings.json");
    //        }

    //        if (_options.SecretKey.Length < 32)
    //        {
    //            throw new AbpException("SessionTokenOptions.SecretKey must be at least 32 characters (256 bits)");
    //        }
    //    }

    //    /// <summary>
    //    /// Génère un nouveau token de session pour un terminal
    //    /// </summary>
    //    public async Task<SessionTokenInfo> GenerateSessionTokenAsync(
    //        Guid terminalId,
    //        int expirationHours,
    //        Dictionary<string, string>? additionalClaims = null)
    //    {
    //        try
    //        {
    //            var tokenId = Guid.NewGuid();
    //            var now = _clock.Now;
    //            var expiresAt = now.AddHours(expirationHours);

    //            // Créer les claims du token
    //            var claims = new List<Claim>
    //            {
    //                new Claim(JwtRegisteredClaimNames.Jti, tokenId.ToString()),
    //                new Claim(JwtRegisteredClaimNames.Sub, terminalId.ToString()),
    //                new Claim(JwtRegisteredClaimNames.Iat,
    //                    new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
    //                new Claim("terminal_id", terminalId.ToString()),
    //                new Claim("token_type", SessionTokenType.Standard),
    //                new Claim("scope", "terminal_authentication")
    //            };

    //            // Ajouter les claims additionnels
    //            if (additionalClaims != null)
    //            {
    //                foreach (var claim in additionalClaims)
    //                {
    //                    claims.Add(new Claim(claim.Key, claim.Value));
    //                }
    //            }

    //            // Créer le token JWT
    //            var tokenDescriptor = new SecurityTokenDescriptor
    //            {
    //                Subject = new ClaimsIdentity(claims),
    //                Expires = expiresAt,
    //                SigningCredentials = new SigningCredentials(
    //                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
    //                    SecurityAlgorithms.HmacSha256Signature),
    //                Issuer = _options.Issuer,
    //                Audience = _options.Audience
    //            };

    //            var token = _tokenHandler.CreateToken(tokenDescriptor);
    //            var tokenString = _tokenHandler.WriteToken(token);

    //            // Créer les informations de session
    //            var sessionInfo = new SessionTokenInfo
    //            {
    //                Id = tokenId,
    //                Token = tokenString,
    //                TerminalId = terminalId,
    //                CreatedAt = now,
    //                ExpiresAt = expiresAt,
    //                Status = SessionTokenStatus.Active,
    //                TokenType = SessionTokenType.Standard,
    //                Claims = additionalClaims ?? new Dictionary<string, string>(),
    //                UsageCount = 0
    //            };

    //            // Stocker en cache pour validation rapide
    //            var cacheKey = $"session_token:{tokenId}";
    //            await _tokenCache.SetAsync(cacheKey, sessionInfo, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
    //            {
    //                AbsoluteExpiration = expiresAt
    //            });

    //            // Indexer par terminal pour révocation en masse (avec lock pour éviter race conditions)
    //            await AddTokenToTerminalListAsync(terminalId, tokenId, expiresAt);

    //            _logger.LogInformation(
    //                "Generated session token {TokenId} for terminal {TerminalId}, expires at {ExpiresAt}",
    //                tokenId, terminalId, expiresAt);

    //            return sessionInfo;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to generate session token for terminal {TerminalId}", terminalId);
    //            throw;
    //        }
    //    }

    //    /// <summary>
    //    /// Valide un token de session existant
    //    /// </summary>
    //    public async Task<SessionTokenInfo?> ValidateTokenAsync(string token)
    //    {
    //        try
    //        {
    //            if (string.IsNullOrWhiteSpace(token))
    //            {
    //                _logger.LogWarning("Attempted to validate null or empty token");
    //                return null;
    //            }

    //            // D'abord valider la signature JWT avant de faire confiance aux claims
    //            var validationParameters = new TokenValidationParameters
    //            {
    //                ValidateIssuerSigningKey = true,
    //                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
    //                ValidateIssuer = true,
    //                ValidIssuer = _options.Issuer,
    //                ValidateAudience = true,
    //                ValidAudience = _options.Audience,
    //                ValidateLifetime = true,
    //                ClockSkew = TimeSpan.FromMinutes(5)
    //            };

    //            SecurityToken validatedToken;
    //            ClaimsPrincipal principal;

    //            try
    //            {
    //                principal = _tokenHandler.ValidateToken(token, validationParameters, out validatedToken);
    //            }
    //            catch (SecurityTokenException ex)
    //            {
    //                _logger.LogWarning(ex, "Token validation failed due to security token exception");
    //                return null;
    //            }

    //            // Maintenant on peut faire confiance aux claims
    //            var jwtToken = validatedToken as JwtSecurityToken;
    //            var tokenIdClaim = jwtToken?.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;

    //            if (string.IsNullOrEmpty(tokenIdClaim) || !Guid.TryParse(tokenIdClaim, out var tokenId))
    //            {
    //                _logger.LogWarning("Token missing or invalid JTI claim");
    //                return null;
    //            }

    //            // Vérifier la blacklist (fail closed: si erreur, considérer comme blacklisté)
    //            var isBlacklisted = await IsTokenBlacklistedAsync(tokenId);
    //            if (isBlacklisted == null)
    //            {
    //                _logger.LogError("Failed to check blacklist status for token {TokenId}, denying access", tokenId);
    //                return null;
    //            }

    //            if (isBlacklisted == true)
    //            {
    //                _logger.LogWarning("Token {TokenId} is blacklisted", tokenId);
    //                return null;
    //            }

    //            // Récupérer depuis le cache
    //            var cacheKey = $"session_token:{tokenId}";
    //            var sessionInfo = await _tokenCache.GetAsync(cacheKey);

    //            if (sessionInfo == null)
    //            {
    //                _logger.LogWarning("Token {TokenId} not found in cache", tokenId);
    //                return null;
    //            }

    //            // Vérifier l'expiration
    //            if (sessionInfo.ExpiresAt <= _clock.Now)
    //            {
    //                sessionInfo.Status = SessionTokenStatus.Expired;
    //                await _tokenCache.RemoveAsync(cacheKey);
    //                _logger.LogDebug("Token {TokenId} has expired", tokenId);
    //                return null;
    //            }

    //            // Mettre à jour les statistiques d'usage
    //            sessionInfo.LastUsedAt = _clock.Now;
    //            sessionInfo.UsageCount++;
    //            await _tokenCache.SetAsync(cacheKey, sessionInfo, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
    //            {
    //                AbsoluteExpiration = sessionInfo.ExpiresAt
    //            });

    //            _logger.LogDebug("Token {TokenId} validated successfully, usage count: {UsageCount}",
    //                tokenId, sessionInfo.UsageCount);

    //            return sessionInfo;
    //        }
    //        catch (SecurityTokenException ex)
    //        {
    //            _logger.LogWarning(ex, "Token validation failed due to security token exception");
    //            return null;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Token validation failed with unexpected error");
    //            return null;
    //        }
    //    }

    //    /// <summary>
    //    /// Révoque un token de session spécifique
    //    /// </summary>
    //    public async Task<bool> RevokeTokenAsync(string token)
    //    {
    //        try
    //        {
    //            // Valider d'abord la signature pour s'assurer que le token est légitime
    //            var validationParameters = new TokenValidationParameters
    //            {
    //                ValidateIssuerSigningKey = true,
    //                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
    //                ValidateIssuer = true,
    //                ValidIssuer = _options.Issuer,
    //                ValidateAudience = true,
    //                ValidAudience = _options.Audience,
    //                ValidateLifetime = false // On ne vérifie pas l'expiration pour la révocation
    //            };

    //            SecurityToken validatedToken;
    //            _tokenHandler.ValidateToken(token, validationParameters, out validatedToken);

    //            var jwtToken = validatedToken as JwtSecurityToken;
    //            var tokenIdClaim = jwtToken?.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;

    //            if (string.IsNullOrEmpty(tokenIdClaim) || !Guid.TryParse(tokenIdClaim, out var tokenId))
    //            {
    //                _logger.LogWarning("Cannot revoke token: missing or invalid JTI claim");
    //                return false;
    //            }

    //            // Ajouter à la blacklist
    //            var blacklistKey = $"blacklist:{tokenId}";
    //            var expirationTime = jwtToken.ValidTo;

    //            await _blacklistCache.SetAsync(blacklistKey, "revoked", new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
    //            {
    //                AbsoluteExpiration = expirationTime
    //            });

    //            // Supprimer du cache actif
    //            var cacheKey = $"session_token:{tokenId}";
    //            await _tokenCache.RemoveAsync(cacheKey);

    //            _logger.LogInformation("Token {TokenId} has been revoked", tokenId);
    //            return true;
    //        }
    //        catch (SecurityTokenException ex)
    //        {
    //            _logger.LogWarning(ex, "Failed to revoke token: invalid token signature");
    //            return false;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to revoke token");
    //            return false;
    //        }
    //    }

    //    /// <summary>
    //    /// Révoque tous les tokens actifs pour un terminal
    //    /// </summary>
    //    public async Task<int> RevokeAllTokensForTerminalAsync(Guid terminalId)
    //    {
    //        try
    //        {
    //            var terminalTokens = await GetTerminalTokenListAsync(terminalId);
    //            if (terminalTokens == null || !terminalTokens.Any())
    //            {
    //                _logger.LogInformation("No tokens found to revoke for terminal {TerminalId}", terminalId);
    //                return 0;
    //            }

    //            var revokedCount = 0;
    //            var tasks = new List<Task>();

    //            foreach (var tokenId in terminalTokens)
    //            {
    //                tasks.Add(Task.Run(async () =>
    //                {
    //                    try
    //                    {
    //                        // Ajouter à la blacklist
    //                        var blacklistKey = $"blacklist:{tokenId}";
    //                        await _blacklistCache.SetAsync(blacklistKey, "revoked", new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
    //                        {
    //                            AbsoluteExpiration = _clock.Now.AddDays(1) // Grace period
    //                        });

    //                        // Supprimer du cache actif
    //                        var cacheKey = $"session_token:{tokenId}";
    //                        await _tokenCache.RemoveAsync(cacheKey);

    //                        Interlocked.Increment(ref revokedCount);
    //                    }
    //                    catch (Exception ex)
    //                    {
    //                        _logger.LogWarning(ex, "Failed to revoke token {TokenId} for terminal {TerminalId}",
    //                            tokenId, terminalId);
    //                    }
    //                }));
    //            }

    //            await Task.WhenAll(tasks);

    //            // Nettoyer la liste des tokens du terminal
    //            var terminalTokensKey = $"terminal_tokens:{terminalId}";
    //            await _terminalTokensCache.RemoveAsync(terminalTokensKey);

    //            _logger.LogInformation("Revoked {RevokedCount} tokens for terminal {TerminalId}",
    //                revokedCount, terminalId);

    //            return revokedCount;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to revoke all tokens for terminal {TerminalId}", terminalId);
    //            return 0;
    //        }
    //    }

    //    /// <summary>
    //    /// Vérifie si un token est dans la liste noire (révoqué)
    //    /// Returns: true if blacklisted, false if not blacklisted, null if error (fail closed)
    //    /// </summary>
    //    public async Task<bool?> IsTokenBlacklistedAsync(Guid tokenId)
    //    {
    //        try
    //        {
    //            var blacklistKey = $"blacklist:{tokenId}";
    //            var result = await _blacklistCache.GetAsync(blacklistKey);
    //            return !string.IsNullOrEmpty(result);
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to check token blacklist status for {TokenId}", tokenId);
    //            return null; // Retourner null pour indiquer une erreur, permettant au appelant de fail closed
    //        }
    //    }

    //    /// <summary>
    //    /// Rafraîchit un token de session proche de l'expiration
    //    /// </summary>
    //    public async Task<SessionTokenInfo> RefreshTokenAsync(string token, int extensionHours)
    //    {
    //        try
    //        {
    //            var currentTokenInfo = await GetTokenInfoAsync(token);
    //            if (currentTokenInfo == null)
    //            {
    //                throw new BusinessException("INVALID_TOKEN", "Invalid token provided for refresh");
    //            }

    //            // Vérifier si le token est éligible au rafraîchissement (utiliser la config)
    //            var timeToExpiry = currentTokenInfo.ExpiresAt - _clock.Now;
    //            if (timeToExpiry.TotalHours > _options.RefreshThresholdHours)
    //            {
    //                throw new BusinessException(
    //                    "TOKEN_NOT_ELIGIBLE",
    //                    $"Token is not eligible for refresh yet. Only tokens expiring within {_options.RefreshThresholdHours} hours can be refreshed.");
    //            }

    //            // Révoquer l'ancien token
    //            await RevokeTokenAsync(token);

    //            // Créer un nouveau token avec les mêmes claims
    //            var newToken = await GenerateSessionTokenAsync(
    //                currentTokenInfo.TerminalId,
    //                extensionHours,
    //                currentTokenInfo.Claims
    //            );

    //            _logger.LogInformation(
    //                "Refreshed token for terminal {TerminalId}, old token: {OldTokenId}, new token: {NewTokenId}",
    //                currentTokenInfo.TerminalId, currentTokenInfo.Id, newToken.Id);

    //            return newToken;
    //        }
    //        catch (BusinessException)
    //        {
    //            throw;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to refresh token");
    //            throw new BusinessException("REFRESH_FAILED", "Failed to refresh token", ex);
    //        }
    //    }

    //    /// <summary>
    //    /// Obtient les informations de session sans validation complète
    //    /// </summary>
    //    public async Task<SessionTokenInfo?> GetTokenInfoAsync(string token)
    //    {
    //        try
    //        {
    //            // Valider la signature avant de faire confiance aux claims
    //            var validationParameters = new TokenValidationParameters
    //            {
    //                ValidateIssuerSigningKey = true,
    //                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
    //                ValidateIssuer = true,
    //                ValidIssuer = _options.Issuer,
    //                ValidateAudience = true,
    //                ValidAudience = _options.Audience,
    //                ValidateLifetime = false // On ne vérifie pas l'expiration ici
    //            };

    //            SecurityToken validatedToken;
    //            _tokenHandler.ValidateToken(token, validationParameters, out validatedToken);

    //            var jwtToken = validatedToken as JwtSecurityToken;
    //            var tokenIdClaim = jwtToken?.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;

    //            if (string.IsNullOrEmpty(tokenIdClaim) || !Guid.TryParse(tokenIdClaim, out var tokenId))
    //            {
    //                return null;
    //            }

    //            var cacheKey = $"session_token:{tokenId}";
    //            return await _tokenCache.GetAsync(cacheKey);
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to get token info");
    //            return null;
    //        }
    //    }

    //    /// <summary>
    //    /// Liste tous les tokens actifs pour un terminal
    //    /// </summary>
    //    public async Task<List<SessionTokenInfo>> GetActiveTokensForTerminalAsync(Guid terminalId)
    //    {
    //        try
    //        {
    //            var tokenIds = await GetTerminalTokenListAsync(terminalId);
    //            if (tokenIds == null || !tokenIds.Any())
    //            {
    //                return new List<SessionTokenInfo>();
    //            }

    //            var activeTokens = new ConcurrentBag<SessionTokenInfo>();
    //            var tasks = tokenIds.Select(async tokenId =>
    //            {
    //                try
    //                {
    //                    var cacheKey = $"session_token:{tokenId}";
    //                    var tokenInfo = await _tokenCache.GetAsync(cacheKey);

    //                    if (tokenInfo != null && tokenInfo.ExpiresAt > _clock.Now)
    //                    {
    //                        var isBlacklisted = await IsTokenBlacklistedAsync(tokenId);
    //                        if (isBlacklisted == false) // Only add if definitely not blacklisted
    //                        {
    //                            activeTokens.Add(tokenInfo);
    //                        }
    //                    }
    //                }
    //                catch (Exception ex)
    //                {
    //                    _logger.LogWarning(ex, "Failed to retrieve token {TokenId} for terminal {TerminalId}",
    //                        tokenId, terminalId);
    //                }
    //            });

    //            await Task.WhenAll(tasks);
    //            return activeTokens.OrderByDescending(t => t.CreatedAt).ToList();
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to get active tokens for terminal {TerminalId}", terminalId);
    //            return new List<SessionTokenInfo>();
    //        }
    //    }

    //    /// <summary>
    //    /// Nettoie les tokens expirés de la liste noire
    //    /// </summary>
    //    public async Task<int> CleanupExpiredTokensAsync(int olderThanHours = 24)
    //    {
    //        try
    //        {
    //            // Cette implémentation simple nécessiterait une amélioration avec Redis SCAN
    //            // Pour l'instant, on retourne 0 car le cache distribué gère l'expiration automatiquement
    //            _logger.LogInformation("Token cleanup completed (automatic expiration handled by cache)");
    //            return 0;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to cleanup expired tokens");
    //            return 0;
    //        }
    //    }

    //    /// <summary>
    //    /// Génère un token temporaire pour les opérations spéciales
    //    /// </summary>
    //    public async Task<SessionTokenInfo> GenerateTemporaryTokenAsync(
    //        Guid terminalId,
    //        string operation,
    //        int expirationMinutes)
    //    {
    //        try
    //        {
    //            if (expirationMinutes > 60)
    //            {
    //                throw new ArgumentException("Temporary token cannot exceed 60 minutes expiration");
    //            }

    //            var tokenId = Guid.NewGuid();
    //            var now = _clock.Now;
    //            var expiresAt = now.AddMinutes(expirationMinutes);

    //            var additionalClaims = new Dictionary<string, string>
    //            {
    //                {"token_type", SessionTokenType.Temporary},
    //                {"allowed_operation", operation},
    //                {"operation_scope", "limited"}
    //            };

    //            // Créer les claims du token
    //            var claims = new List<Claim>
    //            {
    //                new Claim(JwtRegisteredClaimNames.Jti, tokenId.ToString()),
    //                new Claim(JwtRegisteredClaimNames.Sub, terminalId.ToString()),
    //                new Claim(JwtRegisteredClaimNames.Iat,
    //                    new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
    //                new Claim("terminal_id", terminalId.ToString()),
    //                new Claim("token_type", SessionTokenType.Temporary),
    //                new Claim("allowed_operation", operation),
    //                new Claim("scope", "terminal_authentication"),
    //                new Claim("operation_scope", "limited")
    //            };

    //            // Créer le token JWT avec la bonne expiration dès le début
    //            var tokenDescriptor = new SecurityTokenDescriptor
    //            {
    //                Subject = new ClaimsIdentity(claims),
    //                Expires = expiresAt,
    //                SigningCredentials = new SigningCredentials(
    //                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
    //                    SecurityAlgorithms.HmacSha256Signature),
    //                Issuer = _options.Issuer,
    //                Audience = _options.Audience
    //            };

    //            var token = _tokenHandler.CreateToken(tokenDescriptor);
    //            var tokenString = _tokenHandler.WriteToken(token);

    //            // Créer les informations de session
    //            var tokenInfo = new SessionTokenInfo
    //            {
    //                Id = tokenId,
    //                Token = tokenString,
    //                TerminalId = terminalId,
    //                CreatedAt = now,
    //                ExpiresAt = expiresAt,
    //                Status = SessionTokenStatus.Active,
    //                TokenType = SessionTokenType.Temporary,
    //                AllowedOperation = operation,
    //                Claims = additionalClaims,
    //                UsageCount = 0
    //            };

    //            // Stocker dans le cache avec la bonne expiration
    //            var cacheKey = $"session_token:{tokenInfo.Id}";
    //            await _tokenCache.SetAsync(cacheKey, tokenInfo, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
    //            {
    //                AbsoluteExpiration = tokenInfo.ExpiresAt
    //            });

    //            // Ajouter à la liste des tokens du terminal
    //            await AddTokenToTerminalListAsync(terminalId, tokenId, expiresAt);

    //            _logger.LogInformation(
    //                "Generated temporary token {TokenId} for terminal {TerminalId}, operation: {Operation}, expires in {Minutes} minutes",
    //                tokenInfo.Id, terminalId, operation, expirationMinutes);

    //            return tokenInfo;
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to generate temporary token for terminal {TerminalId}", terminalId);
    //            throw;
    //        }
    //    }

    //    #region Méthodes utilitaires privées

    //    private async Task<HashSet<Guid>> GetTerminalTokenListAsync(Guid terminalId)
    //    {
    //        try
    //        {
    //            var terminalTokensKey = $"terminal_tokens:{terminalId}";
    //            var tokenSet = await _terminalTokensCache.GetAsync(terminalTokensKey);
    //            return tokenSet ?? new HashSet<Guid>();
    //        }
    //        catch (Exception ex)
    //        {
    //            _logger.LogError(ex, "Failed to get terminal token list for {TerminalId}", terminalId);
    //            return new HashSet<Guid>();
    //        }
    //    }

    //    private async Task AddTokenToTerminalListAsync(Guid terminalId, Guid tokenId, DateTime expiresAt)
    //    {
    //        await _terminalLock.WaitAsync();
    //        try
    //        {
    //            var terminalTokensKey = $"terminal_tokens:{terminalId}";
    //            var tokenSet = await GetTerminalTokenListAsync(terminalId);
    //            tokenSet.Add(tokenId);

    //            await _terminalTokensCache.SetAsync(terminalTokensKey, tokenSet,
    //                new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
    //                {
    //                    SlidingExpiration = TimeSpan.FromDays(1)
    //                });
    //        }
    //        finally
    //        {
    //            _terminalLock.Release();
    //        }
    //    }

    //    Task<bool> ISessionTokenService.IsTokenBlacklistedAsync(Guid tokenId)
    //    {
    //        throw new NotImplementedException();
    //    }

    //    #endregion
    //}

    ///// <summary>
    ///// Options de configuration pour les tokens de session
    ///// </summary>
    //public class SessionTokenOptions
    //{
    //    public string SecretKey { get; set; } = string.Empty;
    //    public string Issuer { get; set; } = "CMIBills.POSAuthentication";
    //    public string Audience { get; set; } = "CMIBills.TPE.Terminals";
    //    public int DefaultExpirationHours { get; set; } = 8;
    //    public int RefreshThresholdHours { get; set; } = 2;
    //}
}
 