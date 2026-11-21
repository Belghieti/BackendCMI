using CMIBills.MerchantConfiguration;
using CMIBills.Payment.Grpc.Interceptors;
using CMIBills.Payment.Services.Dtos.Grpc.Bill;
using CMIBills.Payment.Services.Dtos.Grpc.Biller;
using CMIBills.Payment.Services.Dtos.Grpc.Form;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using Grpc.Core;
using System;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.ObjectMapping;
using static CMIBills.MerchantConfiguration.MerchantConfigPublic;

namespace CMIBills.Payment.Grpc.InBound.Services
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

        public async Task<PdvCompleteInfo> GetPdvByCodeAsync(string code)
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
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetPdvByCodeAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_PDV_NOT_FOUND);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching PDV by code: {Code}", code);
                throw;
            }
        }


        public async Task<OperatorCompleteInfo> GetOperatorByCodeAsync(string code)
        {
            try
            {
                _logger.LogInformation("Fetching Operator by code: {Code}", code);

                if (string.IsNullOrEmpty(code))
                {
                    _logger.LogWarning("Operator code cannot be null or empty");
                    throw new ArgumentException("Operator code cannot be null or empty", nameof(code));
                }

                var request = new GetOperatorByCodeRequest { Code = code };
                var response = await _merchantConfigPublicGrpcClient.GetOperatorByCodeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No Operator found for code: {Code}", code);
                    return null;
                }

                var result = _objectMapper.Map<GetOperatorByCodeResponse, OperatorCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved Operator with code: {Code}", code);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetOperatorByCodeAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_INVALID_OPERATOR);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching Operator by code: {Code}", code);
                throw;
            }
        }


        public async Task<OperatorCompleteInfo> GetOperatorByMerchantCodeAsync(string code)
        {
            try
            {
                _logger.LogInformation("Fetching Operator by merchant code: {Code}", code);

                if (string.IsNullOrEmpty(code))
                {
                    _logger.LogWarning("Operator merchant code cannot be null or empty");
                    throw new ArgumentException("Operator merchant code cannot be null or empty", nameof(code));
                }

                var request = new GetOperatorByMerchantCodeRequest { MerchantCode = code };
                var response = await _merchantConfigPublicGrpcClient.GetOperatorByMerchantCodeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No Operator found for merchant code: {Code}", code);
                    return null;
                }

                var result = _objectMapper.Map<GetOperatorByCodeResponse, OperatorCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved Operator with code: {Code}", code);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetOperatorByMerchantCodeAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_INVALID_OPERATOR);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching Operator by code: {Code}", code);
                throw;
            }
        }

        public async Task<OperatorCompleteInfo> GetOperatorByActorIdAsync(string actorId)
        {
            try
            {
                _logger.LogInformation("Fetching Operator by Actor Id: {Code}", actorId);

                if (string.IsNullOrEmpty(actorId))
                {
                    _logger.LogWarning("Operator actor Id cannot be null or empty");
                    throw new ArgumentException("Operator  actor Id cannot be null or empty", nameof(actorId));
                }

                var request = new GetOperatorByActorIdRequest { ActorId = actorId };
                var response = await _merchantConfigPublicGrpcClient.GetOperatorByActorIdAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No Operator found for merchant actorId: {Code}", actorId);
                    return null;
                }

                var result = _objectMapper.Map<GetOperatorByCodeResponse, OperatorCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved Operator with actorId: {Code}", actorId);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetOperatorByActorIdAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching Operator by actorId: {Code}", actorId);
                throw;
            }
        }

        /// <summary>
        /// Is the named bill inside the bill group resolved for this terminal?
        ///
        /// <para>
        /// The entitlement question. The catalogue read already scopes what a terminal may SEE to its
        /// bill group; this asks the same of what it SUBMITS, which is the half nothing checked.
        /// </para>
        ///
        /// <para>
        /// FAILS OPEN on a transport error, and returns <c>true</c>. That is the opposite of the
        /// house default and it is deliberate: this check refuses MONEY, it is new, and a
        /// MerchantConfiguration hiccup must never become a payment outage. The unreachable case is
        /// logged as a warning so it is visible rather than silent. It is also moot while the refusal
        /// is behind its flag - see EvaluateBillEntitlementAsync.
        /// </para>
        /// </summary>
        public async Task<bool> IsBillEntitledAsync(string groupCode, string billCode)
        {
            if (string.IsNullOrWhiteSpace(groupCode) || string.IsNullOrWhiteSpace(billCode))
            {
                return false;
            }

            try
            {
                var response = await _merchantConfigPublicGrpcClient.CheckBillEntitlementAsync(
                    new CheckBillEntitlementRequest { GroupCode = groupCode, BillCode = billCode });

                return response?.Entitled ?? false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "BILL_ENTITLEMENT_UNRESOLVED: could not check bill {BillCode} against group {GroupCode}; treating as entitled so a configuration lookup cannot become a payment outage",
                    billCode, groupCode);

                return true;
            }
        }

        public async Task<BillCompleteInfo> GetBillByCodeAsync(string code)
        {
            try
            {
                _logger.LogInformation("Fetching Bill by code: {Code}", code);

                if (string.IsNullOrEmpty(code))
                {
                    _logger.LogWarning("Bill code cannot be null or empty");
                    throw new ArgumentException("Bill code cannot be null or empty", nameof(code));
                }

                var request = new GetBillByCodeRequest { Code = code };
                var response = await _merchantConfigPublicGrpcClient.GetBillByCodeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No Bill found for code: {Code}", code);
                    return null;
                }

                var result = _objectMapper.Map<GetBillByCodeResponse, BillCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved Bill with code: {Code}", code);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetBillByCodeAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_INVALID_BILL);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching Bill by code: {Code}", code);
                throw;
            }
        }


        public async Task<BillerCompleteInfo> GetBillerByCodeAsync(string code)
        {
            try
            {
                _logger.LogInformation("Fetching Biller by code: {Code}", code);

                if (string.IsNullOrEmpty(code))
                {
                    _logger.LogWarning("Biller code cannot be null or empty");
                    throw new ArgumentException("Biller code cannot be null or empty", nameof(code));
                }

                var request = new GetBillerByCodeRequest { Code = code };
                var response = await _merchantConfigPublicGrpcClient.GetBillerByCodeAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No Biller found for code: {Code}", code);
                    return null;
                }

                var result = _objectMapper.Map<GetBillerByCodeResponse, BillerCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved Biller with code: {Code}", code);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetBillerByCodeAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_INVALID_BILLER);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching Biller by code: {Code}", code);
                throw;
            }
        }


        public async Task<PdvCompleteInfo> GetPdvByIdAsync(Guid pdvId)
        {
            try
            {
                _logger.LogInformation("Fetching PDV by id: {Id}", pdvId);

                if (pdvId == Guid.Empty)
                {
                    _logger.LogWarning("PDV id cannot be empty");
                    throw new ArgumentException("PDV id cannot be empty", nameof(pdvId));
                }

                // Convert Guid to string for gRPC request
                var request = new GetPdvByIdRequest { Id = pdvId.ToString() };
                var response = await _merchantConfigPublicGrpcClient.GetPdvByIdAsync(request);

                if (response == null)
                {
                    _logger.LogWarning("No PDV found for id: {Id}", pdvId);
                    return null;
                }

                var result = _objectMapper.Map<GetPdvByCodeResponse, PdvCompleteInfo>(response);

                _logger.LogInformation("Successfully retrieved PDV with id: {Id}", pdvId);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetPdvByIdAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_PDV_NOT_FOUND);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching PDV by id: {Id}", pdvId);
                throw;
            }
        }

        public async Task<FormCompleteInfo> GetFormByBillIdAsync(Guid billId)
        {
            try
            {
                _logger.LogInformation("Fetching Form by Bill ID: {BillId}", billId);

                if (billId == Guid.Empty)
                {
                    _logger.LogWarning("Bill ID cannot be empty");
                    throw new ArgumentException("Bill ID cannot be empty", nameof(billId));
                }

                var request = new GetFormByBillIdRequest { BillId = billId.ToString() };
                var response = await _merchantConfigPublicGrpcClient.GetFormByBillIdAsync(request);

                if (response?.Form == null)
                {
                    _logger.LogWarning("No Form found for Bill ID: {BillId}", billId);
                    return null;
                }

                var result = _objectMapper.Map<FormResponse, FormCompleteInfo>(response.Form);

                _logger.LogInformation("Successfully retrieved Form for Bill ID: {BillId}", billId);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetFormByBillIdAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_NO_FORM_FOUND);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching Form by Bill ID: {BillId}", billId);
                throw;
            }
        }

        public async Task<List<SystemKeyInfo>> GetAllSystemKeysAsync()
        {
            try
            {
                _logger.LogInformation("Fetching all system keys");

                var response = await _merchantConfigPublicGrpcClient.GetAllSystemKeysAsync(
                    new Google.Protobuf.WellKnownTypes.Empty()
                );

                if (response?.SystemKeys == null || response.SystemKeys.Count == 0)
                {
                    _logger.LogWarning("No system keys found");
                    return new List<SystemKeyInfo>();
                }

                var result = response.SystemKeys
                    .Select(sk => _objectMapper.Map<SystemKeyResponse, SystemKeyInfo>(sk))
                    .ToList();

                _logger.LogInformation("Successfully retrieved {Count} system keys", result.Count);
                return result;
            }
            catch (RpcException ex)
            {
                // The peer refused, deliberately. Re-throwing the RpcException here is what
                // produced "code": null and a stringified exception for CMI; translating it
                // gives our own caller a code from OUR vocabulary, with the peer's in Data.
                _logger.LogWarning(
                    ex,
                    "MerchantConfiguration refused {Operation} with {Status}",
                    "GetAllSystemKeysAsync", ex.StatusCode);
            
                throw GrpcErrorTranslator.Translate(ex, PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching system keys");
                throw;
            }
        }

    }
}
