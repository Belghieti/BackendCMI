using System.Text;
using Volo.Abp.Application.Services;
using Volo.Abp;
using CMIBills.Payment.Services.FatouratiApiClients;
using Microsoft.Extensions.Localization;
using CMIBills.Payment.Localization;
using CMIBills.Payment;

namespace CMIBills.Payment.HttpCommunications.Fatourati
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiConnection : ApplicationService, IFatouratiConnection
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<FatouratiConnection> _logger;
        private readonly string _baseUrl;
        private readonly TimeSpan _defaultTimeout;
        private readonly IStringLocalizer<PaymentResource> _localizer;

        public FatouratiConnection(
            IHttpClientFactory httpClientFactory,
            IConfiguration config,
            ILogger<FatouratiConnection> logger,
            IStringLocalizer<PaymentResource> localizer)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _baseUrl = config["RemoteServices:FatouratiService:BaseUrl"];

            // Configure timeout - default to 2 minutes if not specified
            var timeoutSeconds = config.GetValue<int>("RemoteServices:FatouratiService:TimeOut:SyncTimeoutSeconds", 30);
            _defaultTimeout = TimeSpan.FromSeconds(timeoutSeconds);
            _localizer = localizer;
        }

        public async Task<string> PostSoapAsync(string soapEnvelope, int? timeoutSeconds = null)
        {

            var effectiveTimeout = timeoutSeconds.HasValue
                ? TimeSpan.FromSeconds(timeoutSeconds.Value)
                : _defaultTimeout;

            using var cts = new CancellationTokenSource(effectiveTimeout);

            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = effectiveTimeout;

                var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
                content.Headers.Add("SOAPAction", "");

                //_logger.LogInformation(_localizer["Log:FatouratiConnection:SendingSoapRequest"], effectiveTimeout.TotalSeconds, soapEnvelope);

                var response = await client.PostAsync(_baseUrl, content, cts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(_localizer["Log:FatouratiConnection:HttpError"], response.StatusCode, response.ReasonPhrase);
                    throw new BusinessException(
                        code: PaymentErrorCodes.FATOURATI_CONNECTION_HTTP_ERROR,
                        message: _localizer["Exception:FatouratiConnection:HttpError", (int)response.StatusCode]);
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                //_logger.LogInformation(_localizer["Log:FatouratiConnection:ReceivedSoapResponse"], responseContent);

                return responseContent;
            }
            catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
            {
                _logger.LogWarning(_localizer["Log:FatouratiConnection:Timeout"], effectiveTimeout.TotalSeconds);
                throw new TimeoutException(_localizer["Exception:FatouratiConnection:Timeout", effectiveTimeout.TotalSeconds], new Exception($"Request timed out after {effectiveTimeout.TotalSeconds} seconds"));
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, _localizer["Log:FatouratiConnection:HttpRequestException"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_CONNECTION_HTTP_REQUEST_EXCEPTION,
                    message: _localizer["Exception:FatouratiConnection:HttpRequestException"]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, _localizer["Log:FatouratiConnection:UnexpectedError"]);
                throw new BusinessException(
                    code: PaymentErrorCodes.FATOURATI_CONNECTION_UNEXPECTED_ERROR,
                    message: _localizer["Exception:FatouratiConnection:UnexpectedError"]);
            }
        }
    }
}
