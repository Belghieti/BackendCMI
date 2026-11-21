using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.MerchantConfiguration.Localization;
using Microsoft.Extensions.Localization;
using System.Text;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiConnection : ApplicationService, IFatouratiConnection
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<FatouratiConnection> _logger;
        private readonly IStringLocalizer<MerchantConfigurationResource> _localizer;
        private readonly string _baseUrl;

        public FatouratiConnection(
            IHttpClientFactory httpClientFactory,
            IConfiguration config,
            ILogger<FatouratiConnection> logger,
            IStringLocalizer<MerchantConfigurationResource> localizer)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _localizer = localizer;
            _baseUrl = config["RemoteServices:FatouratiService:BaseUrl"];
        }

        public async Task<string> PostSoapAsync(string soapEnvelope, string operationName = "Unknown")
        {
            var client = _httpClientFactory.CreateClient();
            var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
            content.Headers.Add("SOAPAction", "");

            _logger.LogDebug(_localizer["Log:Http:SoapRequest"], operationName, soapEnvelope);

            try
            {
                var response = await client.PostAsync(_baseUrl, content);
                
                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    _logger.LogError("HTTP error calling Fatourati. Status: {StatusCode}", statusCode);
                    throw new BusinessException("FATOURATI_CONNECTION_ERROR")
                        .WithData("StatusCode", statusCode)
                        .WithData("Message", _localizer["Exception:FatouratiConnection:HttpError", statusCode]);
                }

                var responseXml = await response.Content.ReadAsStringAsync();
                _logger.LogInformation(_localizer["Log:Http:SoapResponse"], operationName, responseXml);
                
                return responseXml;
            }
            catch (BusinessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, _localizer["Exception:FatouratiConnection:Unexpected"]);
                throw new BusinessException(
                    code: "FATOURATI_UNEXPECTED_ERROR",
                    message: _localizer["FATOURATI_UNEXPECTED_ERROR"])
                    .WithData("Message", ex.Message);
            }
        }
    }
}
