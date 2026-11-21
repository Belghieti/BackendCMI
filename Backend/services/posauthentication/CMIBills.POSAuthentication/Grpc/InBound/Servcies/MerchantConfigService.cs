using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.Actors;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.MerchantConfig;
using Grpc.Core;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectMapping;
using static CMIBills.MerchantConfiguration.MerchantConfigPublic;

namespace CMIBills.POSAuthentication.Grpc.InBound.Servcies
{
    [RemoteService(IsEnabled = false)]
    [IntegrationService]
    public class MerchantConfigService : ApplicationService
    {
        private readonly MerchantConfigPublicClient _merchantConfigPublicGrpcClient;
        private readonly ILogger<MerchantConfigService> _logger;
        private readonly IObjectMapper _objectMapper;

        public MerchantConfigService(
            MerchantConfigPublicClient merchantConfigPublicGrpcClient,
            ILogger<MerchantConfigService> logger,
            IObjectMapper objectMapper)
        {
            _merchantConfigPublicGrpcClient = merchantConfigPublicGrpcClient;
            _logger = logger;
            _objectMapper = objectMapper;
        }

        // virtual: test seam so VerifyTerminalAsync's PDV lookup can be substituted in unit tests
        public virtual async Task<PdvCompleteInfo> GetPdvByCodeAsync(string code)
        {
            try
            {
                _logger.LogInformation("Fetching PDV by code: {Code}", code);

                if (string.IsNullOrEmpty(code))
                {
                    _logger.LogWarning("PDV code cannot be null or empty");
                    throw new ArgumentException("PDV code cannot be null or empty", nameof(code));
                }

                var request = new GetPdvByCodeRequest { Code = code };
                var response = await _merchantConfigPublicGrpcClient.GetPdvByCodeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No PDV found for code: {Code}", code);
                    return null;
                }

                var result = _objectMapper.Map<GetPdvByCodeResponse, PdvCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved PDV with code: {Code}", code);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching PDV by code: {Code}", code);
                throw;
            }
        }

        /// <summary>
        /// D4. The same PDV record as <see cref="GetPdvByCodeAsync"/>, keyed by the PDV's ACTOR id.
        ///
        /// <para>
        /// Added for the create-route actor scope gate, which is handed a <c>PdvId</c> (an actor id
        /// from the back-office form) and has to answer "does this merchant belong to the operator the
        /// caller is anchored to?". POSAuthentication owns the Terminals table and can resolve a
        /// TERMINAL's chain locally (<c>TerminalActorChain</c>), but the PDV-to-operator edge lives in
        /// MerchantConfiguration and only MerchantConfiguration can answer it. The rpc already exists
        /// and returns the same message as the by-code lookup, <c>parent_actor_id</c> included; only
        /// the wrapper was missing.
        /// </para>
        /// </summary>
        public async Task<PdvCompleteInfo> GetPdvByIdAsync(Guid id)
        {
            try
            {
                _logger.LogInformation("Fetching PDV by id: {Id}", id);

                var response = await _merchantConfigPublicGrpcClient.GetPdvByIdAsync(
                    new GetPdvByIdRequest { Id = id.ToString() });

                if (response == null)
                {
                    _logger.LogWarning("No PDV found for id: {Id}", id);
                    return null;
                }

                return _objectMapper.Map<GetPdvByCodeResponse, PdvCompleteInfo>(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching PDV by id: {Id}", id);
                throw;
            }
        }


        #region Actors

        public async Task<ActorDto> GetActorByIdAsync(Guid id)
        {
            try
            {
                var response = await _merchantConfigPublicGrpcClient.GetActorByIdAsync(
                    new GetActorByIdRequest { Id = id.ToString() }
                );

                // Map the nested ActorResponse to ActorDto
                return response?.Actor != null
                    ? _objectMapper.Map<ActorResponse, ActorDto>(response.Actor)
                    : null;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when fetching Actor by Id {Id}", id);
                throw new BusinessException($"Failed to fetch Actor with id {id}");
            }
        }


        public async Task<PagedResultDto<ActorDto>> GetActorsListAsync(GetActorsInput input)
        {
            try
            {
                // Map basic properties first
                var request = _objectMapper.Map<GetActorsInput, GetActorsListRequest>(input);

                // Map the list of IDs explicitly
                if (input.ActorIds != null && input.ActorIds.Any())
                {
                    request.ActorIds.Clear();
                    request.ActorIds.AddRange(input.ActorIds.Select(id => id.ToString()));
                }

                var response = await _merchantConfigPublicGrpcClient.GetActorsListAsync(request);

                var items = _objectMapper.Map<List<ActorResponse>, List<ActorDto>>(response.Items.ToList());

                return new PagedResultDto<ActorDto>(
                    response.TotalCount,
                    items
                );
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when fetching Actors list");
                throw new BusinessException("Failed to fetch actors list");
            }
        }


        public async Task<ActorDto> CreateActorAsync(ActorCreateDto input)
        {
            try
            {
                var request = _objectMapper.Map<ActorCreateDto, CreateActorRequest>(input);
                var response = await _merchantConfigPublicGrpcClient.CreateActorAsync(request);

                return _objectMapper.Map<ActorResponse, ActorDto>(response);
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when creating Actor");
                throw new BusinessException("Failed to create actor");
            }
        }

        public async Task<ActorDto> UpdateActorAsync(ActorUpdateDto input)
        {
            try
            {
                var request = _objectMapper.Map<ActorUpdateDto, UpdateActorRequest>(input);
                var response = await _merchantConfigPublicGrpcClient.UpdateActorAsync(request);

                return _objectMapper.Map<ActorResponse, ActorDto>(response);
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when updating Actor");
                throw new BusinessException("Failed to update actor");
            }
        }

        public async Task DeleteActorAsync(Guid id)
        {
            try
            {
                await _merchantConfigPublicGrpcClient.DeleteActorAsync(
                    new DeleteActorRequest { Id = id.ToString() }
                );
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when deleting Actor {Id}", id);
                throw new BusinessException($"Failed to delete actor {id}");
            }
        }

        #endregion


        #region ActorTypes

        public async Task<ActorTypeDto> GetActorTypeByCodeAsync(string code)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(code))
                {
                    _logger.LogWarning("ActorType code cannot be null or empty");
                    throw new ArgumentException("ActorType code cannot be null or empty", nameof(code));
                }

                var request = new GetActorTypeByCodeRequest { Code = code };
                var response = await _merchantConfigPublicGrpcClient.GetActorTypeByCodeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No ActorType found for code: {Code}", code);
                    return null;
                }

                var result = _objectMapper.Map<GetActorTypeByCodeResponse, ActorTypeDto>(response);

                _logger.LogInformation("Successfully retrieved ActorType with code: {Code}", code);
                return result;
            }
            catch (RpcException ex)
            {
                _logger.LogError(ex, "gRPC error when fetching ActorType by code {Code}", code);
                throw new BusinessException($"Failed to fetch ActorType with code {code}");
            }
        }

        #endregion

        #region Terminal Verification

        public async Task<bool> VerifyTerminalBelongsToPdvAsync(string terminalCode, string pdvCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(terminalCode))
                {
                    _logger.LogWarning("Terminal code cannot be null or empty");
                    throw new ArgumentException("Terminal code cannot be null or empty", nameof(terminalCode));
                }

                if (string.IsNullOrWhiteSpace(pdvCode))
                {
                    _logger.LogWarning("PDV code cannot be null or empty");
                    throw new ArgumentException("PDV code cannot be null or empty", nameof(pdvCode));
                }

                var request = new VerifyTerminalBelongsToPdvRequest
                {
                    TerminalCode = terminalCode,
                    PdvCode = pdvCode
                };

                var response = await _merchantConfigPublicGrpcClient.VerifyTerminalBelongsToPdvAsync(request);

                _logger.LogInformation(
                    "Terminal {TerminalCode} {BelongsStatus} PDV {PdvCode}",
                    terminalCode,
                    response.Belongs ? "belongs to" : "does not belong to",
                    pdvCode
                );

                return response.Belongs;
            }
            catch (RpcException ex)
            {
                _logger.LogError(
                    ex,
                    "gRPC error when verifying terminal {TerminalCode} belongs to PDV {PdvCode}",
                    terminalCode,
                    pdvCode
                );
                throw new BusinessException($"Failed to verify terminal {terminalCode} belongs to PDV {pdvCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred while verifying terminal {TerminalCode} belongs to PDV {PdvCode}",
                    terminalCode,
                    pdvCode
                );
                throw;
            }
        }

        public async Task<bool> VerifyTerminalBelongsToAllPdvsAsync(string terminalCode, List<string> pdvCodes)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(terminalCode))
                {
                    _logger.LogWarning("Terminal code cannot be null or empty");
                    throw new ArgumentException("Terminal code cannot be null or empty", nameof(terminalCode));
                }

                if (pdvCodes == null || !pdvCodes.Any())
                {
                    _logger.LogWarning("PDV codes list cannot be null or empty");
                    throw new ArgumentException("PDV codes list cannot be null or empty", nameof(pdvCodes));
                }

                var request = new VerifyTerminalBelongsToAllPdvsRequest
                {
                    TerminalCode = terminalCode
                };

                request.PdvCodes.AddRange(pdvCodes);

                var response = await _merchantConfigPublicGrpcClient.VerifyTerminalBelongsToAllPdvsAsync(request);

                _logger.LogInformation(
                    "Terminal {TerminalCode} {BelongsStatus} all PDVs: [{PdvCodes}]",
                    terminalCode,
                    response.BelongsToAll ? "belongs to" : "does not belong to",
                    string.Join(", ", pdvCodes)
                );

                return response.BelongsToAll;
            }
            catch (RpcException ex)
            {
                _logger.LogError(
                    ex,
                    "gRPC error when verifying terminal {TerminalCode} belongs to all PDVs",
                    terminalCode
                );
                throw new BusinessException($"Failed to verify terminal {terminalCode} belongs to all PDVs");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred while verifying terminal {TerminalCode} belongs to all PDVs",
                    terminalCode
                );
                throw;
            }
        }

        #endregion

    }
}
