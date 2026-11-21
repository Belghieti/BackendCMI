using CMIBills.POSAuthentication.Terminals;
using Grpc.Core;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.ObjectMapping;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Grpc.Interceptors;

namespace CMIBills.POSAuthentication.Grpc.OutBound.Services
{
    public class POSAuthenticationGrpcService : POSAuthenticationPublic.POSAuthenticationPublicBase
    {
        private readonly ITerminalRepository _terminalRepository;
        private readonly IObjectMapper _objectMapper;
        private readonly ITPEAuthenticationAppService _tpeAuthenticationAppService;
        private readonly TerminalManager _terminalManager;
        private readonly ILogger<POSAuthenticationGrpcService> _logger;

        public POSAuthenticationGrpcService(
            ITerminalRepository terminalRepository,
            IObjectMapper objectMapper,
            TerminalManager terminalManager,
            ITPEAuthenticationAppService tpeAuthenticationAppService,
            ILogger<POSAuthenticationGrpcService> logger)
        {
            _terminalRepository = terminalRepository;
            _objectMapper = objectMapper;
            _tpeAuthenticationAppService = tpeAuthenticationAppService;
            _terminalManager = terminalManager;
            _logger = logger;
        }

        /// <summary>
        /// Resolve the one terminal a caller means from its CMI code and, when it is acting for a
        /// particular device, that device's serial number.
        ///
        /// <para>
        /// A terminal code is no longer an identity. One SoftPOS merchant holds one code and runs N
        /// phones under it, one row each, distinguished by <c>SerialNumber</c>. The rules, in the
        /// order they are applied:
        /// </para>
        /// <code>
        ///   code + serial -> exactly that row, or NotFound
        ///   code only, 1 match  -> that row          (every caller that existed before this change)
        ///   code only, 0 match  -> NotFound
        ///   code only, N &gt; 1    -> FailedPrecondition, POSAuth:Terminal:AmbiguousCode
        /// </code>
        ///
        /// <para>
        /// The last line is the whole point. This used to be <c>FirstOrDefaultAsync</c> on the code
        /// with no ordering, which the unique index made safe; without that index the same call would
        /// return an arbitrary sibling, and a different one from call to call once a row is updated.
        /// Downstream this value chooses the Fatourati signing key, binds enrolment key material and
        /// stamps a payment, so guessing here is a wrong answer on a money path rather than a
        /// convenience. Refusing is the correct behaviour and the caller can always name the device.
        /// </para>
        /// </summary>
        private async Task<Terminal?> ResolveByCodeAsync(string code, string? serialNumber)
        {
            if (!string.IsNullOrWhiteSpace(serialNumber))
            {
                // The device named itself. This pair is unique among live, enrolled rows - see
                // IX_Terminals_ExternalTerminalId_SerialNumber_Active - so there is nothing to
                // disambiguate and a miss is a genuine miss.
                return await _terminalRepository.FirstOrDefaultAsync(
                    t => t.ExternalTerminalId == code && t.SerialNumber == serialNumber);
            }

            // No device named, so the COUNT is the answer and a list is what is needed to get it.
            // The table holds low hundreds of rows and this predicate is served by the leftmost
            // column of the composite index, so reading the matches is cheaper than the two round
            // trips a Count-then-Fetch would cost.
            var matches = await _terminalRepository.GetListAsync(t => t.ExternalTerminalId == code);

            if (matches.Count <= 1)
            {
                return matches.Count == 1 ? matches[0] : null;
            }

            // SEVERAL DEVICES ON ONE CODE, AND NO DEVICE NAMED. Whether that is answerable depends
            // entirely on what the siblings disagree about.
            //
            // Most callers of this RPC ask a MERCHANT-level question - which operator owns this
            // terminal, which PDV, which bill catalogue - and MerchantConfiguration's callers cannot
            // pass a serial at all because their request DTOs do not carry one. For those the
            // siblings are interchangeable: a shared code is guaranteed by
            // GuardTerminalCodeIsAvailableAsync to sit on exactly ONE point of service, so every row
            // behind it resolves to the same merchant, the same operator and the same AquereurID.
            // Refusing there would break the extractive catalogue for no safety gain.
            //
            // What the siblings DO differ on is device identity - Id, SerialNumber, Imprint,
            // PublicKey. A caller that needs those must send the serial, and the ones that do
            // (Payment's push serial guard, enrolment) already compare what they get and fail loudly
            // rather than silently accepting the wrong device.
            //
            // So: refuse only when the siblings disagree about the MERCHANT. That cannot happen
            // through the create path, but it can through direct SQL or the gRPC update path, and it
            // is precisely the case where picking one would sign a payment with the wrong Fatourati
            // key. Ordering makes the answer stable between calls, which an unordered
            // FirstOrDefaultAsync never was.
            var distinctMerchants = matches.Select(t => t.PdvId).Distinct().Count();

            if (distinctMerchants > 1)
            {
                _logger.LogWarning(
                    "TERMINAL_CODE_AMBIGUOUS: code {TerminalCode} matches {MatchCount} terminals across {MerchantCount} different merchants and the caller named no device; refusing rather than choosing one",
                    code, matches.Count, distinctMerchants);

                throw new RpcException(
                    new Status(
                        StatusCode.FailedPrecondition,
                        $"Terminal code '{code}' is held by {distinctMerchants} different points of service. Send the device serial number to identify one."),
                    GrpcErrorTrailers.For(TerminalHostingErrorCodes.AmbiguousCode));
            }

            _logger.LogDebug(
                "Terminal code {TerminalCode} covers {MatchCount} devices of one merchant and no serial was sent; answering the merchant-level question from the oldest row",
                code, matches.Count);

            return matches.OrderBy(t => t.CreationTime).ThenBy(t => t.Id).First();
        }

