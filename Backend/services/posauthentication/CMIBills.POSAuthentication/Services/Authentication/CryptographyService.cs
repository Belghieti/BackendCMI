using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Security;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Implémentation des services cryptographiques pour l'authentification TPE
    /// Gère les opérations RSA 2048 bits, validation signatures et empreintes matérielles
    /// </summary>
    public class CryptographyService : ICryptographyService, ITransientDependency
    {
        private readonly ILogger<CryptographyService> _logger;
        private static readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();
        private readonly HardwareImprintOptions _imprintOptions;

        public CryptographyService(ILogger<CryptographyService> logger, IOptions<HardwareImprintOptions> imprintOptions)
        {
            _logger = logger;
            _imprintOptions = imprintOptions.Value;
        }

        /// <summary>
        /// Génère des données de challenge cryptographique aléatoires
        /// </summary>
        public async Task<string> GenerateRandomChallengeAsync(int lengthInBytes)
        {
            try
            {
                if (lengthInBytes < 16 || lengthInBytes > 1024)
                {
                    throw new ArgumentException("Challenge length must be between 16 and 1024 bytes", nameof(lengthInBytes));
                }

                var challengeBytes = new byte[lengthInBytes];
                _rng.GetBytes(challengeBytes);

                // Ajouter timestamp et nonce pour unicité
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var nonce = Guid.NewGuid().ToByteArray();
                
                var combinedData = new byte[challengeBytes.Length + 8 + 16];
                Array.Copy(challengeBytes, 0, combinedData, 0, challengeBytes.Length);
                Array.Copy(BitConverter.GetBytes(timestamp), 0, combinedData, challengeBytes.Length, 8);
                Array.Copy(nonce, 0, combinedData, challengeBytes.Length + 8, 16);

                var result = Convert.ToBase64String(combinedData);
                
                _logger.LogDebug("Generated challenge of {Length} bytes (total: {TotalLength})", 
                    lengthInBytes, combinedData.Length);
                
                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate random challenge of {Length} bytes", lengthInBytes);
                throw;
            }
        }

        /// <summary>
        /// Vérifie une signature RSA avec la clé publique
        /// </summary>
        public async Task<bool> VerifyRSASignatureAsync(string data, string signature, string publicKeyPem)
        {
            try
            {
                if (string.IsNullOrEmpty(data) || string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(publicKeyPem))
                {
                    _logger.LogWarning("VerifyRSASignature called with null or empty parameters");
                    return false;
                }

                // Parser la clé publique PEM
                var publicKey = ParseRSAPublicKeyFromPem(publicKeyPem);
                if (publicKey == null)
                {
                    _logger.LogWarning("Failed to parse RSA public key from PEM format");
                    return false;
                }

                // Convertir les données en bytes
                var dataBytes = Encoding.UTF8.GetBytes(data);
                var signatureBytes = Convert.FromBase64String(signature);

                // Créer le vérificateur de signature
                var signer = SignerUtilities.GetSigner("SHA256withRSA");
                signer.Init(false, publicKey); // false = mode vérification
                signer.BlockUpdate(dataBytes, 0, dataBytes.Length);

                var isValid = signer.VerifySignature(signatureBytes);
                
                _logger.LogDebug("RSA signature verification result: {IsValid} for data length: {DataLength}", 
                    isValid, dataBytes.Length);
                
                return await Task.FromResult(isValid);
            }
            catch (FormatException ex)
            {
                _logger.LogWarning(ex, "Invalid signature format during RSA verification");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during RSA signature verification");
                return false;
            }
        }

        /// <summary>
        /// Valide le format et la taille d'une clé publique RSA
        /// </summary>
        public async Task ValidateRSAPublicKeyAsync(string publicKeyPem)
        {
            var startTime = DateTime.UtcNow;
            _logger.LogDebug("🔐 [TRACE] ValidateRSAPublicKeyAsync - Starting RSA public key validation");
            _logger.LogDebug("🔐 [TRACE] Public key length: {KeyLength} characters", publicKeyPem?.Length ?? 0);
            _logger.LogDebug("🔐 [TRACE] Public key preview: {KeyPreview}...", publicKeyPem?.Take(100));

            try
            {
                // 1. Validation de base - null/empty
                if (string.IsNullOrWhiteSpace(publicKeyPem))
                {
                    _logger.LogError("❌ [TRACE] Public key validation FAILED - Key is null or empty");
                    throw new ArgumentException("Public key PEM cannot be null or empty", nameof(publicKeyPem));
                }
                _logger.LogDebug("✅ [TRACE] Step 1/4: Null/empty validation passed");

                // 2. Vérifier le format PEM de base
                var hasBeginHeader = publicKeyPem.Contains("-----BEGIN");
                var hasEndHeader = publicKeyPem.Contains("-----END");
                _logger.LogDebug("🔐 [TRACE] PEM format check - HasBegin: {HasBegin}, HasEnd: {HasEnd}", hasBeginHeader, hasEndHeader);
                
                if (!hasBeginHeader || !hasEndHeader)
                {
                    _logger.LogError("❌ [TRACE] Public key validation FAILED - Invalid PEM format. HasBegin: {HasBegin}, HasEnd: {HasEnd}", 
                        hasBeginHeader, hasEndHeader);
                    _logger.LogDebug("❌ [TRACE] Provided key starts with: {KeyStart}", publicKeyPem?.Take(50));
                    _logger.LogDebug("❌ [TRACE] Provided key ends with: {KeyEnd}", publicKeyPem?.TakeLast(50));
                    throw new ArgumentException("Public key must be in PEM format");
                }
                _logger.LogDebug("✅ [TRACE] Step 2/4: PEM format validation passed");

                // 3. Parser et valider la clé
                var parseStartTime = DateTime.UtcNow;
                _logger.LogDebug("🔐 [TRACE] Starting RSA key parsing from PEM format");
                var publicKey = ParseRSAPublicKeyFromPem(publicKeyPem);
                var parseDuration = DateTime.UtcNow - parseStartTime;
                
                if (publicKey == null)
                {
                    _logger.LogError("❌ [TRACE] Public key validation FAILED - Parsing returned null after {Duration}ms", parseDuration.TotalMilliseconds);
                    throw new ArgumentException("Invalid RSA public key format");
                }
                _logger.LogDebug("✅ [TRACE] Step 3/4: RSA key parsing successful in {Duration}ms - Key type: {KeyType}", 
                    parseDuration.TotalMilliseconds, publicKey.GetType().Name);

                // 4. Vérifier la taille de la clé
                var keySize = ((RsaKeyParameters)publicKey).Modulus.BitLength;
                _logger.LogDebug("🔐 [TRACE] RSA key size detected: {KeySize} bits (Min: {MinSize}, Max: {MaxSize})", 
                    keySize, AuthenticationConsts.MinKeySize, AuthenticationConsts.MaxKeySize);
                
                if (keySize < AuthenticationConsts.MinKeySize)
                {
                    _logger.LogError("❌ [TRACE] Public key validation FAILED - Key size {KeySize} is below minimum {MinSize} bits", 
                        keySize, AuthenticationConsts.MinKeySize);
                    throw new ArgumentException($"RSA key size {keySize} is below minimum required {AuthenticationConsts.MinKeySize} bits");
                }

                if (keySize > AuthenticationConsts.MaxKeySize)
                {
                    _logger.LogError("❌ [TRACE] Public key validation FAILED - Key size {KeySize} exceeds maximum {MaxSize} bits", 
                        keySize, AuthenticationConsts.MaxKeySize);
                    throw new ArgumentException($"RSA key size {keySize} exceeds maximum allowed {AuthenticationConsts.MaxKeySize} bits");
                }
                _logger.LogDebug("✅ [TRACE] Step 4/4: RSA key size validation passed - {KeySize} bits is within acceptable range");

                var totalDuration = DateTime.UtcNow - startTime;
                _logger.LogInformation("🎉 [TRACE] ValidateRSAPublicKeyAsync completed successfully in {Duration}ms - Key size: {KeySize} bits", 
                    totalDuration.TotalMilliseconds, keySize);
                
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                var failureDuration = DateTime.UtcNow - startTime;
                _logger.LogError(ex, "❌ [TRACE] ValidateRSAPublicKeyAsync FAILED after {Duration}ms - Error: {ErrorMessage}", 
                    failureDuration.TotalMilliseconds, ex.Message);
                _logger.LogDebug("❌ [TRACE] Exception details - Type: {ExceptionType}, StackTrace: {StackTrace}", 
                    ex.GetType().Name, ex.StackTrace);
                throw;
            }
        }

        /// <summary>
        /// Calcule l'empreinte SHA-256 d'une clé publique
        /// </summary>
        public async Task<string> ComputePublicKeyFingerprintAsync(string publicKeyPem)
        {
            try
            {
                await ValidateRSAPublicKeyAsync(publicKeyPem);
                
                // Normaliser la clé (retirer headers/footers et whitespace)
                var normalizedKey = publicKeyPem
                    .Replace("-----BEGIN PUBLIC KEY-----", "")
                    .Replace("-----END PUBLIC KEY-----", "")
                    .Replace("-----BEGIN RSA PUBLIC KEY-----", "")
                    .Replace("-----END RSA PUBLIC KEY-----", "")
                    .Replace("\r", "")
                    .Replace("\n", "")
                    .Replace(" ", "");

                var keyBytes = Convert.FromBase64String(normalizedKey);
                var fingerprint = await ComputeSHA256HashAsync(Convert.ToBase64String(keyBytes));
                
                _logger.LogDebug("Computed public key fingerprint: {Fingerprint}", fingerprint);
                
                return fingerprint;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to compute public key fingerprint");
                throw;
            }
        }

        /// <summary>
        /// Extrait la clé publique RSA depuis un format PEM
        /// </summary>
        public async Task<object> GetRSAPublicKeyAsync(string publicKeyPem)
        {
            try
            {
                await ValidateRSAPublicKeyAsync(publicKeyPem);
                var publicKey = ParseRSAPublicKeyFromPem(publicKeyPem);
                return publicKey ?? throw new InvalidOperationException("Failed to parse RSA public key");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get RSA public key");
                throw;
            }
        }

        /// <summary>
        /// Chiffre des données avec une clé publique RSA
        /// </summary>
        public async Task<string> EncryptWithRSAAsync(string data, string publicKeyPem)
        {
            try
            {
                if (string.IsNullOrEmpty(data))
                {
                    throw new ArgumentException("Data to encrypt cannot be null or empty", nameof(data));
                }

                var publicKey = ParseRSAPublicKeyFromPem(publicKeyPem);
                if (publicKey == null)
                {
                    throw new ArgumentException("Invalid RSA public key");
                }

                var dataBytes = Encoding.UTF8.GetBytes(data);
                
                // Utiliser OAEP padding pour sécurité
                var cipher = CipherUtilities.GetCipher("RSA/ECB/OAEPWithSHA256AndMGF1Padding");
                cipher.Init(true, publicKey); // true = mode chiffrement
                
                var encryptedBytes = cipher.DoFinal(dataBytes);
                var result = Convert.ToBase64String(encryptedBytes);
                
                _logger.LogDebug("RSA encryption successful, data length: {DataLength}, encrypted length: {EncryptedLength}", 
                    dataBytes.Length, encryptedBytes.Length);
                
                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RSA encryption failed");
                throw;
            }
        }

        /// <summary>
        /// Génère un hash sécurisé SHA-256
        /// </summary>
        public async Task<string> ComputeSHA256HashAsync(string input)
        {
            try
            {
                if (string.IsNullOrEmpty(input))
                {
                    throw new ArgumentException("Input cannot be null or empty", nameof(input));
                }

                using var sha256 = SHA256.Create();
                var inputBytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = sha256.ComputeHash(inputBytes);
                var result = Convert.ToHexString(hashBytes);
                
                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SHA256 hash computation failed");
                throw;
            }
        }

        /// <summary>
        /// Génère un salt cryptographique aléatoire
        /// </summary>
        public async Task<string> GenerateRandomSaltAsync(int lengthInBytes)
        {
            try
            {
                if (lengthInBytes < 8 || lengthInBytes > 256)
                {
                    throw new ArgumentException("Salt length must be between 8 and 256 bytes", nameof(lengthInBytes));
                }

                var saltBytes = new byte[lengthInBytes];
                _rng.GetBytes(saltBytes);
                var result = Convert.ToBase64String(saltBytes);
                
                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate random salt of {Length} bytes", lengthInBytes);
                throw;
            }
        }

        /// <summary>
        /// Valide l'intégrité d'une empreinte matérielle composite
        /// </summary>
        public async Task<bool> ValidateHardwareImprintAsync(string hardwareImprint)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hardwareImprint))
                {
                    return false;
                }

                // Vérifier la longueur
                if (hardwareImprint.Length < AuthenticationConsts.HardwareImprintMinLength ||
                    hardwareImprint.Length > AuthenticationConsts.HardwareImprintMaxLength)
                {
                    return false;
                }

                // Vérifier que c'est une chaîne hexadécimale ou base64 valide
                try
                {
                    // Essayer de décoder comme base64
                    Convert.FromBase64String(hardwareImprint);
                    return await Task.FromResult(true);
                }
                catch
                {
                    // Essayer comme hexadécimal
                    try
                    {
                        Convert.FromHexString(hardwareImprint);
                        return await Task.FromResult(true);
                    }
                    catch
                    {
                        return await Task.FromResult(false);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hardware imprint validation failed");
                return false;
            }
        }

        /// <summary>
        /// Compare deux empreintes avec tolérance pour changements mineurs
        /// </summary>
        public async Task<int> CompareHardwareImprintsAsync(string storedImprint, string currentImprint, int toleranceLevel = 95)
        {
            try
            {
                if (string.IsNullOrEmpty(storedImprint) || string.IsNullOrEmpty(currentImprint))
                {
                    return 0;
                }

                // Comparaison exacte
                if (storedImprint == currentImprint)
                {
                    return 100;
                }

                // Comparaison avec tolérance (algorithme simple de similarité)
                var similarity = CalculateStringSimilarity(storedImprint, currentImprint);
                
                _logger.LogDebug("Hardware imprint similarity: {Similarity}% (tolerance: {Tolerance}%)", 
                    similarity, toleranceLevel);
                
                return await Task.FromResult(similarity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hardware imprint comparison failed");
                return 0;
            }
        }

        /// <summary>
        /// Génère un nonce cryptographique unique
        /// </summary>
        public async Task<string> GenerateNonceAsync()
        {
            try
            {
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var randomBytes = new byte[16];
                _rng.GetBytes(randomBytes);
                
                var nonceData = new byte[24]; // 8 bytes timestamp + 16 bytes random
                Array.Copy(BitConverter.GetBytes(timestamp), 0, nonceData, 0, 8);
                Array.Copy(randomBytes, 0, nonceData, 8, 16);
                
                var result = Convert.ToBase64String(nonceData);
                return await Task.FromResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate nonce");
                throw;
            }
        }

        /// <summary>
        /// Vérifie la force cryptographique d'une clé RSA
        /// </summary>
        public async Task<int> AssessKeyStrengthAsync(string publicKeyPem)
        {
            try
            {
                await ValidateRSAPublicKeyAsync(publicKeyPem);
                
                var publicKey = ParseRSAPublicKeyFromPem(publicKeyPem);
                var keySize = ((RsaKeyParameters)publicKey).Modulus.BitLength;
                
                // Score basé sur la taille de la clé
                var score = keySize switch
                {
                    >= 4096 => 100,
                    >= 3072 => 95,
                    >= 2048 => 85,
                    >= 1024 => 60,
                    _ => 30
                };

                // Pénalités pour les exposants faibles
                var exponent = ((RsaKeyParameters)publicKey).Exponent;
                if (exponent.IntValue == 3)
                {
                    score -= 15; // Exposant faible
                }

                score = Math.Max(0, Math.Min(100, score));
                
                _logger.LogDebug("RSA key strength assessment: {Score}/100 for {KeySize}-bit key", score, keySize);
                
                return await Task.FromResult(score);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Key strength assessment failed");
                return 0;
            }
        }


        /// <summary>
        /// Generate a hardware imprint hash for a terminal.
        /// </summary>
        /// <param name="serialNumber">Terminal serial number (required)</param>
        /// <param name="macAddress">MAC address (optional)</param>
        /// <returns>Base64 encoded SHA-256 hash</returns>
        public string GenerateHardwareImprint(string serialNumber, string macAddress)
        {
            if (string.IsNullOrWhiteSpace(serialNumber))
                throw new ArgumentException("Serial number cannot be empty.", nameof(serialNumber));

            var version = _imprintOptions.Version;
            var salt = _imprintOptions.Salt;
            var macPart = string.IsNullOrWhiteSpace(macAddress) ? "" : macAddress;

            var composite = string.Join("|", version, serialNumber.Trim(), macPart.Trim(), salt.Trim());

            _logger.LogDebug("Generating hardware imprint for terminal: {Serial}, composite: {Composite}", serialNumber, composite);

            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(composite);
            var hashBytes = sha.ComputeHash(bytes);
            var base64 = Convert.ToBase64String(hashBytes);

            _logger.LogDebug("Generated hardware imprint hash: {Hash}", base64);
            return base64;
        }

        public bool VerifyTerminalImprint(string serialNumber, string macAddress, string providedImprint)
        {
            var expected = GenerateHardwareImprint(serialNumber, macAddress);
            return expected == providedImprint;
        }

        #region Méthodes utilitaires privées

        /// <summary>
        /// Parse une clé publique RSA depuis le format PEM
        /// </summary>
        private AsymmetricKeyParameter ParseRSAPublicKeyFromPem(string publicKeyPem)
        {
            try
            {
                using var stringReader = new StringReader(publicKeyPem);
                var pemReader = new PemReader(stringReader);
                var pemObject = pemReader.ReadObject();

                return pemObject switch
                {
                    RsaKeyParameters rsaKey => rsaKey,
                    AsymmetricKeyParameter keyParam => keyParam,
                    _ => null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse RSA public key from PEM");
                return null;
            }
        }

        /// <summary>
        /// Calcule la similarité entre deux chaînes (algorithme simple)
        /// </summary>
        private int CalculateStringSimilarity(string str1, string str2)
        {
            if (str1 == str2) return 100;
            if (string.IsNullOrEmpty(str1) || string.IsNullOrEmpty(str2)) return 0;

            var maxLength = Math.Max(str1.Length, str2.Length);
            var distance = LevenshteinDistance(str1, str2);
            var similarity = (int)Math.Round((1.0 - (double)distance / maxLength) * 100);
            
            return Math.Max(0, similarity);
        }

        /// <summary>
        /// Calcule la distance de Levenshtein entre deux chaînes
        /// </summary>
        private int LevenshteinDistance(string str1, string str2)
        {
            var matrix = new int[str1.Length + 1, str2.Length + 1];

            for (int i = 0; i <= str1.Length; i++)
                matrix[i, 0] = i;

            for (int j = 0; j <= str2.Length; j++)
                matrix[0, j] = j;

            for (int i = 1; i <= str1.Length; i++)
            {
                for (int j = 1; j <= str2.Length; j++)
                {
                    var cost = str1[i - 1] == str2[j - 1] ? 0 : 1;
                    matrix[i, j] = Math.Min(
                        Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1),
                        matrix[i - 1, j - 1] + cost);
                }
            }

            return matrix[str1.Length, str2.Length];
        }

        #endregion
    }
}
 