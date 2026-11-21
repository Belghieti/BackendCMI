using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Shared.Fatourati
{
    /// <summary>
    /// AES-256-GCM implementation of <see cref="IFatouratiKeyProtector"/> keyed by a stable,
    /// config-provided key (<c>Fatourati:SecretEncryptionKey</c>, base64 32 bytes — injected via
    /// the <c>Fatourati__SecretEncryptionKey</c> env var in each service).
    ///
    /// Replaces <see cref="DataProtectionFatouratiKeyProtector"/>: unlike ASP.NET Data Protection
    /// (rotating keys, Redis-backed ring, per-instance in-memory cache), this uses one deterministic
    /// key shared by every service, so encrypt (MerchantConfiguration) and decrypt (Payment) always
    /// agree and survive any Redis flush / restart. Ciphertext is prefixed with "FAG1:" so it is
    /// distinguishable from legacy DP blobs ("CfDJ8...").
    /// </summary>
    [Dependency(ReplaceServices = true)]
    [ExposeServices(typeof(IFatouratiKeyProtector))]
    public class AesGcmFatouratiKeyProtector : IFatouratiKeyProtector, ISingletonDependency
    {
        private const string Prefix = "FAG1:"; // Fatourati AES-GCM v1
        private const int NonceSize = 12;
        private const int TagSize = 16;

        private readonly byte[] _key;

        public AesGcmFatouratiKeyProtector(IConfiguration configuration)
        {
            var b64 = configuration["Fatourati:SecretEncryptionKey"];
            if (string.IsNullOrWhiteSpace(b64))
            {
                throw new InvalidOperationException(
                    "Fatourati:SecretEncryptionKey is not configured (base64 32-byte AES key required).");
            }

            _key = Convert.FromBase64String(b64);
            if (_key.Length != 32)
            {
                throw new InvalidOperationException(
                    $"Fatourati:SecretEncryptionKey must decode to 32 bytes; got {_key.Length}.");
            }
        }

        public string Protect(string plainSecret)
        {
            var plaintext = Encoding.UTF8.GetBytes(plainSecret);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var cipher = new byte[plaintext.Length];
            var tag = new byte[TagSize];

            using (var aes = new AesGcm(_key, TagSize))
            {
                aes.Encrypt(nonce, plaintext, cipher, tag);
            }

            var combined = new byte[NonceSize + TagSize + cipher.Length];
            Buffer.BlockCopy(nonce, 0, combined, 0, NonceSize);
            Buffer.BlockCopy(tag, 0, combined, NonceSize, TagSize);
            Buffer.BlockCopy(cipher, 0, combined, NonceSize + TagSize, cipher.Length);

            return Prefix + Convert.ToBase64String(combined);
        }

        public string Unprotect(string encryptedSecret)
        {
            if (string.IsNullOrEmpty(encryptedSecret) || !encryptedSecret.StartsWith(Prefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Fatourati secret is not in AES-GCM format (legacy blob — re-run the seeder to migrate).");
            }

            var combined = Convert.FromBase64String(encryptedSecret.Substring(Prefix.Length));
            var plaintext = new byte[combined.Length - NonceSize - TagSize];

            using (var aes = new AesGcm(_key, TagSize))
            {
                aes.Decrypt(
                    combined.AsSpan(0, NonceSize),
                    combined.AsSpan(NonceSize + TagSize),
                    combined.AsSpan(NonceSize, TagSize),
                    plaintext);
            }

            return Encoding.UTF8.GetString(plaintext);
        }
    }
}
