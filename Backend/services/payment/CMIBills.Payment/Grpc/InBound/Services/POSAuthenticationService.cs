using Volo.Abp.Application.Services;
using Volo.Abp;
using Volo.Abp.ObjectMapping;
using CMIBills.POSAuthentication;
using CMIBills.Payment;
using Grpc.Core;
using static CMIBills.POSAuthentication.POSAuthenticationPublic;

namespace CMIBills.Payment.Grpc.InBound.Services
{
    [RemoteService(IsEnabled = false)]
    [IntegrationService]
    public class POSAuthenticationService : ApplicationService
    {
        private readonly POSAuthenticationPublicClient _posAuthenticationGrpcClient;
        private readonly ILogger<POSAuthenticationService> _logger;
        private readonly IObjectMapper _objectMapper;

        public POSAuthenticationService(
            POSAuthenticationPublicClient posAuthenticationGrpcClient,
            ILogger<POSAuthenticationService> logger,
            IObjectMapper objectMapper)
        {
            _posAuthenticationGrpcClient = posAuthenticationGrpcClient;
            _logger = logger;
            _objectMapper = objectMapper;
        }

        /// <summary>
        /// Resolve a terminal by its CMI code, and by <paramref name="serialNumber"/> too when the
        /// caller knows which device it means.
        ///
        /// <para>
        /// A code can cover several devices of one merchant. With a serial the pair names exactly one
        /// row; without, POSAuthentication answers the merchant-level question from a stable row and
        /// refuses only when the siblings disagree about the merchant. Pass the serial on any path
        /// that goes on to compare device identity.
        /// </para>
        /// </summary>
        public async Task<GetTerminalByCodeResponse> GetTerminalByCodeAsync(string code, string serialNumber = null)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Terminal code cannot be empty", nameof(code));
            }

            try
            {
                _logger.LogInformation("Fetching terminal by code: {Code}", code);
                var request = new GetTerminalByCodeRequest { Code = code };
                if (!string.IsNullOrWhiteSpace(serialNumber))
                {
                    request.SerialNumber = serialNumber;
                }
                var response = await _posAuthenticationGrpcClient.GetTerminalByCodeAsync(request);
                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogWarning(ex, "Terminal not found or gRPC error for code: {Code}", code);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_TERMINAL_NOT_FOUND,
                    message: "Terminal not found")
                    .WithData("TerminalCode", code);
            }
        }

        public async Task<GetTerminalByCodeResponse> GetTerminalByIdAsync(Guid terminalId)
        {
            if (terminalId == Guid.Empty)
            {
                throw new ArgumentException("Terminal ID cannot be empty", nameof(terminalId));
            }

            try
            {
                _logger.LogInformation("Fetching terminal by ID: {Id}", terminalId);

                // Convert GUID to string for gRPC
                var request = new GetTerminalByIdRequest { Id = terminalId.ToString() };
                var response = await _posAuthenticationGrpcClient.GetTerminalByIdAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No terminal found for ID: {Id}", terminalId);
                    throw new BusinessException(
                        code: PaymentErrorCodes.PAYMENT_TERMINAL_NOT_FOUND,
                        message: "Terminal not found")
                        .WithData("TerminalId", terminalId);
                }

                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogWarning(ex, "Terminal not found or gRPC error for ID: {Id}", terminalId);
                throw new BusinessException(
                    code: PaymentErrorCodes.PAYMENT_TERMINAL_NOT_FOUND,
                    message: "Terminal not found")
                    .WithData("TerminalId", terminalId);
            }
        }
    }
}


