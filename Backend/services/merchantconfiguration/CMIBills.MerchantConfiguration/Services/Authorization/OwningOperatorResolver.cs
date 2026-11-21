using System;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Grpc.InBound.Services;
using CMIBills.POSAuthentication;
using CMIBills.MerchantConfiguration.PointsOfServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <inheritdoc cref="IOwningOperatorResolver"/>
    public class OwningOperatorResolver : IOwningOperatorResolver, ITransientDependency
    {
        /// <summary>
        /// Per-node switch, same name and same default as the Payment service's. False (the shape every deployed
        /// caller is running against) logs the disagreement and uses the derived merchant; true refuses. It decides
        /// whether a disagreeing caller is TOLD, never which merchant is transacted with.
        /// </summary>
        public const string RejectMismatchConfigKey =
            "MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch";

        private readonly POSAuthenticationService _posAuthenticationService;
        private readonly IPointsOfServiceRepository _pointsOfServiceRepository;
        private readonly IActorRepository _actorRepository;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OwningOperatorResolver> _logger;

        public OwningOperatorResolver(
            POSAuthenticationService posAuthenticationService,
            IPointsOfServiceRepository pointsOfServiceRepository,
            IActorRepository actorRepository,
            IConfiguration configuration,
            ILogger<OwningOperatorResolver> logger)
        {
            _posAuthenticationService = posAuthenticationService;
            _pointsOfServiceRepository = pointsOfServiceRepository;
            _actorRepository = actorRepository;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> ResolveByTerminalCodeAsync(
            string terminalCode,
            string? declaredOperatorCode,
            string flow,
            CancellationToken cancellationToken = default)
        {
            var terminal = await _posAuthenticationService.GetTerminalByCodeAsync(terminalCode);

            if (terminal == null)
            {
                throw new BusinessException(MerchantConfigurationDomainErrorCodes.TerminalNotFound)
                    .WithData("TerminalCode", terminalCode);
            }

            return await ResolveAsync(terminal, declaredOperatorCode, flow, cancellationToken);
        }

        public async Task<string> ResolveAsync(
            GetTerminalByCodeResponse terminal,
            string? declaredOperatorCode,
            string flow,
            CancellationToken cancellationToken = default)
        {
            Check.NotNull(terminal, nameof(terminal));

            // A terminal with no PDV is a multi-merchant HOST box. The callers refuse one before they get here
            // (E8/S8.3); reaching this point with no PDV means a mis-provisioned row, and it is refused for what
            // it is rather than resolved to somebody's merchant.
            if (string.IsNullOrWhiteSpace(terminal.PdvId) || !Guid.TryParse(terminal.PdvId, out var pdvActorId))
            {
                _logger.LogWarning(
                    "S1.2: cannot derive the owning operator — terminal {TerminalId} has no usable PdvId ({PdvId}). Flow={Flow}",
                    terminal.Id, terminal.PdvId, flow);

                throw new BusinessException(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved)
                    .WithData("TerminalId", terminal.Id)
                    .WithData("Reason", "NoPdv");
            }

            var pdv = await _pointsOfServiceRepository.GetByActorIdAsync(pdvActorId, cancellationToken);

            if (pdv == null || !pdv.ParentActorId.HasValue)
            {
                _logger.LogWarning(
                    "S1.2: cannot derive the owning operator — PDV {PdvActorId} is missing or has no ParentActorId. Terminal={TerminalId} Flow={Flow}",
                    pdvActorId, terminal.Id, flow);

                throw new BusinessException(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved)
                    .WithData("TerminalId", terminal.Id)
                    .WithData("PdvActorId", pdvActorId)
                    .WithData("Reason", pdv == null ? "PdvNotFound" : "NoParentActor");
            }

            var operatorActor = await _actorRepository.FindAsync(pdv.ParentActorId.Value, cancellationToken: cancellationToken);

            if (operatorActor == null || string.IsNullOrWhiteSpace(operatorActor.Code))
            {
                _logger.LogWarning(
                    "S1.2: cannot derive the owning operator — parent actor {ParentActorId} of PDV {PdvActorId} is missing or has no Code. Flow={Flow}",
                    pdv.ParentActorId.Value, pdvActorId, flow);

                throw new BusinessException(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved)
                    .WithData("TerminalId", terminal.Id)
                    .WithData("ParentActorId", pdv.ParentActorId.Value)
                    .WithData("Reason", "OperatorActorNotFound");
            }

            var derived = operatorActor.Code;

            if (!string.IsNullOrWhiteSpace(declaredOperatorCode) &&
                !string.Equals(declaredOperatorCode, derived, StringComparison.Ordinal))
            {
                // Not an error by default: it is the measurement that says how many callers still send a value
                // and whether any of them disagree, which is what decides when the field can be removed (v1.1.0).
                _logger.LogWarning(
                    "S1.4: the deprecated OperatorCode disagrees with the operator derived from the terminal's PDV. " +
                    "Declared={DeclaredOperatorCode} Derived={DerivedOperatorCode} TerminalId={TerminalId} Flow={Flow}",
                    declaredOperatorCode, derived, terminal.Id, flow);

                if (_configuration.GetValue(RejectMismatchConfigKey, false))
                {
                    throw new BusinessException(MerchantConfigurationDomainErrorCodes.OperatorCodeMismatch)
                        .WithData("TerminalId", terminal.Id);
                }
            }

            return derived;
        }
    }
}
