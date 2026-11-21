using CMIBills.POSAuthentication;
using Grpc.Core;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectMapping;
using static CMIBills.POSAuthentication.POSAuthenticationPublic;

namespace CMIBills.MerchantConfiguration.Grpc.InBound.Services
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

        public async Task<GetTerminalByCodeResponse> GetTerminalByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Terminal code cannot be empty", nameof(code));
            }

            try
            {
                _logger.LogInformation("Fetching terminal by code: {Code}", code);
                var request = new GetTerminalByCodeRequest { Code = code };
                var response = await _posAuthenticationGrpcClient.GetTerminalByCodeAsync(request);
                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogWarning(ex, "Terminal not found or gRPC error for code: {Code}", code);
                throw new BusinessException("TERMINAL_NOT_FOUND").WithData("TerminalCode", code);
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
                    throw new BusinessException("TERMINAL_NOT_FOUND").WithData("TerminalId", terminalId);
                }

                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogWarning(ex, "Terminal not found or gRPC error for ID: {Id}", terminalId);
                throw new BusinessException("TERMINAL_NOT_FOUND").WithData("TerminalId", terminalId);
            }
        }


        public async Task<GetTerminalByCodeResponse> UpdateTerminalAsync(UpdateTerminalRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Id))
            {
                throw new ArgumentException("Update request or Terminal ID cannot be empty", nameof(request));
            }

            try
            {
                _logger.LogInformation("Updating terminal with ID: {Id}", request.Id);
                var response = await _posAuthenticationGrpcClient.UpdateTerminalAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No terminal returned after update for ID: {Id}", request.Id);
                    throw new BusinessException("TERMINAL_UPDATE_FAILED").WithData("TerminalId", request.Id);
                }

                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error while updating terminal with ID: {Id}", request.Id);
                throw new BusinessException("TERMINAL_UPDATE_FAILED").WithData("TerminalId", request.Id);
            }
        }


        public async Task<RevokeAllSessionsResponse> RevokeAllSessionsAsync(Guid terminalId)
        {
            if (terminalId == Guid.Empty)
            {
                throw new ArgumentException("Terminal ID cannot be empty", nameof(terminalId));
            }

            try
            {
                _logger.LogInformation("Revoking all sessions for terminal ID: {Id}", terminalId);

                var request = new RevokeAllSessionsRequest
                {
                    TerminalId = terminalId.ToString()
                };

                var response = await _posAuthenticationGrpcClient.RevokeAllSessionsAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No response received when revoking sessions for terminal ID: {Id}", terminalId);
                    throw new BusinessException("SESSION_REVOKE_FAILED").WithData("TerminalId", terminalId);
                }

                if (!response.Success)
                {
                    _logger.LogWarning(
                        "Failed to revoke sessions for terminal ID: {Id}. Error: {ErrorCode} - {ErrorMessage}",
                        terminalId,
                        response.ErrorCode,
                        response.ErrorMessage);

                    throw new BusinessException(response.ErrorCode ?? "SESSION_REVOKE_FAILED")
                        .WithData("TerminalId", terminalId)
                        .WithData("ErrorMessage", response.ErrorMessage);
                }

                _logger.LogInformation(
                    "Successfully revoked {Count} session(s) for terminal ID: {Id}",
                    response.RevokedCount,
                    terminalId);

                return response;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error while revoking sessions for terminal ID: {Id}", terminalId);
                throw new BusinessException("SESSION_REVOKE_FAILED").WithData("TerminalId", terminalId);
            }
        }

        public async Task<List<GetTerminalByCodeResponse>> GetTerminalsByPdvIdAsync(Guid pdvId)
        {
            if (pdvId == Guid.Empty)
            {
                throw new ArgumentException("PDV ID cannot be empty", nameof(pdvId));
            }

            try
            {
                _logger.LogInformation("Fetching terminals list for PDV ID: {Id}", pdvId);

                var request = new GetTerminalsByPdvIdRequest
                {
                    PdvId = pdvId.ToString()
                };

                var response = await _posAuthenticationGrpcClient.GetTerminalsByPdvIdAsync(request);

                if (response == null || response.Terminals == null)
                {
                    return new List<GetTerminalByCodeResponse>();
                }

                return response.Terminals.ToList();
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error while fetching terminals for PDV ID: {Id}", pdvId);
                throw new BusinessException("TERMINAL_LIST_FETCH_FAILED").WithData("PdvId", pdvId);
            }
        }
    }
}
