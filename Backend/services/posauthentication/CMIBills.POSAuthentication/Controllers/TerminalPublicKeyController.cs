using System;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Services.Authorization;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.POSAuthentication.Controllers
{
    /// <summary>
    /// D1. The authorised way to change a terminal's public key.
    ///
    /// <code>
    ///   POST /api/posauthentication/terminals/{terminalId}/public-key
    /// </code>
    ///
    /// <para>
    /// <b>Why this exists at all.</b> Enrolment (<c>verify-reference</c>) is ANONYMOUS: the only thing
    /// standing in front of it is a hardware imprint computed from a serial, a MAC and a salt that
    /// ships in configuration, so anyone who knows a serial and a MAC can produce one. It may
    /// therefore BIND a key to a terminal that has none, and must never REPLACE one - otherwise that
    /// same anonymous caller can install their own key and then pass the RSA challenge as the
    /// terminal. Hardware does get replaced, though, so the legitimate case needs a door of its own.
    /// This is that door, and every property enrolment lacks is on it: a back-office identity, the
    /// <c>Terminals.Edit</c> permission, and the caller's own operator scope.
    /// </para>
    ///
    /// <para>
    /// <b>Why the checks are here and not on the app service.</b> Same reason as
    /// <see cref="TerminalHostingController"/>: <c>[Authorize(permission)]</c> on an application
    /// service method is evaluated by ABP's interceptor on EVERY call including in-process ones, which
    /// would brick any terminal or gRPC path that ever reached the method. Both gates are ASP.NET Core
    /// filters on the HTTP boundary, where they cannot reach anything else, and
    /// <c>RekeyTerminalAsync</c> carries <c>[RemoteService(false)]</c> so this route is the only way
    /// in.
    /// </para>
    ///
    /// <para>
    /// <b>And why the permission alone is not enough.</b> A permission says what a role may do, never
    /// whose rows it may do it to. Without <see cref="RequireTerminalActorAccessAttribute"/> any
    /// holder of <c>Terminals.Edit</c> could re-key any terminal in the fleet - which would hand back,
    /// to a much larger population, exactly the impersonation this endpoint exists to take away from
    /// anonymous callers.
    /// </para>
    ///
    /// <para>
    /// <b>This is the DEDICATED door, not the only one - and the others are held to the same rule.</b>
    /// Stating it precisely because the first draft of this comment over-claimed. A terminal's key is
    /// also writable through <c>TerminalsAppService.UpdateAsync</c> and
    /// <c>UpdateWithActorAsync</c>, whose DTOs both carry <c>PublicKey</c>. Those two are back-office
    /// PUTs that exist for other reasons, and they now carry the same pair of gates this route does -
    /// <c>Terminals.Edit</c> plus <see cref="RequireTerminalActorAccessAttribute"/> - so the property
    /// that actually matters holds fleet-wide: every HTTP path that can write a public key requires a
    /// back-office identity, the edit permission, AND the caller's own operator scope. What this route
    /// adds is a named, single-purpose operation for hardware replacement, so a re-key does not have
    /// to be smuggled through a general-purpose update.
    /// </para>
    ///
    /// <para>
    /// One write site remains outside that rule: the inbound gRPC <c>UpdateTerminal</c> RPC
    /// (<c>POSAuthenticationGrpcService</c>) forwards a public key with no key-binding check. It is
    /// left as-is deliberately - gRPC ports are unpublished in production and the channel is the
    /// trust boundary there (the F-37/F-45 isolation decision) - but it is a real third door and is
    /// recorded as such rather than papered over.
    /// </para>
    /// </summary>
    [Route("api/posauthentication/terminals")]
    [Area(POSAuthenticationRemoteServiceConsts.ModuleName)]
    [RemoteService(Name = POSAuthenticationRemoteServiceConsts.RemoteServiceName)]
    [Authorize]
    public class TerminalPublicKeyController : AbpController
    {
        private readonly ITerminalsAppService _terminalsAppService;

        public TerminalPublicKeyController(ITerminalsAppService terminalsAppService)
        {
            _terminalsAppService = terminalsAppService;
        }

        /// <summary>
        /// Sets the terminal's public key to the one in the body. Idempotent when it is already that
        /// key.
        /// </summary>
        [HttpPost]
        [Route("{terminalId}/public-key")]
        [Authorize(POSAuthenticationPermissions.Terminals.Edit)]
        [RequireTerminalActorAccess("terminalId")]
        public Task<TerminalDto> RekeyAsync(Guid terminalId, [FromBody] RekeyTerminalDto input)
            => _terminalsAppService.RekeyTerminalAsync(terminalId, input);

        /// <summary>
        /// Clears the terminal public key so the device enrols its own on next login. The body must
        /// echo the key currently on file - the interlock against unbinding the wrong terminal. Same
        /// gates as the re-key above.
        /// </summary>
        [HttpPost]
        [Route("{terminalId}/reset-public-key")]
        [Authorize(POSAuthenticationPermissions.Terminals.Edit)]
        [RequireTerminalActorAccess("terminalId")]
        public Task<TerminalDto> ResetPublicKeyAsync(
            Guid terminalId, [FromBody] ResetTerminalPublicKeyDto input)
            => _terminalsAppService.ResetPublicKeyAsync(terminalId, input);
    }
}
