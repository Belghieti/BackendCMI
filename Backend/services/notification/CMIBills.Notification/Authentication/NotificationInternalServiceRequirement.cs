using System.Threading.Tasks;
using CMIBills.Notification.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization.Permissions;

namespace CMIBills.Notification.Authentication;

/// <summary>
/// Requirement for the <c>NotificationInternalService</c> policy: access is granted to an
/// authenticated internal service (API key -> <c>client_type=service</c> claim) OR to an
/// authenticated user holding the <see cref="NotificationPermissions.Send"/> ABP permission.
/// </summary>
public class NotificationInternalServiceRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "NotificationInternalService";
}

public class NotificationInternalServiceHandler
    : AuthorizationHandler<NotificationInternalServiceRequirement>
{
    private readonly IPermissionChecker _permissionChecker;

    public NotificationInternalServiceHandler(IPermissionChecker permissionChecker)
    {
        _permissionChecker = permissionChecker;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        NotificationInternalServiceRequirement requirement)
    {
        // Path 1: internal service credential (X-Internal-Api-Key).
        if (context.User.HasClaim("client_type", "service"))
        {
            context.Succeed(requirement);
            return;
        }

        // Path 2: authenticated user with the Notification.Send ABP permission.
        if (context.User.Identity?.IsAuthenticated == true &&
            await _permissionChecker.IsGrantedAsync(NotificationPermissions.Send))
        {
            context.Succeed(requirement);
        }
    }
}