        public override async Task<GetTerminalByCodeResponse> GetTerminalByCode(
            GetTerminalByCodeRequest request,
            ServerCallContext context)
        {
            var terminal = await ResolveByCodeAsync(request.Code, request.SerialNumber);
            if (terminal == null)
            {
                _logger.LogDebug("Terminal not found by code: {TerminalCode}", request.Code);
                throw new RpcException(new Status(StatusCode.NotFound, "Terminal not found"));
            }

            _logger.LogDebug("DB Entity: Id={Id}, ActorId={ActorId}, SerialNumber='{SerialNumber}', Imprint='{Imprint}'",
                terminal.Id, terminal.ActorId, terminal.SerialNumber, terminal.Imprint);

            var response = _objectMapper.Map<Terminal, GetTerminalByCodeResponse>(terminal);

            return response;
        }

        public override async Task<GetTerminalByCodeResponse> GetTerminalById(
            GetTerminalByIdRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id) || !Guid.TryParse(request.Id, out var terminalGuid))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid Terminal ID"));
            }

            var terminal = await _terminalRepository.FirstOrDefaultAsync(t => t.ActorId == terminalGuid);
            if (terminal == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, "Terminal not found"));
            }

            return _objectMapper.Map<Terminal, GetTerminalByCodeResponse>(terminal);
        }


        public override async Task<ValidateSessionResponse> ValidateSession(
            ValidateSessionRequest request,
            ServerCallContext context)
        {
            if (!Guid.TryParse(request.TerminalId, out var terminalId))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid terminal id"));
            }

            var result = await _tpeAuthenticationAppService.ValidateSessionAsync(terminalId, request.SessionToken);
            return _objectMapper.Map<AuthenticationResultDto, ValidateSessionResponse>(result);
        }

        public override async Task<GetTerminalByCodeResponse> UpdateTerminal(
            UpdateTerminalRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.Id) || !Guid.TryParse(request.Id, out var terminalId))
            {
                _logger.LogDebug("Invalid Terminal ID in UpdateTerminal request");
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid Terminal ID"));
            }

            _logger.LogDebug("UpdateTerminal: terminalId={TerminalId}, SerialNumber='{SerialNumber}', Imprint='{Imprint}'",
                terminalId, request.SerialNumber, request.Imprint);

            try
            {
                var updated = await _terminalManager.UpdateFlexibleAsync(
                    terminalId,
                    ParseOptionalGuid(request.ActorId, "ActorId"), // F-33
                    ParseOptionalGuid(request.PdvId, "PdvId"),
                    ParseOptionalGuid(request.TerminalBrandId, "TerminalBrandId"),
                    ParseOptionalGuid(request.TerminalModelId, "TerminalModelId"),
                    ParseOptionalGuid(request.TerminalOsId, "TerminalOsId"),
                    ParseOptionalGuid(request.TerminalTypeId, "TerminalTypeId"),
                    ParseOptionalGuid(request.TerminalCapacityId, "TerminalCapacityId"),
                    ParseOptionalGuid(request.TerminalStatusId, "TerminalStatusId"),
                    string.IsNullOrEmpty(request.SerialNumber) ? null : request.SerialNumber,
                    request.InstallationDate?.ToDateTime(),
                    request.LastActivity?.ToDateTime(),
                    request.BatteryLevel == 0 ? null : request.BatteryLevel,
                    request.SignalStrength == 0 ? null : request.SignalStrength,
                    request.Temperature == 0 ? null : request.Temperature,
                    request.Uptime == 0 ? null : request.Uptime,
                    request.LastRebootTime?.ToDateTime(),
                    string.IsNullOrEmpty(request.ConfigurationHash) ? null : request.ConfigurationHash,
                    string.IsNullOrEmpty(request.Imprint) ? null : request.Imprint,
                    string.IsNullOrEmpty(request.PublicKey) ? null : request.PublicKey,
                    ParseOptionalGuid(request.ParentActorId, "ParentActorId"), // F-33
                    string.IsNullOrEmpty(request.ExternalTerminalId) ? null : request.ExternalTerminalId,
                    string.IsNullOrEmpty(request.MacAddress) ? null : request.MacAddress,
                    string.IsNullOrEmpty(request.IpAddress) ? null : request.IpAddress,
                    string.IsNullOrEmpty(request.BillGroupId) ? null : request.BillGroupId
                );

                _logger.LogDebug("UpdateTerminal completed: SerialNumber='{SerialNumber}', Imprint='{Imprint}'",
                    updated.SerialNumber, updated.Imprint);

                var response = _objectMapper.Map<Terminal, GetTerminalByCodeResponse>(updated);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating terminal: {TerminalId}", terminalId);
                throw;
            }
        }

        // F-33: parse optional request GUIDs defensively — a malformed id returns a clean InvalidArgument
        // (gRPC 400-equivalent) instead of an unhandled FormatException surfacing as Internal (500).
        private static Guid? ParseOptionalGuid(string value, string field)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }
            if (!Guid.TryParse(value, out var guid))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, $"Invalid GUID for '{field}'."));
            }
            return guid;
        }

        public override async Task<RevokeAllSessionsResponse> RevokeAllSessions(
            RevokeAllSessionsRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.TerminalId) || !Guid.TryParse(request.TerminalId, out var terminalId))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid Terminal ID"));
            }

            try
            {
                var result = await _tpeAuthenticationAppService.RevokeAllSessionsAsync(terminalId);

                return new RevokeAllSessionsResponse
                {
                    Success = true,
                    RevokedCount = result, 
                    ErrorCode = string.Empty,
                    ErrorMessage = string.Empty
                };
            }
            catch (Exception ex)
            {
                return new RevokeAllSessionsResponse
                {
                    Success = false,
                    RevokedCount = 0,
                    ErrorCode = "REVOKE_FAILED",
                    ErrorMessage = ex.Message
                };
            }
        }


        public override async Task<GetTerminalsListResponse> GetTerminalsByPdvId(
            GetTerminalsByPdvIdRequest request,
            ServerCallContext context)
        {
            if (string.IsNullOrWhiteSpace(request.PdvId) || !Guid.TryParse(request.PdvId, out var pdvId))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid Pdv ID"));
            }

            var terminals = await _terminalRepository.GetListByPdvIdAsync(pdvId);

            var response = new GetTerminalsListResponse();

            var mappedTerminals = _objectMapper.Map<List<Terminal>, List<GetTerminalByCodeResponse>>(terminals);

            response.Terminals.AddRange(mappedTerminals);

            return response;
        }
    }
}


