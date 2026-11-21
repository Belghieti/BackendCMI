using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.FatouratiSystemKeys;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Dtos.Forms;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.UserActorAssignments;
using CMIBills.MerchantConfiguration.Services.Forms;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.UserActorAssignments;
using CMIBills.MerchantConfiguration.Grpc.Interceptors;
using Grpc.Core;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Caching;
using Volo.Abp.ObjectMapping;

namespace CMIBills.MerchantConfiguration.Grpc.OutBound.Services
{
    public class MerchantConfigGrpcService : MerchantConfigPublic.MerchantConfigPublicBase
    {
        /// <summary>
        /// A refusal that names itself. The gRPC status stays what it always was; what is new is the
        /// business code on the trailer, which the caller reads back with
        /// <c>GrpcErrorTrailers.ReadCode</c> and re-raises as its own error instead of inventing a
        /// message. Before this, the only channel for a code was the status detail string, and every
        /// caller either dropped it or re-wrapped it — see the change audit.
        /// </summary>
        private static RpcException NotFound(string code, string detail) =>
            new(new Status(StatusCode.NotFound, detail), GrpcErrorTrailers.For(code));

        /// <summary>An id that is not a well-formed GUID. Malformed, not absent.</summary>
        private static RpcException MalformedIdentifier(string detail) =>
            Invalid(MerchantConfigurationDomainErrorCodes.MalformedIdentifier, detail);

        /// <summary>The caller sent something this call cannot work with.</summary>
        private static RpcException Invalid(string code, string detail) =>
            new(new Status(StatusCode.InvalidArgument, detail), GrpcErrorTrailers.For(code));

        /// <summary>
        /// We broke, and the caller cannot fix it. Stays <c>Internal</c> — that is the honest status
        /// here — but carries a code, so a caller can finally tell "MerchantConfiguration is down"
        /// from "MerchantConfiguration refused me", which is exactly the distinction that vanished
        /// when the interceptor was rewriting every refusal to <c>Internal</c>. The detail is a fixed
        /// operator-facing string, never an exception message (F-19).
        /// </summary>
        private static RpcException Internal(string detail) =>
            new(new Status(StatusCode.Internal, detail),
                GrpcErrorTrailers.For(MerchantConfigurationDomainErrorCodes.InternalFailure));

        private readonly IPointsOfServicesAppService _pdvAppService;
        private readonly IOperatorsAppService _operatorAppService;
        private readonly IBillersAppService _billerAppService;
        private readonly IBillsAppService _billAppService;
        private readonly IActorsAppService _actorsAppService;
        private readonly IActorTypesAppService _actorTypesAppService;
        private readonly ITerminalTypesAppService _terminalTypesAppService;
        private readonly IObjectMapper _objectMapper;
        private readonly ILogger<MerchantConfigGrpcService> _logger;
        private readonly IFormsAppService _formsAppService;
        private readonly ISystemKeyAppService _systemKeyAppService;
        private readonly IUserActorAssignmentsAppService _userActorAssignmentsAppService;
        private readonly IActorRelationsAppService _actorRelationsAppService;
        private readonly IDistributedCache<TerminalTypeDto> _cache;
        private readonly IFatouratiSystemKeyRepository _fatouratiSystemKeyRepository;
        private readonly IBillGroupRepository _billGroupRepository;

