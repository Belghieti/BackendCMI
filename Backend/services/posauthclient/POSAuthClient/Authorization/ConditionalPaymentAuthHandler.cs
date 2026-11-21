using CMIBills.Authentication.POS.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions;

namespace POSAuthClient.Authorization
{
    /// <summary>
    /// Marker requirement for <see cref="ConditionalPaymentAuthAttribute"/>. Carries the optional ABP
    /// permission that is enforced ONLY when a user identity is authenticated.
    /// </summary>
    public class ConditionalPaymentAuthRequirement : IAuthorizationRequirement
    {
        /// <summary>
        /// Optional permission enforced only when a user (Bearer) identity authenticated.
        /// </summary>
        public string Permission { get; }

        public ConditionalPaymentAuthRequirement(string permission = null)
        {
            Permission = permission;
        }
    }

    /// <summary>
    /// Authorization handler for the data-driven (PDV x mode) payment endpoints. It intentionally does
    /// NOT require a user or a terminal - the app-layer AuthRequirementEnforcer owns that decision.
    /// Two responsibilities are kept at the HTTP layer:
    ///   - FAIL-CLOSED: if a credential was PRESENTED but did not authenticate (invalid/expired), deny.
    ///     The ConditionalAuth scheme drops such identities; here we detect the header-vs-claim
    ///     mismatch and fail the request so an invalid credential can never slip through as "absent".
    ///   - CONDITIONAL PERMISSION: the ABP permission is enforced ONLY when a user identity is
    ///     authenticated. A user-less (terminal-only / no-auth) request is NOT rejected for lacking
    ///     the permission - a terminal-only operation is authorized by its terminal session plus the
    ///     app-layer enforcer.
    /// </summary>
    public class ConditionalPaymentAuthHandler : AuthorizationHandler<ConditionalPaymentAuthRequirement>
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<ConditionalPaymentAuthHandler> _logger;

        public ConditionalPaymentAuthHandler(
            IHttpContextAccessor httpContextAccessor,
            ILogger<ConditionalPaymentAuthHandler> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            ConditionalPaymentAuthRequirement requirement)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                _logger.LogWarning("ConditionalPaymentAuth: HttpContext is null");
                context.Fail();
                return;
            }

            var principal = context.User;

            // What did the caller PRESENT on the wire?
            var authHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();
            var bearerToken = authHeader?.Replace("Bearer ", "").Trim();
            var bearerPresented = !string.IsNullOrEmpty(bearerToken);

            var terminalId = httpContext.Request.Headers["X-Terminal-ID"].FirstOrDefault();
            var sessionToken = httpContext.Request.Headers["X-Session-Token"].FirstOrDefault();
            var terminalPresented = !string.IsNullOrEmpty(terminalId) && !string.IsNullOrEmpty(sessionToken);

            // What actually AUTHENTICATED into the merged principal? (The ConditionalAuth scheme only
            // populates these when the corresponding credential validated; it strips the POS
            // NameIdentifier, so a NameIdentifier here always denotes a real user.)
            var userAuthenticated = principal?.FindFirst("user_id") != null
                                    || principal?.FindFirst(ClaimTypes.NameIdentifier) != null;
            var terminalAuthenticated = !string.IsNullOrEmpty(principal?.FindFirst(POSClaimTypes.TerminalId)?.Value);

            // FAIL-CLOSED: a credential was presented but did not validate (invalid/expired).
            if (bearerPresented && !userAuthenticated)
            {
                _logger.LogWarning("ConditionalPaymentAuth: Bearer token presented but not authenticated (invalid/expired). Denying.");
                context.Fail();
                return;
            }

            if (terminalPresented && !terminalAuthenticated)
            {
                _logger.LogWarning("ConditionalPaymentAuth: Terminal credentials presented but session not validated (invalid/expired). Denying.");
                context.Fail();
                return;
            }

            // CONDITIONAL PERMISSION: enforce the ABP permission only when a user is authenticated.
            // A user-less request is authorized by its terminal session + the app-layer enforcer.
            if (userAuthenticated && !string.IsNullOrEmpty(requirement.Permission))
            {
                var permissionChecker = httpContext.RequestServices.GetRequiredService<IPermissionChecker>();
                var granted = await permissionChecker.IsGrantedAsync(principal, requirement.Permission);
                if (!granted)
                {
                    _logger.LogWarning("ConditionalPaymentAuth: Authenticated user lacks required permission {Permission}. Denying.", requirement.Permission);
                    context.Fail();
                    return;
                }
            }

            context.Succeed(requirement);
        }
    }
}
