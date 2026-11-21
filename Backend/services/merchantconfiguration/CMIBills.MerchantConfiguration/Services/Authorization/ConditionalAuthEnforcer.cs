using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Extensions;
using CMIBills.MerchantConfiguration.Data.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POSAuthClient.Authorization;
using POSAuthClient.Models;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;

namespace CMIBills.MerchantConfiguration.Services.Authorization
{
    /// <inheritdoc cref="IConditionalAuthEnforcer"/>
    public class ConditionalAuthEnforcer : IConditionalAuthEnforcer, ITransientDependency
    {
        private readonly ICurrentPrincipalAccessor _principalAccessor;
        private readonly ITerminalConfigurationRepository _terminalConfigurationRepository;
        private readonly IOptionsMonitor<ConditionalAuthorizationOptions> _legacyOptions;
        private readonly ILogger<ConditionalAuthEnforcer> _logger;

        public ConditionalAuthEnforcer(
            ICurrentPrincipalAccessor principalAccessor,
            ITerminalConfigurationRepository terminalConfigurationRepository,
            IOptionsMonitor<ConditionalAuthorizationOptions> legacyOptions,
            ILogger<ConditionalAuthEnforcer> logger)
        {
            _principalAccessor = principalAccessor;
            _terminalConfigurationRepository = terminalConfigurationRepository;
            _legacyOptions = legacyOptions;
            _logger = logger;
        }

        public async Task EnsureSatisfiedAsync(string modeCode)
        {
            var principal = _principalAccessor.Principal;

            // Terminal baseline from the SAME ConditionalAuthorization options Payment uses (this service
            // has always shipped that section in appsettings; it was previously ignored here).
            var baseline = AuthRequirementEvaluator.ResolveBaseline(_legacyOptions.CurrentValue, principal);

            // DATA SOURCE (MerchantConfiguration-owned): the authenticated terminal is the trusted root for
            // the (PDV × mode) lookup — never a body-supplied id. The [ConditionalPaymentAuth] scheme has
            // already validated any PRESENTED session fail-closed. Read the winning-actor AuthRequirement
            // FRESH from the config view (uncached) so a toggle takes effect immediately and the gate never
            // trusts a stale cache. No terminal session ⇒ nothing to resolve ⇒ unconfigured (≡ Both), and
            // the terminal leg itself will refuse the credential-less call below.
            int? authRequirement = null;
            var terminalIdRaw = principal?.GetTerminalId();
            if (!string.IsNullOrEmpty(terminalIdRaw) && Guid.TryParse(terminalIdRaw, out var terminalId))
            {
                authRequirement = await ResolveAuthRequirementAsync(terminalId, modeCode);
            }

            // DECISION (shared with Payment): terminal baseline + User bit; null ≡ Both.
            var decision = AuthRequirementEvaluator.Evaluate(authRequirement, baseline, principal);

            if (!decision.IsSatisfied)
            {
                Deny(modeCode, authRequirement, decision, decision.DenyReason);
                return;
            }

            _logger.LogInformation(
                "Conditional auth satisfied. Terminal={Terminal} Mode={Mode} AuthRequirement={Req} RequiresUser={RequiresUser} RequiresTerminal={RequiresTerminal} Source={Source}",
                terminalIdRaw ?? "(none)", modeCode, authRequirement, decision.RequiresUser, decision.RequiresTerminal, decision.Source);
        }

        private async Task<int?> ResolveAuthRequirementAsync(Guid terminalId, string modeCode)
        {
            var view = await _terminalConfigurationRepository.GetByTerminalIdAsync(terminalId);
            if (view == null || string.IsNullOrEmpty(view.PaymentModesData))
            {
                return null;
            }

            List<PaymentModeDto> modes;
            try
            {
                modes = JsonSerializer.Deserialize<List<PaymentModeDto>>(view.PaymentModesData)
                        ?? new List<PaymentModeDto>();
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Conditional auth: could not parse payment_modes_data for terminal {Terminal}.", terminalId);
                return null;
            }

            var mode = modes.FirstOrDefault(m =>
                string.Equals(m.ModeCode, modeCode, StringComparison.OrdinalIgnoreCase));

            return mode?.AuthRequirement;
        }

        private void Deny(string modeCode, int? authRequirement, AuthRequirementDecision decision, string reason)
        {
            // Full context server-side (audit/forensics); the client gets a single non-leaky 401.
            _logger.LogWarning(
                "Conditional auth NOT satisfied. Mode={Mode} AuthRequirement={Req} RequiresUser={RequiresUser} RequiresTerminal={RequiresTerminal} Source={Source} Reason={Reason}",
                modeCode, authRequirement, decision.RequiresUser, decision.RequiresTerminal, decision.Source, reason);

            // WHICH code depends on what the caller can act on. The refusal used to be uniformly
            // opaque, so the TPE always prompted for operator login - right most of the time, and
            // useless exactly when the terminal session was what died: the operator logs in, is
            // refused again, and has no path out. The evaluator already knew the difference; it went
            // only to the log above.
            //
            // Additive: an anonymous caller, and any client that does not know the new codes, still
            // gets AuthRequirementNotSatisfied, and all three answer the same 401.
            var code = decision.MissingFactor switch
            {
                MissingAuthFactor.User => MerchantConfigurationDomainErrorCodes.UserAuthRequired,
                MissingAuthFactor.TerminalSessionExpired => MerchantConfigurationDomainErrorCodes.TerminalSessionExpired,
                _ => MerchantConfigurationDomainErrorCodes.AuthRequirementNotSatisfied
            };

            // The message is looked up from the code by ABP: MC's codes ARE colon-namespaced under a
            // registered namespace, so the localized entry is what the client sees. (Payment's are
            // not, which is why it needs PaymentErrorMessageLocalizer to achieve the same thing.)
            throw new BusinessException(code: code);
        }
    }
}
