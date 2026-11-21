using CMIBills.POSAuthentication;
using Grpc.Core;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.AuthServer.Grpc.InBound.Services
{
    [RemoteService(IsEnabled = false)]
    [IntegrationService]
    public class POSAuthenticationService : ApplicationService
    {
        private readonly POSAuthenticationPublic.POSAuthenticationPublicClient _client;
        private readonly ILogger<POSAuthenticationService> _logger;

        public POSAuthenticationService(
            POSAuthenticationPublic.POSAuthenticationPublicClient client,
            ILogger<POSAuthenticationService> logger)
        {
            _client = client;
            _logger = logger;
        }

        public async Task<GetTerminalByCodeResponse> GetTerminalByCodeAsync(string terminalCode)
        {
            if (string.IsNullOrWhiteSpace(terminalCode))
                throw new ArgumentException("Terminal code cannot be empty", nameof(terminalCode));

            try
            {
                _logger.LogDebug("Fetching terminal by code: {TerminalCode}", terminalCode);

                var request = new GetTerminalByCodeRequest { Code = terminalCode };
                var response = await _client.GetTerminalByCodeAsync(request);

                if (response == null || string.IsNullOrEmpty(response.Id))
                {
                    _logger.LogWarning("Terminal not found by code: {TerminalCode}", terminalCode);
                    throw new BusinessException("SOFTPOS_TERMINAL_NOT_FOUND")
                        .WithData("TerminalCode", terminalCode);
                }

                _logger.LogDebug("Terminal found: Id={TerminalId}, SerialNumber='{SerialNumber}', Imprint='{Imprint}'",
                    response.Id, response.SerialNumber, response.Imprint);
                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error fetching terminal by code: {TerminalCode}", terminalCode);
                throw new BusinessException("SOFTPOS_TERMINAL_FETCH_FAILED")
                    .WithData("TerminalCode", terminalCode);
            }
        }

        public async Task BindDeviceAsync(string terminalId, string deviceToken, string fingerprintHash)
        {
            if (string.IsNullOrWhiteSpace(terminalId))
                throw new ArgumentException("Terminal ID cannot be empty", nameof(terminalId));
            if (string.IsNullOrWhiteSpace(deviceToken))
                throw new ArgumentException("Device token cannot be empty", nameof(deviceToken));
            if (string.IsNullOrWhiteSpace(fingerprintHash))
                throw new ArgumentException("Fingerprint hash cannot be empty", nameof(fingerprintHash));

            try
            {
                _logger.LogDebug("Binding device to terminal: TerminalId={TerminalId}, DeviceToken={DeviceToken}, FingerprintHash={FingerprintHash}",
                    terminalId, deviceToken, fingerprintHash);

                var request = new UpdateTerminalRequest
                {
                    Id = terminalId,
                    SerialNumber = deviceToken,
                    Imprint = fingerprintHash
                };

                var response = await _client.UpdateTerminalAsync(request);

                _logger.LogDebug("Device binding completed: TerminalId={TerminalId}, UpdatedSerialNumber='{SerialNumber}', UpdatedImprint='{Imprint}'",
                    terminalId, response.SerialNumber, response.Imprint);
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error binding device to terminal: {TerminalId}", terminalId);
                throw new BusinessException("SOFTPOS_DEVICE_BINDING_FAILED")
                    .WithData("TerminalId", terminalId);
            }
        }
    }
}
