using CMIBills.Payment.Services.Dtos.QrCode;
using QRCoder;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.Services.QrCode
{
    public abstract class QrCodeAppServiceBase : ApplicationService
    {
        private readonly ICryptographyAppService _cryptographyAppService;

        public QrCodeAppServiceBase(ICryptographyAppService cryptographyAppService)
        {
            _cryptographyAppService = cryptographyAppService;
        }

        public async Task<QrCodeResponse> GenerateFatouratiQrCodeAsync(QrCodeFatouratiRequest input)
        {
            // 1. Serialize the input DTO to a JSON string
            var jsonOptions = new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
            string jsonData = JsonSerializer.Serialize(input, jsonOptions);

            // 2. Encrypt the JSON data using the injected service
            byte[] encryptedData = await _cryptographyAppService.EncryptAsync(jsonData);

            // 3. The content of the QR code is the Base64 representation of the encrypted data
            string qrCodeContent = Convert.ToBase64String(encryptedData);

            // 4. Generate the QR code image
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(qrCodeContent, QRCodeGenerator.ECCLevel.Q);
            using var pngQrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeImageBytes = pngQrCode.GetGraphic(20); // 20 pixels per module

            // 5. Convert the final image to the required base64 string format
            string qrCodeAsBase64 = $"data:image/png;base64,{Convert.ToBase64String(qrCodeImageBytes)}";

            return new QrCodeResponse
            {
                QrCode = qrCodeAsBase64
            };
        }
    }
}
