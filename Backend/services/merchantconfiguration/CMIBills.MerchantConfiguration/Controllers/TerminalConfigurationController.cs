using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.MerchantConfiguration.Controllers
{
    [Route("api/merchantconfiguration/")]
    [Area(MerchantConfigurationRemoteServiceConsts.ModuleName)]
    [RemoteService(Name = MerchantConfigurationRemoteServiceConsts.RemoteServiceName)]
    public class TerminalConfigurationController : AbpController
    {
        private readonly ITerminalConfigurationAppService _terminalConfigurationAppService;

        public TerminalConfigurationController(ITerminalConfigurationAppService terminalConfigurationAppService)
        {
            _terminalConfigurationAppService = terminalConfigurationAppService;
        }

        /// <summary>
        /// Récupère configuration TPE
        /// </summary>
        /// <param name="terminalId">Terminal Identifier</param>
        [POSAuthorize]
        [RequireActorAccess]
        [HttpGet("{terminalId}/tpe-configuration")]
        public async Task<TpeConfigurationDto> GetConfiguration(Guid terminalId)
        {
            return await _terminalConfigurationAppService.GetTpeConfigurationAsync(terminalId);
        }

        /// <summary>
        /// MULTI-MERCHANT (S5.1). The configuration of one physical box: the device block plus one
        /// <c>TpeConfigurationDto</c> per merchant standing on it.
        ///
        /// <para>
        /// <b>A second route, not a changed one.</b> <c>{terminalId}/tpe-configuration</c> above is
        /// byte-identical to what it was before multi-merchant existed (S5.3) — same route, same DTO,
        /// same cache key — and a standalone terminal keeps calling it. This route is additive
        /// (ADR-005) and only a box has a reason to call it.
        /// </para>
        ///
        /// <para>
        /// Same gate as the legacy route: a POS session, scoped <c>SelfOnly</c> against the route id.
        /// A box may read its own composed configuration and nothing else. No token names a hosted
        /// terminal, so a merchant cannot reach this route at all — which is the point: the box
        /// authenticates once and receives every merchant on it in one answer.
        /// </para>
        /// </summary>
        /// <param name="hostId">The host terminal's internal id.</param>
        [POSAuthorize]
        [RequireActorAccess(ActorIdArgument = "hostId")]
        [HttpGet("terminals/{hostId}/configuration")]
        public async Task<HostConfigurationDto> GetHostConfiguration(Guid hostId)
        {
            return await _terminalConfigurationAppService.GetHostConfigurationAsync(hostId);
        }

        /// <summary>
        /// BACKOFFICE cache-eviction: force-evict this terminal's cached configuration so the next read is
        /// fresh. This is NOT a config read — it clears the cache and returns { invalidated: id }. Primary
        /// freshness = TTL + change events; this is the on-demand "refresh now" from the backoffice.
        /// Backoffice-authenticated (Bearer), scoped to the caller's assignment via [RequireActorAccess].
        /// </summary>
        [Authorize]
        [IgnoreAntiforgeryToken]
        [RequireActorAccess]
        [HttpPost("{terminalId}/invalidate-config-cache")]
        public async Task<IActionResult> InvalidateConfigCache(Guid terminalId)
        {
            await _terminalConfigurationAppService.InvalidateConfigCacheAsync(terminalId);
            return Ok(new { invalidated = terminalId });
        }
    }
}
