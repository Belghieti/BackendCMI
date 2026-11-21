using System;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Extensions;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using CMIBills.Payment.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using POSAuthClient.Authorization;
using POSAuthClient.Models;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;

namespace CMIBills.Payment.Services.Authorization
{
    /// <summary>
    /// Enforces the (PDV × mode) authentication requirement at the application layer. The DECISION is
    /// the shared <see cref="AuthRequirementEvaluator"/> (POSAuthClient) — the same rule MerchantConfiguration
    /// applies to the TPE catalogue — so the two services can never disagree again. This class owns only:
    ///  • the Payment DATA SOURCE: <see cref="IAuthRequirementResolver"/> resolves ActorPaymentModes across
    ///    the actor hierarchy (Terminal→PDV→Operator, cached);
    ///  • the session↔terminal binding (a token for terminal A never authorizes a request naming B, except
    ///    a merchant terminal hosted on the authenticated box — multi-merchant);
    ///  • the Payment error code / localization and the audit line.
    /// Rule recap (see the evaluator): terminal leg = clientType baseline, never data-driven; user leg =
    /// User bit; UNCONFIGURED (null) ≡ Both ⇒ operator required. Actor ids come from the request body
    /// (via gRPC), never claims — a "terminal only" outcome is satisfiable without a user token.
    /// Denials are non-leaky; the specific reason is logged server-side.
    /// </summary>
    public class AuthRequirementEnforcer : IAuthRequirementEnforcer, ITransientDependency
    {
        private readonly IAuthRequirementResolver _resolver;
        private readonly ICurrentPrincipalAccessor _principalAccessor;
        private readonly IOptionsMonitor<ConditionalAuthorizationOptions> _legacyOptions;
        private readonly IStringLocalizer<PaymentResource> _localizer;
        private readonly ILogger<AuthRequirementEnforcer> _logger;

