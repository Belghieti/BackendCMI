using System.Security.Cryptography;
using System.Text;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.Services.QrCode
{
    [RemoteService(IsEnabled = false)]
    public abstract class CryptographyAppServiceBase : ApplicationService
    {
        private readonly byte[] _privateKey;
        public CryptographyAppServiceBase(IConfiguration configuration) {

            var keyString = configuration["Fatourati:PrivateKey"];
            if (string.IsNullOrEmpty(keyString) || keyString.Length != 32)
            {
                // This exception will stop the app from starting if the key is invalid, which is a good safety measure.
                throw new UserFriendlyException("Invalid or missing AES private key in configuration. It must be 32 characters (256 bits).");
            }
            _privateKey = Encoding.UTF8.GetBytes(keyString);
        }
        public Task<byte[]> EncryptAsync(string plainText)
        {
            using (var aesAlg = Aes.Create())
            {
                aesAlg.Key = _privateKey;
                aesAlg.Mode = CipherMode.ECB;       // As per the spec
                aesAlg.Padding = PaddingMode.PKCS7; // Standard padding

                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                using (var msEncrypt = new MemoryStream())
                {
                    using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    {
                        using (var swEncrypt = new StreamWriter(csEncrypt))
                        {
                            swEncrypt.Write(plainText);
                        }
                        return Task.FromResult(msEncrypt.ToArray());
                    }
                }
            }
        }

        public Task<string> DecryptAsync(byte[] cipherText)
        {
            string plaintext = null;

            using (var aesAlg = Aes.Create())
            {
                aesAlg.Key = _privateKey;
                aesAlg.Mode = CipherMode.ECB;
                aesAlg.Padding = PaddingMode.PKCS7;

                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                using (var msDecrypt = new MemoryStream(cipherText))
                {
                    using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    {
                        using (var srDecrypt = new StreamReader(csDecrypt))
                        {
                            plaintext = srDecrypt.ReadToEnd();
                        }
                    }
                }
            }

            return Task.FromResult(plaintext);
        }
    }
}