        public MerchantConfigGrpcService(
            IPointsOfServicesAppService pdvAppService,
            IOperatorsAppService operatorAppService,
            IBillersAppService billerAppService,
            IBillsAppService billAppService,
            IActorsAppService actorsAppService,
            IActorTypesAppService actorTypesAppService,
            ITerminalTypesAppService terminalTypesAppService,
            ILogger<MerchantConfigGrpcService> logger,
            IObjectMapper objectMapper,
            IFormsAppService formsAppService,
            ISystemKeyAppService systemKeyAppService,
            IUserActorAssignmentsAppService userActorAssignmentsAppService,
            IActorRelationsAppService actorRelationsAppService,
            IDistributedCache<TerminalTypeDto> cache,
            IFatouratiSystemKeyRepository fatouratiSystemKeyRepository,
            IBillGroupRepository billGroupRepository)
        {
            _pdvAppService = pdvAppService;
            _operatorAppService = operatorAppService;
            _billerAppService = billerAppService;
            _billAppService = billAppService;
            _actorsAppService = actorsAppService;
            _actorTypesAppService = actorTypesAppService;
            _terminalTypesAppService = terminalTypesAppService;
            _logger = logger;
            _objectMapper = objectMapper;
            _formsAppService = formsAppService;
            _systemKeyAppService = systemKeyAppService;
            _userActorAssignmentsAppService = userActorAssignmentsAppService;
            _actorRelationsAppService = actorRelationsAppService;
            _cache = cache;
            _fatouratiSystemKeyRepository = fatouratiSystemKeyRepository;
            _billGroupRepository = billGroupRepository;
        }

        public override async Task<ResolveFatouratiSecretKeyResponse> ResolveFatouratiSecretKey(
            ResolveFatouratiSecretKeyRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.AquereurId) ||
                string.IsNullOrWhiteSpace(request.TypeCanal) ||
                string.IsNullOrWhiteSpace(request.ModeId))
            {
                throw Invalid(MerchantConfigurationDomainErrorCodes.MissingRequiredField,
                    "AquereurId, TypeCanal and ModeId are all required");
            }

            var entity = await _fatouratiSystemKeyRepository.FindByTripletAsync(
                request.AquereurId, request.TypeCanal, request.ModeId, context.CancellationToken);

            if (entity == null || !entity.IsActive)
            {
                _logger.LogWarning(
                    "ResolveFatouratiSecretKey: no active key for ({Aquereur}/{TypeCanal}/{ModeID})",
                    request.AquereurId, request.TypeCanal, request.ModeId);
                throw NotFound(MerchantConfigurationDomainErrorCodes.FatouratiSystemKeyNotFound, "FATOURATI_SYSTEM_KEY_NOT_FOUND");
            }