        public AuthRequirementEnforcer(
            IAuthRequirementResolver resolver,
            ICurrentPrincipalAccessor principalAccessor,
            IOptionsMonitor<ConditionalAuthorizationOptions> legacyOptions,
            IStringLocalizer<PaymentResource> localizer,
            ILogger<AuthRequirementEnforcer> logger)
        {
            _resolver = resolver;
            _principalAccessor = principalAccessor;
            _legacyOptions = legacyOptions;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task EnsureSatisfiedAsync(
            ActorType startType,
            Guid? terminalActorId,
            Guid? pdvActorId,
            Guid? operatorActorId,
            string modeCode,
            Guid? hostTerminalActorId = null)
        {
            var principal = _principalAccessor.Principal;
            var clientType = principal?.FindFirst(AuthRequirementEvaluator.ClientTypeClaim)?.Value;
            var baseline = AuthRequirementEvaluator.ResolveBaseline(_legacyOptions.CurrentValue, clientType);

            // E8/S8.4 — the MERCHANT this decision is about, as the caller named it. Captured here
            // because the block below rewrites terminalActorId into the RESOLUTION root, which is a
            // different thing: when no terminal was named it substitutes the session's own id, and the
            // audit line must then say "no merchant was named" rather than repeat the box back as one.
            // Keeping the two apart is also what stops a later edit to the binding rules from silently
            // changing what the audit trail claims.
            var merchantTerminalActorId = terminalActorId;

            // SECURITY (session <-> terminal binding): bind the (PDV x mode) hierarchy to the
            // AUTHENTICATED terminal, never to a body-supplied id. When the principal carries a terminal
            // session, its terminal id is the trusted, authoritative root: reject a body-resolved
            // terminal that disagrees (a token for terminal A must not authorize a request naming
            // terminal B), and use the claim as the terminal root of the resolution below. The mapping
            // is exact: the session terminal_id claim == Terminal.Id == the actor id ActorPaymentMode
            // keys on. When no terminal claim is present, behavior is unchanged (body value is used).
            //
            // MULTI-MERCHANT (E6/S6.1): on a multi-merchant box the token names the BOX and the body names
            // one of the merchants standing on it, so "body == claim" is no longer the only legitimate
            // shape. The one addition is a body terminal whose HOST is the authenticated terminal — a
            // relationship the caller has already established from the terminal row and passes in here.
            // Everything else is untouched: a body terminal that is neither the claim terminal nor hosted
            // on it is refused exactly as before, and when it IS hosted on it, the resolution root stays
            // the MERCHANT's terminal (its own overrides must win over the box's).
            var claimTerminalId = principal?.GetTerminalId();
            if (!string.IsNullOrEmpty(claimTerminalId) && Guid.TryParse(claimTerminalId, out var claimTerminalActorId))
            {
                var bodyTerminalIsHostedOnCaller =
                    hostTerminalActorId.HasValue && hostTerminalActorId.Value == claimTerminalActorId;

                if (terminalActorId.HasValue && terminalActorId.Value != claimTerminalActorId && !bodyTerminalIsHostedOnCaller)
                {
                    Deny(pdvActorId, modeCode, requiresUser: false, requiresTerminal: true, source: "claim",
                        reason: $"Body terminal {terminalActorId} does not match authenticated terminal {claimTerminalActorId}.",
                        merchantTerminalActorId: merchantTerminalActorId,
                        hostTerminalActorId: hostTerminalActorId);
                }

                if (!bodyTerminalIsHostedOnCaller)
                {
                    terminalActorId = claimTerminalActorId;
                }
            }

            // DATA SOURCE (Payment-owned): the configured value for this (actor chain × mode), or null.
            var configured = await _resolver.ResolveAsync(startType, terminalActorId, pdvActorId, operatorActorId, modeCode);

            // DECISION (shared): terminal baseline + User bit; null ≡ Both.
            var decision = AuthRequirementEvaluator.Evaluate((int?)configured, baseline, principal);

            if (!decision.IsSatisfied)
            {
                Deny(pdvActorId, modeCode, decision.RequiresUser, decision.RequiresTerminal, decision.Source,
                    decision.DenyReason, merchantTerminalActorId, hostTerminalActorId,
                    decision.MissingFactor);
            }

            if (_legacyOptions.CurrentValue.AuditLoggingEnabled)
            {
                // E8/S8.4: MerchantTerminalId is the terminal the request is FOR; HostTerminalId is the
                // box it stands on (null for a standalone terminal, where the two questions have one
                // answer). Both are recorded so a box's audit trail still says which merchant.
                _logger.LogInformation(
                    "Auth requirement satisfied. PDV={Pdv} Mode={Mode} RequiresUser={RequiresUser} RequiresTerminal={RequiresTerminal} Source={Source} ClientType={ClientType} MerchantTerminalId={MerchantTerminalId} HostTerminalId={HostTerminalId}",
                    pdvActorId, modeCode, decision.RequiresUser, decision.RequiresTerminal, decision.Source, clientType ?? "(none)",
                    merchantTerminalActorId, hostTerminalActorId);
            }
        }

        private void Deny(
            Guid? pdvActorId,
            string modeCode,
            bool requiresUser,
            bool requiresTerminal,
            string source,
            string reason,
            Guid? merchantTerminalActorId = null,
            Guid? hostTerminalActorId = null,
            MissingAuthFactor missingFactor = MissingAuthFactor.Undisclosed)
        {
            // Full context server-side (audit / forensics); client gets a single non-leaky message.
            // E8/S8.4: a refusal is the line an investigation cares about most, so it names the merchant
            // as well as the box.
            _logger.LogWarning(
                "Auth requirement NOT satisfied. PDV={Pdv} Mode={Mode} RequiresUser={RequiresUser} RequiresTerminal={RequiresTerminal} Source={Source} Reason={Reason} MerchantTerminalId={MerchantTerminalId} HostTerminalId={HostTerminalId}",
                pdvActorId, modeCode, requiresUser, requiresTerminal, source, reason,
                merchantTerminalActorId, hostTerminalActorId);

            // Code-carrying business exception, mapped to a unified HTTP 401 in the module's
            // AbpExceptionHttpStatusCodeOptions (same status whether or not a user is authenticated).
            //
            // WHICH code depends on what the caller can act on. The refusal used to be uniformly
            // opaque, so the TPE always prompted for operator login - correct most of the time, and
            // useless exactly when the terminal session was what died. The evaluator already knew
            // the difference and it went only to the log above.
            //
            // Additive: an anonymous caller and any client that does not know the new codes still
            // get PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED, and all three answer the same 401.
            var code = missingFactor switch
            {
                MissingAuthFactor.User => PaymentErrorCodes.PAYMENT_USER_AUTH_REQUIRED,
                MissingAuthFactor.TerminalSessionExpired => PaymentErrorCodes.PAYMENT_TERMINAL_SESSION_EXPIRED,
                _ => PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED
            };

            throw new BusinessException(
                code: code,
                message: _localizer["Exception:Payment:AuthRequirementNotSatisfied"]);
        }
    }
}
