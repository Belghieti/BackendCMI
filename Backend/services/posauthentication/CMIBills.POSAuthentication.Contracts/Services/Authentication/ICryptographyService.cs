using System;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>
    /// Interface pour les services de cryptographie RSA 2048 bits
    /// Gère la génération, validation et vérification des clés et signatures
    /// </summary>
    public interface ICryptographyService
    {
        /// <summary>
        /// Génère des données de challenge cryptographique aléatoires
        /// </summary>
        /// <param name="lengthInBytes">Longueur en octets (recommandé: 256)</param>
        /// <returns>Challenge data encodé en Base64</returns>
        Task<string> GenerateRandomChallengeAsync(int lengthInBytes);

        /// <summary>
        /// Vérifie une signature RSA avec la clé publique
        /// </summary>
        /// <param name="data">Données originales signées</param>
        /// <param name="signature">Signature RSA en Base64</param>
        /// <param name="publicKeyPem">Clé publique au format PEM</param>
        /// <returns>True si la signature est valide</returns>
        Task<bool> VerifyRSASignatureAsync(string data, string signature, string publicKeyPem);

        /// <summary>
        /// Valide le format et la taille d'une clé publique RSA
        /// </summary>
        /// <param name="publicKeyPem">Clé publique au format PEM</param>
        /// <returns>Task</returns>
        /// <exception cref="ArgumentException">Si la clé est invalide</exception>
        Task ValidateRSAPublicKeyAsync(string publicKeyPem);

        /// <summary>
        /// Calcule l'empreinte SHA-256 d'une clé publique
        /// </summary>
        /// <param name="publicKeyPem">Clé publique au format PEM</param>
        /// <returns>Empreinte SHA-256 en hexadécimal</returns>
        Task<string> ComputePublicKeyFingerprintAsync(string publicKeyPem);

        /// <summary>
        /// Extrait la clé publique RSA depuis un format PEM
        /// </summary>
        /// <param name="publicKeyPem">Clé publique au format PEM</param>
        /// <returns>Objet clé publique RSA</returns>
        Task<object> GetRSAPublicKeyAsync(string publicKeyPem);

        /// <summary>
        /// Chiffre des données avec une clé publique RSA
        /// </summary>
        /// <param name="data">Données à chiffrer</param>
        /// <param name="publicKeyPem">Clé publique au format PEM</param>
        /// <returns>Données chiffrées en Base64</returns>
        Task<string> EncryptWithRSAAsync(string data, string publicKeyPem);

        /// <summary>
        /// Génère un hash sécurisé SHA-256
        /// </summary>
        /// <param name="input">Données à hasher</param>
        /// <returns>Hash SHA-256 en hexadécimal</returns>
        Task<string> ComputeSHA256HashAsync(string input);

        /// <summary>
        /// Génère un salt cryptographique aléatoire
        /// </summary>
        /// <param name="lengthInBytes">Longueur en octets</param>
        /// <returns>Salt en Base64</returns>
        Task<string> GenerateRandomSaltAsync(int lengthInBytes);

        /// <summary>
        /// Valide l'intégrité d'une empreinte matérielle composite
        /// </summary>
        /// <param name="hardwareImprint">Empreinte matérielle</param>
        /// <returns>True si l'empreinte est valide</returns>
        Task<bool> ValidateHardwareImprintAsync(string hardwareImprint);

        /// <summary>
        /// Compare deux empreintes avec tolérance pour changements mineurs
        /// </summary>
        /// <param name="storedImprint">Empreinte stockée</param>
        /// <param name="currentImprint">Empreinte actuelle</param>
        /// <param name="toleranceLevel">Niveau de tolérance (0-100)</param>
        /// <returns>Score de similarité (0-100)</returns>
        Task<int> CompareHardwareImprintsAsync(string storedImprint, string currentImprint, int toleranceLevel = 95);

        /// <summary>
        /// Génère un nonce cryptographique unique
        /// </summary>
        /// <returns>Nonce en Base64</returns>
        Task<string> GenerateNonceAsync();

        /// <summary>
        /// Vérifie la force cryptographique d'une clé RSA
        /// </summary>
        /// <param name="publicKeyPem">Clé publique au format PEM</param>
        /// <returns>Score de force (0-100)</returns>
        Task<int> AssessKeyStrengthAsync(string publicKeyPem);

        bool VerifyTerminalImprint(string serialNumber, string macAddress, string providedImprint);
        string GenerateHardwareImprint(string serialNumber, string macAddress);
    }
}
 