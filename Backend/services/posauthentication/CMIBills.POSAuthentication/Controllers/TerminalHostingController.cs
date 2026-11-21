using System;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Services.Authorization;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.POSAuthentication.Controllers
{
    /// <summary>
    /// MULTI-MERCHANT (S3.6). The back-office routes for the merchants sharing one physical box.
    ///
    /// <code>
    ///   GET    /api/posauthentication/terminals/{hostId}/hosted
    ///   POST   /api/posauthentication/terminals/{hostId}/hosted/{hostedId}
    ///   DELETE /api/posauthentication/terminals/{hostId}/hosted/{hostedId}
    /// </code>
    ///
    /// <para>
    /// <b>Why a hand-written controller.</b> ABP's conventional routing derives a route from the
    /// method name, which would give <c>terminals/hosted-terminals/{hostId}</c> and friends. These
    /// three routes are named in the architecture and read as what they are - a sub-collection of a
    /// terminal - so they are declared rather than derived. The app-service methods behind them carry
    /// <c>[RemoteService(false)]</c>, so this controller is the only way in and there is no second,
    /// differently-shaped copy of the same operation on the API surface.
    /// </para>
    ///
    /// <para>
    /// <b>Why the permission lives here.</b> An <c>[Authorize(permission)]</c> on an application
    /// service method is evaluated by ABP's interceptor on <i>every</i> call, including in-process
    /// ones from terminal and gRPC paths that carry no back-office principal. These endpoints are
    /// back-office only, so the check belongs on the HTTP boundary, where it is exactly an ASP.NET
    /// Core filter and cannot reach anything else.
    /// </para>
    ///
    /// <para>
    /// <b>And why the permission is not enough.</b> A permission says what a role may do; it never
    /// says whose rows it may do it to. Without a second, actor-scoped gate every holder of
    /// <c>Terminals.Edit</c> could manage every box in the fleet, which is the horizontal access hole
    /// of the pentest's F-17 family. <see cref="RequireTerminalActorAccessAttribute"/> closes it,
    /// on the same HTTP boundary and for the same reason: it must not run for in-process callers.
    /// It names EVERY terminal the route identifies — on attach and detach that is the box AND the
    /// merchant, because attaching someone else's terminal to your own box is as much a cross-tenant
    /// write as editing their box directly.
    /// </para>
    ///
    /// <para>
    /// <b>No <c>[IgnoreAntiforgeryToken]</c>, unlike <see cref="TPEAuthenticationController"/>.</b>
    /// That exemption exists there because the TPE endpoints are anonymous POSTs from a device with no
    /// cookie context. These are Bearer-authenticated back-office calls, so the antiforgery filter has
    /// nothing to validate and nothing to reject - and turning it off on a state-changing back-office
    /// route would give away CSRF protection for nothing.
    /// </para>
    /// </summary>
    [Route("api/posauthentication/terminals")]
    [Area(POSAuthenticationRemoteServiceConsts.ModuleName)]
    [RemoteService(Name = POSAuthenticationRemoteServiceConsts.RemoteServiceName)]
    [Authorize]
    public class TerminalHostingController : AbpController
    {
        private readonly ITerminalsAppService _terminalsAppService;

        public TerminalHostingController(ITerminalsAppService terminalsAppService)
        {
            _terminalsAppService = terminalsAppService;
        }

        /// <summary>The merchants currently on this box, oldest first.</summary>
        [HttpGet]
        [Route("{hostId}/hosted")]
        [Authorize(POSAuthenticationPermissions.Terminals.Default)]
        [RequireTerminalActorAccess("hostId")]
        public Task<ListResultDto<TerminalDto>> GetHostedAsync(Guid hostId)
            => _terminalsAppService.GetHostedTerminalsAsync(hostId);

        /// <summary>
        /// Puts an existing terminal on this box. Idempotent when it is already there. The box itself
        /// is not re-provisioned: same hardware identity, same single ntfy topic.
        /// </summary>
        [HttpPost]
        [Route("{hostId}/hosted/{hostedId}")]
        [Authorize(POSAuthenticationPermissions.Terminals.Edit)]
        [RequireTerminalActorAccess("hostId", "hostedId")]
        public Task<TerminalDto> AttachHostedAsync(Guid hostId, Guid hostedId)
            => _terminalsAppService.AttachHostedTerminalAsync(hostId, hostedId);

        /// <summary>
        /// Takes a merchant off this box without deleting it, so it can be re-homed. To remove the
        /// merchant for good, delete the terminal.
        /// </summary>
        [HttpDelete]
        [Route("{hostId}/hosted/{hostedId}")]
        [Authorize(POSAuthenticationPermissions.Terminals.Edit)]
        [RequireTerminalActorAccess("hostId", "hostedId")]
        public Task<TerminalDto> DetachHostedAsync(Guid hostId, Guid hostedId)
            => _terminalsAppService.DetachHostedTerminalAsync(hostId, hostedId);
    }
}