            return new ResolveFatouratiSecretKeyResponse
            {
                EncryptedSecretKey = entity.EncryptedSecretKey
            };
        }

        public override async Task<GetPdvByCodeResponse> GetPdvByCode(
           GetPdvByCodeRequest request,
           ServerCallContext context)
        {
            var pdvInfo = await _pdvAppService.GetPdvByCodeAsync(request.Code);

            if (pdvInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.PdvNotFound, $"PDV with code {request.Code} not found");
            }

            return _objectMapper.Map<PdvInfoDto, GetPdvByCodeResponse>(pdvInfo);
        }

        public override async Task<GetPdvByCodeResponse> GetPdvById(
           GetPdvByIdRequest request,
           ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id) || !Guid.TryParse(request.Id, out var pdvGuid))
            {
                throw MalformedIdentifier("Invalid Pdv ID");
            }

            var pdvInfo = await _pdvAppService.GetPdvByIdAsync(pdvGuid);

            if (pdvInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.PdvNotFound,
                    $"PDV with code {request.Id} not found");
            }

            return _objectMapper.Map<PdvInfoDto, GetPdvByCodeResponse>(pdvInfo);
        }

        public override async Task<GetOperatorByCodeResponse> GetOperatorByCode(
            GetOperatorByCodeRequest request,
            ServerCallContext context)
        {
            var operatorInfo = await _operatorAppService.GetOperatorByCodeAsync(request.Code);

            if (operatorInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.OperatorNotFound,
                    $"Operator with code {request.Code} not found");
            }

            return _objectMapper.Map<OperatorInfoDto, GetOperatorByCodeResponse>(operatorInfo);
        }


        public override async Task<GetOperatorByCodeResponse> GetOperatorByMerchantCode(
            GetOperatorByMerchantCodeRequest request,
            ServerCallContext context)
        {
            var operatorInfo = await _operatorAppService.GetOperatorByMerchantCodeAsync(request.MerchantCode);

            if (operatorInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.OperatorNotFound,
                    $"Operator with merchant code {request.MerchantCode} not found");
            }

            return _objectMapper.Map<OperatorInfoDto, GetOperatorByCodeResponse>(operatorInfo);
        }

        public override async Task<GetOperatorByCodeResponse> GetOperatorByActorId(
            GetOperatorByActorIdRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.ActorId) || !Guid.TryParse(request.ActorId, out var actorGuid))
            {
                throw MalformedIdentifier("Invalid Actor ID");
            }

            var operatorInfo = await _operatorAppService.GetOperatorByActorIdAsync(actorGuid);

            if (operatorInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.OperatorNotFound,
                    $"Operator with ActorId {request.ActorId} not found");
            }

            return _objectMapper.Map<OperatorInfoDto, GetOperatorByCodeResponse>(operatorInfo);
        }


        public override async Task<GetBillerByCodeResponse> GetBillerByCode(
            GetBillerByCodeRequest request,
            ServerCallContext context)
        {
            var billerInfo = await _billerAppService.GetBillerByCodeAsync(request.Code);

            if (billerInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.BillerNotFound, $"Biller with code {request.Code} not found");
            }

            return _objectMapper.Map<BillerInfoDto, GetBillerByCodeResponse>(billerInfo);
        }

        public override async Task<GetBillByCodeResponse> GetBillByCode(
            GetBillByCodeRequest request,
            ServerCallContext context)
        {
            var billInfo = await _billAppService.GetBillByCodeAsync(request.Code);

            if (billInfo == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.BillNotFound, $"Bill with code {request.Code} not found");
            }

            return _objectMapper.Map<BillInfoDto, GetBillByCodeResponse>(billInfo);
        }

        /// <summary>
        /// Is this bill in this bill group?
        ///
        /// <para>
        /// The ENTITLEMENT question, asked by the payment path. The catalogue read already scopes what
        /// a terminal may SEE to its bill group; this is the same rule re-asked about what it SUBMITS,
        /// which is the half that was never checked. Entitlement enforced only by filtering the list
        /// treats the catalogue as an authorization boundary when it is a convenience.
        /// </para>
        ///
        /// <para>
        /// An empty group code is <c>entitled = false</c> rather than an error: the caller decides for
        /// itself what "this terminal has no catalogue configured" should mean, and on today's data
        /// that is a third of the estate, so it is emphatically not this method's call to make.
        /// </para>
        /// </summary>
        public override async Task<CheckBillEntitlementResponse> CheckBillEntitlement(
            CheckBillEntitlementRequest request,
            ServerCallContext context)
        {
            var entitled = await _billGroupRepository.IsBillInGroupAsync(
                request.GroupCode, request.BillCode);

            _logger.LogDebug(
                "CheckBillEntitlement: group={GroupCode} bill={BillCode} entitled={Entitled}",
                request.GroupCode, request.BillCode, entitled);

            return new CheckBillEntitlementResponse { Entitled = entitled };
        }


        public override async Task<GetActorByIdResponse> GetActorById(GetActorByIdRequest request, ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id) || !Guid.TryParse(request.Id, out var actorGuid))
            {
                throw MalformedIdentifier("Invalid Actor ID");
            }

            var actor = await _actorsAppService.GetAsync(actorGuid);

            if (actor == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.ActorNotFound, $"Actor with ID {request.Id} not found");
            }

            return new GetActorByIdResponse
            {
                Actor = _objectMapper.Map<ActorDto, ActorResponse>(actor)
            };
        }

        public override async Task<GetActorsListResponse> GetActorsList(GetActorsListRequest request, ServerCallContext context)
        {
            _logger.LogInformation("GetActorsList called with ActorIds: {ActorIds}", string.Join(", ", request.ActorIds));

            // Convert the incoming request Actor IDs to a Guid list
            var actorIds = request.ActorIds.Select(id => ParseRequiredGuid(id, "ActorIds")).ToList(); // F-33
            _logger.LogInformation("Parsed ActorIds: {ActorIds}", string.Join(", ", actorIds));

            var input = new GetActorsInput
            {
                FilterText = request.FilterText,
                Name = request.Name,
                Code = request.Code,
                Description = request.Description,
                IsActive = request.IsActive,
                ActorTypeId = ParseOptionalGuid(request.ActorTypeId, "ActorTypeId"), // F-33
                Sorting = request.Sorting,
                MaxResultCount = request.MaxResultCount,
                SkipCount = request.SkipCount
            };

            _logger.LogInformation("GetActorsInput prepared: {@Input}", input);

            // Call the extended app service method with the list of IDs
            PagedResultDto<ActorDto> result;
            try
            {
                result = await _actorsAppService.GetPagedListByIdsAsync(actorIds, input);
                _logger.LogInformation("Actors fetched. Count: {Count}", result.Items.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching actors for ActorIds: {ActorIds}", string.Join(", ", actorIds));
                throw Internal("Error fetching actors");
            }

            var response = new GetActorsListResponse
            {
                TotalCount = result.TotalCount
            };

            response.Items.AddRange(result.Items.Select(a => _objectMapper.Map<ActorDto, ActorResponse>(a)));

            _logger.LogInformation("Returning GetActorsListResponse with TotalCount: {TotalCount}", response.TotalCount);

            return response;
        }





        //public override async Task<ActorResponse> CreateActor(CreateActorRequest request, ServerCallContext context)
        //{
        //    var actor = await _actorsAppService.CreateAsync(new ActorCreateDto
        //    {
        //        Name = request.Name,
        //        Code = request.Code,
        //        Description = request.Description,
        //        IsActive = request.IsActive,
        //        ActorTypeId = Guid.Parse(request.ActorTypeId)
        //    });

        //    return _objectMapper.Map<ActorDto, ActorResponse>(actor);
        //}

        public override async Task<ActorResponse> CreateActor(CreateActorRequest request, ServerCallContext context)
        {
            // First, get the ActorType by code to retrieve its ID
            var actorType = await _actorTypesAppService.GetActorTypeByCodeAsync(request.ActorTypeId);

            if (actorType == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.ActorTypeNotFound, $"ActorType with code {request.ActorTypeId} not found");
            }

            // Now create the actor using the retrieved ActorType ID
            var actor = await _actorsAppService.CreateAsync(new ActorCreateDto
            {
                Name = request.Name,
                Code = request.Code,
                Description = request.Description,
                IsActive = request.IsActive,
                ActorTypeId = actorType.Id // Use the ID from the fetched ActorType
            });

            return _objectMapper.Map<ActorDto, ActorResponse>(actor);
        }


        public override async Task<ActorResponse> UpdateActor(UpdateActorRequest request, ServerCallContext context)
        {
            var actor = await _actorsAppService.UpdateAsync(ParseRequiredGuid(request.Id, "Id"), new ActorUpdateDto // F-33
            {
                Name = request.Name,
                Code = request.Code,
                Description = request.Description,
                IsActive = request.IsActive,
                ActorTypeId = ParseRequiredGuid(request.ActorTypeId, "ActorTypeId"),
                ConcurrencyStamp = request.ConcurrencyStamp
            });

            return _objectMapper.Map<ActorDto, ActorResponse>(actor);
        }

        public override async Task<Google.Protobuf.WellKnownTypes.Empty> DeleteActor(DeleteActorRequest request, ServerCallContext context)
        {
            await _actorsAppService.DeleteAsync(ParseRequiredGuid(request.Id, "Id")); // F-33
            return new Google.Protobuf.WellKnownTypes.Empty();
        }

        // F-33: parse request GUIDs defensively — a malformed id returns a clean InvalidArgument
        // (gRPC 400-equivalent) instead of an unhandled FormatException surfacing as Internal (500).
        private static Guid ParseRequiredGuid(string value, string field)
        {
            if (!Guid.TryParse(value, out var guid))
            {
                throw MalformedIdentifier($"Invalid GUID for '{field}'.");
            }
            return guid;
        }

        private static Guid? ParseOptionalGuid(string value, string field)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }
            if (!Guid.TryParse(value, out var guid))
            {
                throw MalformedIdentifier($"Invalid GUID for '{field}'.");
            }
            return guid;
        }

        public override async Task<GetActorTypeByCodeResponse> GetActorTypeByCode(
             GetActorTypeByCodeRequest request,
             ServerCallContext context)
        {
            var actorType = await _actorTypesAppService.GetActorTypeByCodeAsync(request.Code);

            if (actorType == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.ActorTypeNotFound, $"ActorType with code {request.Code} not found");
            }

            return _objectMapper.Map<ActorTypeDto, GetActorTypeByCodeResponse>(actorType);
        }


        public override async Task<GetFormByBillIdResponse> GetFormByBillId(
            GetFormByBillIdRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.BillId) || !Guid.TryParse(request.BillId, out var billGuid))
            {
                throw MalformedIdentifier("Invalid Bill ID");
            }

            try
            {
                var form = await _formsAppService.GetFormByBillIdAsync(billGuid);

                if (form == null)
                {
                    throw NotFound(MerchantConfigurationDomainErrorCodes.FormNotFound,
                        $"No active form found for bill with ID {request.BillId}");
                }

                return new GetFormByBillIdResponse
                {
                    Form = _objectMapper.Map<FormDto, FormResponse>(form)
                };
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning(ex, "Form not found for bill ID: {BillId}", request.BillId);
                throw NotFound(MerchantConfigurationDomainErrorCodes.FormNotFound, "No active form found for the requested bill");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching form for bill ID: {BillId}", request.BillId);
                throw Internal("Error fetching form");
            }
        }


        public override Task<GetAllSystemKeysResponse> GetAllSystemKeys(
            Google.Protobuf.WellKnownTypes.Empty request,
            ServerCallContext context)
        {
            try
            {
                var systemKeys = _systemKeyAppService.GetAll();

                var response = new GetAllSystemKeysResponse();
                response.SystemKeys.AddRange(
                    systemKeys.Select(sk => _objectMapper.Map<SystemKeyDto, SystemKeyResponse>(sk))
                );

                _logger.LogInformation("Retrieved {Count} system keys", systemKeys.Count);

                return Task.FromResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching system keys");
                throw Internal("Error fetching system keys");
            }
        }


        public override async Task<GetUserAccessTreeResponse> GetUserAccessTree(
            GetUserAccessTreeRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.UserId) || !Guid.TryParse(request.UserId, out var userId))
            {
                throw MalformedIdentifier("Invalid User ID");
            }

            try
            {
                var input = new GetUserAccessTreeInput
                {
                    UserId = userId,
                    IncludeInactive = request.IncludeInactive
                };

                var accessTreeDto = await _userActorAssignmentsAppService.GetAccessTreeAsync(input);

                if (accessTreeDto == null)
                {
                    throw NotFound(MerchantConfigurationDomainErrorCodes.AccessTreeNotResolved, "Access tree could not be generated");
                }

                return _objectMapper.Map<UserAccessCacheDto, GetUserAccessTreeResponse>(accessTreeDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching access tree for User ID: {UserId}", request.UserId);
                throw Internal("Error fetching user access tree");
            }
        }

        public override async Task<VerifyTerminalBelongsToPdvResponse> VerifyTerminalBelongsToPdv(
            VerifyTerminalBelongsToPdvRequest request,
            ServerCallContext context)
        {
            try
            {
                var belongs = await _actorRelationsAppService.VerifyTerminalBelongsToPdvAsync(
                    request.TerminalCode,
                    request.PdvCode,
                    context.CancellationToken);

                return new VerifyTerminalBelongsToPdvResponse { Belongs = belongs };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying terminal {Terminal} belongs to PDV {Pdv}",
                    request.TerminalCode, request.PdvCode);
                throw Internal("Error verifying terminal-PDV relation");
            }
        }

        public override async Task<VerifyTerminalBelongsToAllPdvsResponse> VerifyTerminalBelongsToAllPdvs(
            VerifyTerminalBelongsToAllPdvsRequest request,
            ServerCallContext context)
        {
            try
            {
                var belongsToAll = await _actorRelationsAppService.VerifyTerminalBelongsToAllPdvsAsync(
                    request.TerminalCode,
                    request.PdvCodes.ToList(),
                    context.CancellationToken);

                return new VerifyTerminalBelongsToAllPdvsResponse { BelongsToAll = belongsToAll };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying terminal {Terminal} belongs to all PDVs",
                    request.TerminalCode);
                throw Internal("Error verifying terminal-PDVs relation");
            }
        }

        public override async Task<GetTerminalTypeByIdResponse> GetTerminalTypeById(
            GetTerminalTypeByIdRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id) || !Guid.TryParse(request.Id, out var terminalTypeGuid))
            {
                throw MalformedIdentifier("Invalid TerminalType ID");
            }

            var cacheKey = $"TerminalTypeDto:{request.Id}";

            try
            {
                var cached = await _cache.GetAsync(cacheKey);
                if (cached != null)
                {
                    _logger.LogDebug("Cache HIT for TerminalType {TerminalTypeId}", request.Id);
                    return _objectMapper.Map<TerminalTypeDto, GetTerminalTypeByIdResponse>(cached);
                }

                _logger.LogDebug("Cache MISS for TerminalType {TerminalTypeId} - fetching from DB", request.Id);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Cache error for TerminalType {TerminalTypeId}, continuing to DB fetch", request.Id);
            }

            var terminalType = await _terminalTypesAppService.GetAsync(terminalTypeGuid);

            if (terminalType == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.TerminalTypeNotFound, $"TerminalType with ID {request.Id} not found");
            }

            try
            {
                // Cache the DTO, not the entity
                await _cache.SetAsync(cacheKey, terminalType);
                _logger.LogDebug("Cached TerminalType DTO {TerminalTypeId}", request.Id);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Error caching TerminalType {TerminalTypeId}", request.Id);
            }

            return _objectMapper.Map<TerminalTypeDto, GetTerminalTypeByIdResponse>(terminalType);
        }

        public override async Task<GetTerminalTypeByIdResponse> GetTerminalTypeByName(
            GetTerminalTypeByNameRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw Invalid(MerchantConfigurationDomainErrorCodes.MissingRequiredField, "TerminalType name cannot be empty");
            }

            var cacheKey = $"TerminalTypeDto:ByName:{request.Name}";

            try
            {
                var cached = await _cache.GetAsync(cacheKey);
                if (cached != null)
                {
                    _logger.LogDebug("Cache HIT for TerminalType name {TerminalTypeName}", request.Name);
                    return _objectMapper.Map<TerminalTypeDto, GetTerminalTypeByIdResponse>(cached);
                }

                _logger.LogDebug("Cache MISS for TerminalType name {TerminalTypeName} - fetching from DB", request.Name);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Cache error for TerminalType name {TerminalTypeName}, continuing to DB fetch", request.Name);
            }

            var terminalTypes = await _terminalTypesAppService.GetListAsync(
                new GetTerminalTypesInput { Name = request.Name, MaxResultCount = 1 });

            var terminalType = terminalTypes.Items.FirstOrDefault();
            if (terminalType == null)
            {
                throw NotFound(MerchantConfigurationDomainErrorCodes.TerminalTypeNotFound, $"TerminalType with name {request.Name} not found");
            }

            try
            {
                // Cache the DTO, not the entity
                await _cache.SetAsync(cacheKey, terminalType);
                _logger.LogDebug("Cached TerminalType DTO name {TerminalTypeName}", request.Name);
            }
            catch (Exception cacheEx)
            {
                _logger.LogWarning(cacheEx, "Error caching TerminalType name {TerminalTypeName}", request.Name);
            }

            return _objectMapper.Map<TerminalTypeDto, GetTerminalTypeByIdResponse>(terminalType);
        }

    }
}